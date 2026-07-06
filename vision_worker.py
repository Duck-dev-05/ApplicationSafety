import cv2
import numpy as np
import json
import base64
import sys
import time

def calculate_enhanced_eye_aspect_ratio(eye_region):
    # Calculate horizontal and vertical gradients
    sobel_x = cv2.Sobel(eye_region, cv2.CV_64F, 1, 0, ksize=3)
    sobel_y = cv2.Sobel(eye_region, cv2.CV_64F, 0, 1, ksize=3)
    
    std_x = np.std(sobel_x)
    std_y = np.std(sobel_y)
    
    # Calculate edge density in eye region
    edges = cv2.Canny(eye_region, 50, 150)
    edge_density = cv2.countNonZero(edges) / max(1.0, float(eye_region.shape[0] * eye_region.shape[1]))
    
    # Combined metric: gradient variance + edge density
    return ((std_x + std_y) / 100.0) * (1.0 + edge_density * 10.0)

def calculate_head_pose(frame_gray):
    moments = cv2.moments(frame_gray)
    if moments['m00'] == 0:
        return 0.0
    center_x = moments['m10'] / moments['m00']
    image_center_x = frame_gray.shape[1] / 2.0
    deviation = (center_x - image_center_x) / image_center_x
    return deviation * 90.0

def calculate_gaze_direction(face_region):
    h, w = face_region.shape
    eye_area = face_region[0:h//2, 0:w]
    
    sobel_x = cv2.Sobel(eye_area, cv2.CV_64F, 1, 0, ksize=3)
    
    quarter_w = w // 4
    left_zone = sobel_x[:, 0:quarter_w]
    center_zone = sobel_x[:, quarter_w:w - quarter_w]
    right_zone = sobel_x[:, w - quarter_w:w]
    
    left_activity = np.std(left_zone) if left_zone.size > 0 else 0
    center_activity = np.std(center_zone) if center_zone.size > 0 else 0
    right_activity = np.std(right_zone) if right_zone.size > 0 else 0
    
    total_activity = left_activity + right_activity + center_activity
    if total_activity < 0.001:
        return 0.0
        
    outer_dominance = (right_activity - left_activity) / total_activity
    center_weight = center_activity / total_activity
    return outer_dominance * (1.0 - center_weight)

def calculate_headphone_presence(color_frame):
    h, w, _ = color_frame.shape
    
    # Focus only on the middle horizontal band where ears would be, closer to the center
    mid_top = int(h * 0.3)
    mid_bottom = int(h * 0.7)
    
    left_side = color_frame[mid_top:mid_bottom, int(w * 0.1):int(w * 0.3)]
    right_side = color_frame[mid_top:mid_bottom, int(w * 0.7):int(w * 0.9)]
    
    def get_headphone_metrics(roi):
        if roi.size == 0: return 0.0, 0.0
        hsv = cv2.cvtColor(roi, cv2.COLOR_BGR2HSV)
        
        # Look for dark objects (black headphones)
        lower_dark = np.array([0, 0, 0], dtype=np.uint8)
        upper_dark = np.array([180, 255, 60], dtype=np.uint8)
        mask_dark = cv2.inRange(hsv, lower_dark, upper_dark)
        dark_ratio = cv2.countNonZero(mask_dark) / float(roi.shape[0] * roi.shape[1] + 1)
        
        # Look for white objects with edges (AirPods/Earbuds)
        lower_white = np.array([0, 0, 200], dtype=np.uint8)
        upper_white = np.array([180, 40, 255], dtype=np.uint8)
        mask_white = cv2.inRange(hsv, lower_white, upper_white)
        
        gray = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY)
        edges = cv2.Canny(gray, 50, 150)
        white_edges = cv2.bitwise_and(edges, mask_white)
        white_edge_ratio = cv2.countNonZero(white_edges) / float(roi.shape[0] * roi.shape[1] + 1)
        
        return dark_ratio, white_edge_ratio
        
    left_dark, left_white_edge = get_headphone_metrics(left_side)
    right_dark, right_white_edge = get_headphone_metrics(right_side)
    
    # 15% dark pixels OR 1% white edge pixels (AirPods are small but have distinct boundaries)
    left_hp = (left_dark > 0.15 or left_white_edge > 0.01)
    right_hp = (right_dark > 0.15 or right_white_edge > 0.01)
    
    # Require detection on either side (many drivers only wear one earbud)
    return (left_hp or right_hp)

def calculate_phone_presence(color_frame):
    h, w, _ = color_frame.shape
    # Check lower cheek areas for skin color (hand holding phone)
    left_cheek = color_frame[int(h * 0.4):int(h * 0.9), int(w * 0.1):int(w * 0.35)]
    right_cheek = color_frame[int(h * 0.4):int(h * 0.9), int(w * 0.65):int(w * 0.9)]
    
    def get_skin_ratio(roi):
        if roi.size == 0: return 0.0
        hsv = cv2.cvtColor(roi, cv2.COLOR_BGR2HSV)
        # General skin color bounds in HSV
        lower_skin = np.array([0, 20, 70], dtype=np.uint8)
        upper_skin = np.array([20, 255, 255], dtype=np.uint8)
        mask = cv2.inRange(hsv, lower_skin, upper_skin)
        return cv2.countNonZero(mask) / float(roi.shape[0] * roi.shape[1] + 1)
        
    left_skin = get_skin_ratio(left_cheek)
    right_skin = get_skin_ratio(right_cheek)
    
    # If a significant portion of the cheek edge is skin colored, hand is raised to face
    return left_skin > 0.4 or right_skin > 0.4

def calculate_yawning(face_region_gray):
    # Analyze the lower middle part of the face (mouth area)
    h, w = face_region_gray.shape
    mouth_roi = face_region_gray[int(h * 0.6):h, int(w * 0.3):int(w * 0.7)]
    if mouth_roi.size == 0: return 0.0
    
    # Yawning creates a large dark cavity in the mouth region
    _, binary = cv2.threshold(mouth_roi, 60, 255, cv2.THRESH_BINARY_INV)
    dark_ratio = cv2.countNonZero(binary) / float(mouth_roi.shape[0] * mouth_roi.shape[1] + 1)
    
    return dark_ratio

def main():
    cap = cv2.VideoCapture(0)
    cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
    cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
    
    drowsy_frames = 0
    headphone_frames = 0
    distracted_frames = 0
    gaze_frames = 0
    phone_frames = 0
    yawn_frames = 0
    frame_counter = 0
    
    DROWSY_THRESH = 5
    DISTRACTED_THRESH = 10
    GAZE_AWAY_THRESH = 12
    HEADPHONE_THRESH = 10
    PHONE_THRESH = 15
    YAWN_THRESH = 8
    
    EYE_AR_THRESH = 0.12
    HEAD_POSE_THRESH = 25.0
    GAZE_THRESH_VAL = 0.15
    YAWN_DARK_THRESH = 0.35
    
    ANALYSIS_WIDTH = 320
    ANALYSIS_HEIGHT = 240
    ANALYSIS_EVERY_N = 2
    
    is_drowsy = False
    is_distracted = False
    is_gaze_away = False
    is_headphones = False
    is_phone = False
    is_yawning = False

    while True:
        if cap.isOpened():
            ret, frame = cap.read()
        else:
            ret = False
            
        if not ret:
            # Fallback for hackathon: simulate a camera frame if webcam is offline
            frame = np.zeros((480, 640, 3), dtype=np.uint8)
            cv2.putText(frame, "CAMERA OFFLINE", (160, 240), cv2.FONT_HERSHEY_SIMPLEX, 1.2, (100, 100, 100), 2)
            time.sleep(0.033)
            
        run_analysis = ret and (frame_counter % ANALYSIS_EVERY_N) == 0
        
        if run_analysis:
            small_frame = cv2.resize(frame, (ANALYSIS_WIDTH, ANALYSIS_HEIGHT), interpolation=cv2.INTER_NEAREST)
            gray_frame = cv2.cvtColor(small_frame, cv2.COLOR_BGR2GRAY)
            h, w = gray_frame.shape
            
            # Assume face is generally in the center
            face_roi_gray = gray_frame[int(h*0.1):int(h*0.8), int(w*0.25):int(w*0.75)]
            fh, fw = face_roi_gray.shape
            
            # Eye aspect ratio (top half of face ROI)
            eye_roi = face_roi_gray[0:fh//2, 0:fw]
            eye_ar = calculate_enhanced_eye_aspect_ratio(eye_roi)
            
            # Head pose
            head_pose = calculate_head_pose(face_roi_gray)
            
            # Gaze direction
            gaze_dev = calculate_gaze_direction(face_roi_gray)
            
            # Headphones
            has_headphones = calculate_headphone_presence(small_frame)
            
            # Phone
            has_phone = calculate_phone_presence(small_frame)
            
            # Yawning
            yawn_ratio = calculate_yawning(face_roi_gray)
            
            # Frame counting logic
            if eye_ar < EYE_AR_THRESH:
                drowsy_frames += 1
                if drowsy_frames >= DROWSY_THRESH: is_drowsy = True
            else:
                drowsy_frames = 0
                
            if abs(head_pose) > HEAD_POSE_THRESH:
                distracted_frames += 1
                if distracted_frames >= DISTRACTED_THRESH: is_distracted = True
            else:
                distracted_frames = 0
                
            if abs(gaze_dev) > GAZE_THRESH_VAL:
                gaze_frames += 1
                if gaze_frames >= GAZE_AWAY_THRESH: is_gaze_away = True
            else:
                gaze_frames = 0
                
            if has_headphones:
                headphone_frames += 1
                if headphone_frames >= HEADPHONE_THRESH: is_headphones = True
            else:
                headphone_frames = 0

            if has_phone:
                phone_frames += 1
                if phone_frames >= PHONE_THRESH: is_phone = True
            else:
                phone_frames = 0

            if yawn_ratio > YAWN_DARK_THRESH:
                yawn_frames += 1
                if yawn_frames >= YAWN_THRESH: is_yawning = True
            else:
                yawn_frames = 0

            if is_drowsy:
                cv2.putText(frame, "DROWSY!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 255), 3)
            elif is_yawning:
                cv2.putText(frame, "YAWNING!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 165, 255), 3)
            elif is_distracted:
                cv2.putText(frame, "DISTRACTED!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 255), 3)
            elif is_gaze_away:
                cv2.putText(frame, "LOOK AT ROAD!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 255), 3)
            elif is_phone:
                cv2.putText(frame, "PHONE DETECTED!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 255), 3)
            elif is_headphones:
                cv2.putText(frame, "HEADPHONES DETECTED!", (50, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 255), 3)
        else:
            if not ret:
                # Reset statuses if camera goes offline
                is_drowsy = False
                is_distracted = False
                is_gaze_away = False
                is_headphones = False
                is_phone = False
                is_yawning = False

        frame_counter += 1

        # Encode frame
        _, buffer = cv2.imencode('.jpg', frame, [int(cv2.IMWRITE_JPEG_QUALITY), 60])
        b64_frame = base64.b64encode(buffer).decode('utf-8')
        
        # Prepare output JSON
        output = {
            "drowsy": is_drowsy,
            "distracted": is_distracted,
            "gaze_away": is_gaze_away,
            "headphones": is_headphones,
            "phone": is_phone,
            "yawning": is_yawning,
            "frame": b64_frame
        }
        
        # Write to stdout
        try:
            sys.stdout.write(json.dumps(output) + "\n")
            sys.stdout.flush()
        except Exception as e:
            with open("vision_worker.log", "a") as f:
                f.write(f"Stdout error: {e}\n")
        
        time.sleep(0.033)

if __name__ == "__main__":
    import os
    with open("vision_worker.log", "a") as f:
        f.write(f"Started vision worker at {time.time()} in {os.getcwd()}\n")
    try:
        main()
    except Exception as e:
        with open("vision_worker.log", "a") as f:
            f.write(f"Fatal error: {e}\n")
