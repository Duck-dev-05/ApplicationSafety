# Migrate Vision Analysis to Python with MediaPipe

The current C# implementation uses very basic OpenCV mathematical filters (like edge detection on the whole screen) which aren't smart enough to actually find a face, detect real eye blinks, or find small objects like AirPods.

To fix this, we will introduce a Python worker script that uses **MediaPipe** (Google's state-of-the-art ML library for face tracking) and **OpenCV** to do the heavy lifting, and send the results back to the C# application.

## User Review Required

> [!IMPORTANT]
> **Python Requirement**: This plan requires Python to be installed on your machine. I will write a script to automatically install the required Python packages (`opencv-python`, `mediapipe`), but you must have a base Python installation available.
> **Camera Access**: Python will now take control of the webcam. The C# app will receive the video frames from Python. Is this acceptable?

## Open Questions

1. **AirPods Detection**: AirPods are very small and hard to detect with standard face detection. We can use MediaPipe to find the exact location of the ear, and then use OpenCV to check for a "white blob" (the AirPod) in that exact spot. Does this sound like a good approach?
2. **Inter-process Communication (IPC)**: I propose using a local UDP socket or standard input/output to pass the camera frames and safety alerts from Python to C#. Standard I/O (stdout) is usually the easiest to deploy without firewall issues. Do you have a preference?

## Proposed Changes

### Python Worker

#### [NEW] `vision_worker.py`
- Create a Python script that opens the webcam (`cv2.VideoCapture(0)`).
- Use `mediapipe.solutions.face_mesh` to get 468 precise 3D facial landmarks.
- **Drowsiness**: Calculate the exact Eye Aspect Ratio (EAR) using the eyelid landmarks.
- **Distraction**: Calculate head pose pitch/yaw/roll using the face mesh.
- **Headphones/AirPods**: Extract the image region around the ear landmarks and analyze for bright white shapes.
- **Output**: Encode the frame as a compressed JPEG and output it to `stdout` along with a JSON string containing the alert states.

### C# Backend

#### [MODIFY] `DriverSafetyService.cs`
- Remove the C# `OpenCvSharp` camera capture and manual math logic.
- Launch `vision_worker.py` as a background process using `System.Diagnostics.Process`.
- Read the binary output from the Python process.
- Decode the JPEG frames into a `WriteableBitmap` for the UI to display.
- Parse the JSON alerts and trigger the `OnSafetyAlert` event.

### C# Frontend

#### [MODIFY] `MainWindow.xaml.cs`
- No major changes needed to the UI logic, but we will ensure the score and warnings react instantly to the new, more accurate Python data.

## Verification Plan

### Manual Verification
- We will run the application and test if the camera starts properly.
- I will ask you to close your eyes and verify it detects sleep accurately regardless of where your head is on the screen.
- I will ask you to put on AirPods and turn your head to the side so the camera can see your ear, verifying it detects them.
