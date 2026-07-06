using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ApplicationSafety
{
    public class DriverSafetyService : IDisposable
    {
        private Process _pythonProcess;
        private Thread _readThread;
        private volatile bool _isRunning;
        private readonly Dispatcher _uiDispatcher;

        public event Action<bool, SafetyAlertType> OnSafetyAlert;
        public event Action<WriteableBitmap> OnFrameUpdate;

        public DriverSafetyService()
        {
            _uiDispatcher = Dispatcher.CurrentDispatcher;
        }

        public bool StartCamera()
        {
            try
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = @"C:\Python314\python.exe",
                    Arguments = "-u vision_worker.py", // -u for unbuffered stdout
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
                };

                // In hackathon dev environments, BaseDirectory is usually bin\Debug\net..., we want the project root where vision_worker.py is.
                // We'll search upwards for the python file just in case.
                string currentDir = AppDomain.CurrentDomain.BaseDirectory;
                while (currentDir != null && !File.Exists(Path.Combine(currentDir, "vision_worker.py")))
                {
                    var parent = Directory.GetParent(currentDir);
                    if (parent == null) break;
                    currentDir = parent.FullName;
                }
                
                if (File.Exists(Path.Combine(currentDir ?? "", "vision_worker.py")))
                {
                    processInfo.WorkingDirectory = currentDir;
                }
                else
                {
                    // Fallback to absolute path from IDE
                    processInfo.WorkingDirectory = @"d:\Code\Hackathon\ApplicationSafety\ApplicationSafety";
                }

                _pythonProcess = Process.Start(processInfo);
                _isRunning = true;

                // Log any Python stderr for debugging
                _pythonProcess.ErrorDataReceived += (s, e) => 
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        File.AppendAllText("csharp_debug.log", $"[Python Error] {e.Data}\n");
                        Debug.WriteLine("Python Error: " + e.Data);
                    }
                };
                _pythonProcess.BeginErrorReadLine();

                File.AppendAllText("csharp_debug.log", $"Successfully started Python process with ID: {_pythonProcess.Id}\n");

                _readThread = new Thread(ReadLoop)
                {
                    IsBackground = true,
                    Name = "DriverMonitor-PythonReader"
                };
                _readThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                File.AppendAllText("csharp_debug.log", $"Exception in StartCamera: {ex.Message}\n");
                MessageBox.Show($"Failed to start python vision worker: {ex.Message}", "Camera Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        public void StopCamera()
        {
            _isRunning = false;
            if (_pythonProcess != null && !_pythonProcess.HasExited)
            {
                _pythonProcess.Kill();
            }
            _readThread?.Join(500);
        }

        private void ReadLoop()
        {
            try
            {
                using var reader = _pythonProcess.StandardOutput;
                while (_isRunning && !_pythonProcess.HasExited)
                {
                    string line = reader.ReadLine();
                    if (string.IsNullOrEmpty(line)) continue;

                    try
                    {
                        var data = JsonSerializer.Deserialize<VisionData>(line);
                        
                        bool alertActive = false;
                        SafetyAlertType alertType = SafetyAlertType.None;

                        if (data.drowsy)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.Drowsiness;
                        }
                        else if (data.yawning)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.Yawning;
                        }
                        else if (data.headphones)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.Headphones;
                        }
                        else if (data.phone)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.Phone;
                        }
                        else if (data.distracted)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.Distraction;
                        }
                        else if (data.gaze_away)
                        {
                            alertActive = true;
                            alertType = SafetyAlertType.GazeAway;
                        }

                        // Decode base64 frame
                        WriteableBitmap bmp = null;
                        if (!string.IsNullOrEmpty(data.frame))
                        {
                            byte[] imageBytes = Convert.FromBase64String(data.frame);
                            bmp = DecodeImage(imageBytes);
                        }

                        _uiDispatcher.BeginInvoke(DispatcherPriority.Render, () =>
                        {
                            if (bmp != null)
                            {
                                OnFrameUpdate?.Invoke(bmp);
                            }
                            OnSafetyAlert?.Invoke(alertActive, alertType);
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("JSON Parse Error: " + ex.Message + " | Line: " + line);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine("Python ReadLoop error: " + e.Message);
            }
        }

        private WriteableBitmap DecodeImage(byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0) return null;
            try
            {
                using var ms = new MemoryStream(imageData);
                var decoder = new JpegBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                var bmpSource = decoder.Frames[0];
                var wbmp = new WriteableBitmap(bmpSource);
                wbmp.Freeze();
                return wbmp;
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            StopCamera();
        }
    }

    public class VisionData
    {
        public bool drowsy { get; set; }
        public bool distracted { get; set; }
        public bool gaze_away { get; set; }
        public bool headphones { get; set; }
        public bool phone { get; set; }
        public bool yawning { get; set; }
        public string frame { get; set; }
    }

    public enum SafetyAlertType
    {
        None,
        Drowsiness,
        Distraction,
        GazeAway,
        Headphones,
        Phone,
        Yawning
    }
}
