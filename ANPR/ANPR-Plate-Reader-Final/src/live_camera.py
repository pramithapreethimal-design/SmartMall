
import cv2
import time
import sys
from pathlib import Path
from collections import Counter, deque
from concurrent.futures import ThreadPoolExecutor

import app as anpr


# ==========================================
# CAMERA SETTINGS
# ==========================================

CAMERA_INDEX = 1  # 0 = laptop camera, 1 = USB webcam

CAMERA_WIDTH = 640
CAMERA_HEIGHT = 480

# ==========================================
# YOLO SETTINGS
# ==========================================

CONFIDENCE = 0.25
IOU_THRESHOLD = 0.50
IMAGE_SIZE = 416

# ==========================================
# OCR SETTINGS
# ==========================================

OCR_INTERVAL = 0.3

VOTE_WINDOW = 5
REQUIRED_VOTES = 3

DUPLICATE_COOLDOWN = 5


# ==========================================
# INITIALIZE ANPR
# ==========================================

def initialize_anpr():

    print("\nLoading YOLO model...")

    model = anpr.load_model()

    print("YOLO model loaded successfully!")

    print("\nLoading EasyOCR...")

    reader = anpr.easyocr.Reader(
        anpr.OCR_LANGUAGES,
        gpu=anpr.USE_GPU
    )

    print("EasyOCR loaded successfully!")

    return model, reader


# ==========================================
# INITIALIZE USB CAMERA
# ==========================================

def initialize_camera():

    print("\nConnecting to USB camera...")

    camera = cv2.VideoCapture(CAMERA_INDEX, cv2.CAP_DSHOW)

    if not camera.isOpened():
        raise RuntimeError(
            "Camera could not be opened. Check CAMERA_INDEX."
        )

    camera.set(cv2.CAP_PROP_FRAME_WIDTH, CAMERA_WIDTH)
    camera.set(cv2.CAP_PROP_FRAME_HEIGHT, CAMERA_HEIGHT)

    # Reduce camera buffering where supported
    camera.set(cv2.CAP_PROP_BUFFERSIZE, 1)

    print("USB camera connected successfully!")

    return camera


# ==========================================
# YOLO PLATE DETECTION
# ==========================================

def detect_plates(frame, model):

    detections = []

    results = model.predict(
        source=frame,
        conf=CONFIDENCE,
        iou=IOU_THRESHOLD,
        imgsz=IMAGE_SIZE,
        verbose=False
    )

    for result in results:

        if result.boxes is None:
            continue

        for box in result.boxes:

            x1, y1, x2, y2 = map(
                int,
                box.xyxy[0].tolist()
            )

            confidence = float(box.conf[0])

            height, width = frame.shape[:2]

            x1 = max(0, x1)
            y1 = max(0, y1)
            x2 = min(width, x2)
            y2 = min(height, y2)

            if x2 <= x1 or y2 <= y1:
                continue

            cropped = frame[y1:y2, x1:x2].copy()

            if cropped.size == 0:
                continue

            detections.append({
                "box": (x1, y1, x2, y2),
                "crop": cropped,
                "confidence": confidence,
                "area": (x2 - x1) * (y2 - y1)
            })

    # Process the largest plate first
    detections.sort(
        key=lambda item: item["area"],
        reverse=True
    )

    return detections


# ==========================================
# FAST OCR
# ==========================================

def fast_live_ocr(cropped, reader):

    try:

        enhanced, binary, scale = anpr.enhance_plate_fast(
            cropped
        )

        # First attempt: one fast OCR read
        results = reader.readtext(
            enhanced,
            detail=0,
            paragraph=False,
            min_size=5,
            allowlist="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"
        )

        text = " ".join(results).strip()

        cleaned = anpr.clean_plate_text(text)

        if cleaned and cleaned != "UNKNOWN":
            return cleaned

        # Fallback: use your original OCR function
        fallback_result = anpr.read_plate_fast(
            cropped,
            reader
        )

        if isinstance(fallback_result, tuple):
            fallback_result = fallback_result[0]

        if fallback_result:
            cleaned = anpr.clean_plate_text(
                str(fallback_result)
            )

            if cleaned and cleaned != "UNKNOWN":
                return cleaned

        return "UNKNOWN"

    except Exception as error:

        print("OCR error:", error)

        return "UNKNOWN"


# ==========================================
# STABLE PLATE DETECTION
# ==========================================

def get_stable_plate(recent_reads):

    valid_reads = [
        plate for plate in recent_reads
        if plate and plate != "UNKNOWN"
    ]

    if not valid_reads:
        return None

    counts = Counter(valid_reads)

    plate, votes = counts.most_common(1)[0]

    if votes >= REQUIRED_VOTES:
        return plate

    return None


# ==========================================
# DRAW DETECTION RESULTS
# ==========================================

def draw_results(frame, detections, stable_plate):

    for detection in detections:

        x1, y1, x2, y2 = detection["box"]

        confidence = detection["confidence"]

        if stable_plate:
            color = (0, 255, 0)
        else:
            color = (0, 165, 255)

        cv2.rectangle(
            frame,
            (x1, y1),
            (x2, y2),
            color,
            2
        )

        label = f"Plate: {confidence:.2f}"

        cv2.putText(
            frame,
            label,
            (x1, max(y1 - 10, 20)),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.6,
            color,
            2
        )

    if stable_plate:

        cv2.rectangle(
            frame,
            (10, 10),
            (450, 60),
            (0, 120, 0),
            -1
        )

        cv2.putText(
            frame,
            f"READING: {stable_plate}",
            (20, 45),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.9,
            (255, 255, 255),
            2
        )

    return frame


# ==========================================
# MAIN APPLICATION
# ==========================================

def main():

    model, reader = initialize_anpr()

    camera = initialize_camera()

    # Background OCR executor
    ocr_executor = ThreadPoolExecutor(
        max_workers=1
    )

    ocr_future = None

    recent_reads = deque(
        maxlen=VOTE_WINDOW
    )

    last_ocr_time = 0
    last_printed_plate = None
    last_print_time = 0

    stable_plate = None

    print("\n===================================")
    print(" SMARTMALL - LIVE ANPR SYSTEM")
    print("===================================")
    print("Press Q to exit.\n")

    try:

        while True:

            success, frame = camera.read()

            if not success:
                print("Unable to read camera frame.")
                break

            current_time = time.time()

            # ----------------------------------
            # YOLO DETECTION
            # ----------------------------------

            detections = detect_plates(
                frame,
                model
            )

            # ----------------------------------
            # CHECK COMPLETED OCR TASK
            # ----------------------------------

            if ocr_future is not None and ocr_future.done():

                try:

                    plate_text = ocr_future.result()

                    if plate_text and plate_text != "UNKNOWN":

                        print("OCR Reading:", plate_text)

                        recent_reads.append(plate_text)

                    else:

                        recent_reads.append("UNKNOWN")

                except Exception as error:

                    print("OCR task error:", error)

                    recent_reads.append("UNKNOWN")

                ocr_future = None

            # ----------------------------------
            # SUBMIT NEW OCR TASK
            # ----------------------------------

            if (
                detections
                and ocr_future is None
                and current_time - last_ocr_time >= OCR_INTERVAL
            ):

                # Select the largest detected plate
                plate_crop = detections[0]["crop"].copy()

                ocr_future = ocr_executor.submit(
                    fast_live_ocr,
                    plate_crop,
                    reader
                )

                last_ocr_time = current_time

            # ----------------------------------
            # STABLE PLATE VOTING
            # ----------------------------------

            new_stable_plate = get_stable_plate(
                recent_reads
            )

            if new_stable_plate:
                stable_plate = new_stable_plate
            else:
                stable_plate = None

            # ----------------------------------
            # PRINT CONFIRMED READING
            # ----------------------------------

            if stable_plate:

                if (
                    stable_plate != last_printed_plate
                    or current_time - last_print_time >= DUPLICATE_COOLDOWN
                ):

                    print("\n==============================")
                    print(" PLATE READING STABLE")
                    print("==============================")
                    print("Number:", stable_plate)
                    print("==============================\n")

                    last_printed_plate = stable_plate
                    last_print_time = current_time

            # ----------------------------------
            # DISPLAY CAMERA
            # ----------------------------------

            frame = draw_results(
                frame,
                detections,
                stable_plate
            )

            cv2.imshow(
                "SmartMall - Live ANPR",
                frame
            )

            # ----------------------------------
            # EXIT
            # ----------------------------------

            key = cv2.waitKey(1) & 0xFF

            if key == ord("q"):
                break

    finally:

        print("\nClosing ANPR system...")

        camera.release()

        cv2.destroyAllWindows()

        ocr_executor.shutdown(
            wait=False,
            cancel_futures=True
        )

        print("ANPR system stopped.")


# ==========================================
# RUN APPLICATION
# ==========================================

if __name__ == "__main__":
    main()
