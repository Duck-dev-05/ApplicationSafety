import time
import json
import random
import socket

# Simulates vehicle telemetry (steering, brake, throttle, speed, lane_offset)
# Broadcasts via UDP to the C# application or other listeners.

UDP_IP = "127.0.0.1"
UDP_PORT = 5005

def main():
    print(f"Starting Mock Telemetry Simulator on {UDP_IP}:{UDP_PORT}")
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    
    speed = 0.0
    brake = 0.0
    throttle = 0.0
    steering = 0.0
    lane_offset = 0.0
    
    while True:
        # Simulate driving
        # Randomly adjust throttle and brake
        if random.random() < 0.1: # 10% chance to brake hard
            brake = random.uniform(0.5, 1.0)
            throttle = 0.0
        else:
            brake = max(0.0, brake - 0.1)
            throttle = min(1.0, throttle + 0.05)
            
        # Speed dynamics
        if brake > 0:
            speed = max(0, speed - (brake * 5.0))
        else:
            speed = min(35.0, speed + (throttle * 1.0)) # max ~120kmh
            
        # Steering dynamics
        steering += random.uniform(-0.1, 0.1)
        steering = max(-1.0, min(1.0, steering))
        
        # Lane offset (drifting)
        lane_offset += steering * 0.2
        if random.random() < 0.05: # sudden drift
            lane_offset += random.uniform(-0.5, 0.5)
            
        # Keep lane offset roughly constrained unless drifting hard
        if lane_offset > 1.0: lane_offset = 1.0
        if lane_offset < -1.0: lane_offset = -1.0
        
        telemetry = {
            "timestamp": int(time.time() * 1000),
            "speed": round(speed, 2),
            "brake": round(brake, 2),
            "throttle": round(throttle, 2),
            "steering": round(steering, 2),
            "lane_offset": round(lane_offset, 2)
        }
        
        try:
            message = json.dumps(telemetry).encode('utf-8')
            sock.sendto(message, (UDP_IP, UDP_PORT))
        except Exception as e:
            print(f"Error sending telemetry: {e}")
            
        time.sleep(0.1) # 10Hz telemetry

if __name__ == "__main__":
    main()
