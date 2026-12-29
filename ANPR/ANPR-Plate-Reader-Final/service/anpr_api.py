
import sys
import time
import cv2

from contextlib import asynccontextmanager
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from threading import Lock

from fastapi import FastAPI
from fastapi.responses import JSONResponse, StreamingResponse
from pydantic import BaseModel, Field


# --------------------------------------------------
# IMPORT EXISTING ANPR COMPONENTS
# --------------------------------------------------

PROJECT_ROOT = Path(__file__).resolve().parent.parent
SRC_FOLDER = PROJECT_ROOT / "src"

sys.path.insert(0, str(SRC_FOLDER))

import app as anpr

from camera import Camera
from config import OCR_INTERVAL
from debug_logger import DebugLogger
from detector import PlateDetector
from ocr_engine import OCREngine
from vehicle_matcher import VehicleMatcher
from tracking import MatchTracker


# --------------------------------------------------
# GLOBAL SERVICE STATE
# --------------------------------------------------

model = None
reader = None
initialization_error = None

# Only one customer can use the camera at a time.
search_lock = Lock()


# --------------------------------------------------
# REQUEST MODEL
# --------------------------------------------------

class FindCarRequest(BaseModel):

    licensePlate: str = Field(min_length=1, max_length=20)
    timeoutSeconds: int = Field(default=20, ge=5, le=60)

    cameraId: str = Field(min_length=1, max_length=50)
    deviceIndex: int = Field(ge=0)

    zone: str = Field(min_length=1, max_length=100)


# --------------------------------------------------
# INITIALIZE MODEL AND OCR ONCE
# --------------------------------------------------

@asynccontextmanager
async def lifespan(app: FastAPI):

    global model, reader, initialization_error

    print("Initializing SmartMall ANPR service...")

    try:

        print("Loading YOLO model...")
        model = anpr.load_model()

        print("Loading EasyOCR...")
        reader = anpr.easyocr.Reader(
            anpr.OCR_LANGUAGES,
            gpu=anpr.USE_GPU
        )

        print("ANPR service ready!")

    except Exception as error:

        initialization_error = str(error)
        print("ANPR initialization failed:", error)

    yield

    print("SmartMall ANPR service stopped.")


app = FastAPI(
    title="SmartMall ANPR API",
    description="Live vehicle search using SmartMall parking cameras.",
    version="1.1.0",
    lifespan=lifespan
)


# --------------------------------------------------
# PROCESS DETECTED PLATES
# --------------------------------------------------

def process_detected_plates(detections, ocr_engine):

    readings = []

    for detection in detections:

        result = ocr_engine.read_plate(
            detection["crop"],
            detection["debug_id"],
            detection["debug_saved"]
        )

        readings.append({
            "box": detection["box"],
            **result
        })

    return readings


# --------------------------------------------------
# HEALTH CHECK
# --------------------------------------------------

@app.get("/health")
def health_check():

    if initialization_error:

        return JSONResponse(
            status_code=503,
            content={
                "status": "not_ready",
                "message": "ANPR initialization failed."
            }
        )

    if model is None or reader is None:

        return JSONResponse(
            status_code=503,
            content={
                "status": "not_ready",
                "message": "ANPR is initializing."
            }
        )

    return {
        "status": "ready",
        "service": "SmartMall ANPR API"
    }


# --------------------------------------------------
# FIND MY CAR
# --------------------------------------------------

@app.post("/find-car")
def find_car(request: FindCarRequest):

    global model, reader

    # Check whether ANPR is initialized.
    if initialization_error or model is None or reader is None:

        return JSONResponse(
            status_code=503,
            content={
                "status": "service_unavailable",
                "message": "ANPR service is not ready."
            }
        )

    # Prevent simultaneous camera access.
    if not search_lock.acquire(blocking=False):

        return JSONResponse(
            status_code=409,
            content={
                "status": "busy",
                "message": "Another vehicle search is currently running. Please try again."
            }
        )

    camera = None
    executor = None

    try:

        matcher = VehicleMatcher()

        target_plate = matcher.normalize_plate(
            request.licensePlate
        )

        if not target_plate:

            return JSONResponse(
                status_code=400,
                content={
                    "status": "invalid_plate",
                    "message": "Please enter a valid vehicle number plate."
                }
            )

        print("\nSmartMall vehicle search started.")
        print("Target:", target_plate)
        print("Camera:", request.cameraId)
        print("Device index:", request.deviceIndex)
        print("Parking zone:", request.zone)

        debug_logger = DebugLogger()

        camera = Camera(request.deviceIndex)

        detector = PlateDetector(
            model,
            debug_logger
        )

        ocr_engine = OCREngine(
            reader,
            debug_logger
        )

        tracker = MatchTracker()

        executor = ThreadPoolExecutor(
            max_workers=1
        )

        ocr_future = None
        last_ocr_time = 0

        deadline = time.monotonic() + request.timeoutSeconds

        consecutive_camera_failures = 0

        # ------------------------------------------
        # START CAMERA
        # ------------------------------------------

        try:

            camera.start()

        except Exception as error:

            print("Camera error:", error)

            return JSONResponse(
                status_code=503,
                content={
                    "status": "camera_error",
                    "message": "The parking camera is currently unavailable."
                }
            )

        print("Camera started. Searching for:", target_plate)

        # ------------------------------------------
        # CAMERA SEARCH LOOP
        # ------------------------------------------

        while time.monotonic() < deadline:

            success, frame = camera.read()

            if not success or frame is None:

                consecutive_camera_failures += 1

                if consecutive_camera_failures >= 30:

                    return JSONResponse(
                        status_code=503,
                        content={
                            "status": "camera_error",
                            "message": "Unable to receive video from the parking camera."
                        }
                    )

                time.sleep(0.1)
                continue

            consecutive_camera_failures = 0

            current_time = time.monotonic()

            # YOLO plate detection.
            detections = detector.detect(frame)

            # --------------------------------------
            # PROCESS COMPLETED OCR
            # --------------------------------------

            if ocr_future is not None and ocr_future.done():

                try:

                    readings = ocr_future.result()

                    batch_matched = False

                    for reading in readings:

                        if not reading["plate"]:
                            continue

                        match_result = matcher.match(
                            reading,
                            target_plate
                        )

                        if match_result["matched"]:

                            batch_matched = True
                            break

                    # One vote per completed OCR batch.
                    vote_result = tracker.add_vote(
                        batch_matched
                    )

                    print(
                        "Match votes:",
                        f'{vote_result["match_count"]}/{vote_result["vote_window"]}'
                    )

                    # ----------------------------------
                    # VEHICLE CONFIRMED
                    # ----------------------------------

                    if vote_result["vehicle_found"]:

                        print("VEHICLE FOUND:", target_plate)

                        return {
                            "status": "found",
                            "licensePlate": target_plate,
                            "cameraId": request.cameraId,
                            "zone": request.zone,
                            "message": "Your vehicle has been located."
                        }

                except Exception as error:

                    print("OCR processing error:", error)

                finally:

                    ocr_future = None

            # --------------------------------------
            # START NEXT OCR BATCH
            # --------------------------------------

            if (
                detections
                and ocr_future is None
                and current_time - last_ocr_time >= OCR_INTERVAL
            ):

                detection_copies = []

                for detection in detections:

                    detection_copies.append({
                        "crop": detection["crop"].copy(),
                        "box": detection["box"],
                        "debug_id": detection["debug_id"],
                        "debug_saved": detection["debug_saved"]
                    })

                ocr_future = executor.submit(
                    process_detected_plates,
                    detection_copies,
                    ocr_engine
                )

                last_ocr_time = current_time

        # ------------------------------------------
        # SEARCH TIMEOUT
        # ------------------------------------------

        print("Vehicle not found:", target_plate)

        return {
            "status": "not_found",
            "licensePlate": target_plate,
            "message": (
                "Sorry, we couldn't locate your vehicle. "
                "Please try again. If you still cannot find it, "
                "contact a security officer."
            )
        }

    except Exception as error:

        print("ANPR search error:", error)

        return JSONResponse(
            status_code=500,
            content={
                "status": "error",
                "message": "An unexpected error occurred during vehicle search."
            }
        )

    finally:

        # Always release the USB camera.
        if camera is not None:
            camera.release()

        # Wait for active OCR processing to finish.
        if executor is not None:

            executor.shutdown(
                wait=True,
                cancel_futures=True
            )

        search_lock.release()

        print("Vehicle search session ended.")


# --------------------------------------------------
# LIVE PARKING CAMERA STREAM
# --------------------------------------------------

@app.get("/live-stream")
def live_stream(deviceIndex: int):

    def generate_frames():

        # Prevent simultaneous camera access.
        if not search_lock.acquire(blocking=False):

            print("Live stream rejected: camera is busy.")
            return

        camera = None

        try:

            print("Starting live parking camera stream...")

            camera = Camera(deviceIndex)
            camera.start()

            consecutive_failures = 0

            while True:

                success, frame = camera.read()

                if not success or frame is None:

                    consecutive_failures += 1

                    if consecutive_failures >= 30:
                        break

                    time.sleep(0.1)
                    continue

                consecutive_failures = 0

                # Convert camera frame into JPEG.
                encoded, buffer = cv2.imencode(
                    ".jpg",
                    frame
                )

                if not encoded:
                    continue

                frame_bytes = buffer.tobytes()

                yield (
                    b"--frame\r\n"
                    b"Content-Type: image/jpeg\r\n\r\n"
                    + frame_bytes +
                    b"\r\n"
                )

        except Exception as error:

            print("Live stream error:", error)

        finally:

            if camera is not None:
                camera.release()

            search_lock.release()

            print("Live parking camera stream stopped.")

    return StreamingResponse(
        generate_frames(),
        media_type="multipart/x-mixed-replace; boundary=frame"
    )
