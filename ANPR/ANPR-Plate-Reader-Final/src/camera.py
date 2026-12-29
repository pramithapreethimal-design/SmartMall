
import cv2

from config import (
    CAMERA_INDEX,
    CAMERA_WIDTH,
    CAMERA_HEIGHT,
    CAMERA_BUFFER_SIZE
)


class Camera:

    def __init__(self, camera_index=None):
        self.camera_index = (
            CAMERA_INDEX if camera_index is None else camera_index
        )
        self.capture = None

    def start(self):

        print(f"\nConnecting to USB camera: {self.camera_index}...")

        # Use OpenCV's automatic backend selection
        self.capture = cv2.VideoCapture(self.camera_index)

        if not self.capture.isOpened():

            self.capture.release()
            self.capture = None

            raise RuntimeError(
                f"Cannot open USB camera index {self.camera_index}."
            )

        self.capture.set(
            cv2.CAP_PROP_FRAME_WIDTH,
            CAMERA_WIDTH
        )

        self.capture.set(
            cv2.CAP_PROP_FRAME_HEIGHT,
            CAMERA_HEIGHT
        )

        self.capture.set(
            cv2.CAP_PROP_BUFFERSIZE,
            CAMERA_BUFFER_SIZE
        )

        print("Camera connected!")

        return self

    def read(self):

        if self.capture is None:
            return False, None

        return self.capture.read()

    def release(self):

        if self.capture is not None:

            self.capture.release()
            self.capture = None

            print("Camera released.")
