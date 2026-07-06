import cv2
import numpy as np
import json
import base64
import sys
import time
import os

# Simulated Road-Facing Vision Worker for the Hackathon
# In a real environment, this would run a YOLOv8 or MobileNet-SSD model on the road-facing camera.

class MockVehicleSimulator:
    def __init__(self):
        self.distance = 100.0  # meters
        self.relative_speed = -5.0  # meters/second (approaching)
        
    def update(self, dt):
        self.distance += self.relative_speed * dt
        if self.distance < 2.0:
            self.distance = 100.0 # reset for demo purposes
            
        # calculate simulated bounding box width in pixels
        # assuming focal length f = 800 px, real width W = 2.0 meters
        # w = (f * W) / distance
        bbox_width = (800 * 2.0) / max(1.0, self.distance)
        bbox_height = bbox_width * 0.8 # roughly car proportion
        return bbox_width, bbox_height, self.distance

def main():
    cap = cv2.VideoCapture(1) # camera index 1 for road facing
    if not cap.isOpened():
        # Fallback to camera 0 if 1 is not available
        cap = cv2.VideoCapture(0)
        
    cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
    cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
    
    simulator = MockVehicleSimulator()
    last_time = time.time()
    
    # VideoWriter setup for recording dangerous events
    fourcc = cv2.VideoWriter_fourcc(*'XVID')
    recording = False
    out = None
    record_frames_left = 0
    
    while True:
        ret, frame = cap.read()
        if not ret:
            frame = np.zeros((480, 640, 3), dtype=np.uint8)
            time.sleep(0.033)
            
        current_time = time.time()
        dt = current_time - last_time
        last_time = current_time
        
        # 1. Update simulator and get mock vehicle detection data
        w, h, dist = simulator.update(dt)
        
        # 2. Calculate TTC (Time-To-Collision)
        relative_speed = -simulator.relative_speed
        ttc = dist / max(0.1, relative_speed) if relative_speed > 0 else 99.9
        
        # 3. Draw bounding box and TTC info
        center_x, center_y = 320, 240
        x1 = int(center_x - w/2)
        y1 = int(center_y - h/2)
        x2 = int(center_x + w/2)
        y2 = int(center_y + h/2)
        
        risk_level = "LOW"
        color = (0, 255, 0)
        if ttc < 2.5:
            risk_level = "HIGH"
            color = (0, 0, 255)
        elif ttc < 5.0:
            risk_level = "MEDIUM"
            color = (0, 165, 255)
            
        cv2.rectangle(frame, (x1, y1), (x2, y2), color, 2)
        label = f"Vehicle | TTC: {ttc:.1f}s | Dist: {dist:.1f}m"
        cv2.putText(frame, label, (max(0, x1), max(15, y1 - 10)), cv2.FONT_HERSHEY_SIMPLEX, 0.5, color, 2)
        
        # 4. Handle Video Recording for High Risk Events (Collision Risk Event List requirement)
        if ttc < 2.5 and not recording:
            recording = True
            record_frames_left = 60 # record for 2 seconds
            timestamp = int(time.time())
            filename = f"danger_event_{timestamp}.avi"
            out = cv2.VideoWriter(filename, fourcc, 30.0, (640, 480))
            
        if recording:
            out.write(frame)
            record_frames_left -= 1
            if record_frames_left <= 0:
                recording = False
                out.release()
                out = None

        # 5. Output JSON payload to stdout
        _, buffer = cv2.imencode('.jpg', frame, [int(cv2.IMWRITE_JPEG_QUALITY), 50])
        b64_frame = base64.b64encode(buffer).decode('utf-8')
        
        output = {
            "ttc": ttc,
            "object_type": "vehicle",
            "distance": dist,
            "risk_level": risk_level,
            "frame": b64_frame
        }
        
        try:
            sys.stdout.write(json.dumps(output) + "\n")
            sys.stdout.flush()
        except Exception as e:
            pass
            
        time.sleep(0.033)

if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        with open("road_vision_worker.log", "a") as f:
            f.write(f"Fatal error: {e}\n")
