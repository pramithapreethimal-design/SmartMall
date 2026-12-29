
import cv2

backends = [
    ("DirectShow", cv2.CAP_DSHOW),
    ("Media Foundation", cv2.CAP_MSMF),
    ("Automatic", cv2.CAP_ANY)
]

for name, backend in backends:
    print(f"\nTesting {name}...")

    camera = cv2.VideoCapture(1, backend)

    if not camera.isOpened():
        print(f"{name}: FAILED TO OPEN")
        camera.release()
        continue

    print(f"{name}: CAMERA OPENED")

    success, frame = camera.read()

    if success and frame is not None:
        print(f"{name}: FRAME CAPTURED - {frame.shape}")
    else:
        print(f"{name}: FRAME CAPTURE FAILED")

    camera.release()
