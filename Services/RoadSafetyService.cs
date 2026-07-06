using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ApplicationSafety.Services
{
    public class RoadSafetyService : IDisposable
    {
        private Process _pythonProcess;
        private Thread _readThread;
        private volatile bool _isRunning;
        private readonly Dispatcher _uiDispatcher;

        public event Action<RoadVisionData> OnTtcUpdate;
        public event Action<WriteableBitmap> OnFrameUpdate;
        public event Action<double> OnCollisionRiskAlert;

        public RoadSafetyService()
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
                    Arguments = "-u road_vision_worker.py",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
                };

                string currentDir = AppDomain.CurrentDomain.BaseDirectory;
                while (currentDir != null && !File.Exists(Path.Combine(currentDir, "road_vision_worker.py")))
                {
                    var parent = Directory.GetParent(currentDir);
                    if (parent == null) break;
                    currentDir = parent.FullName;
                }
                
                if (File.Exists(Path.Combine(currentDir ?? "", "road_vision_worker.py")))
                {
                    processInfo.WorkingDirectory = currentDir;
                }
                else
                {
                    processInfo.WorkingDirectory = @"d:\Code\Hackathon\ApplicationSafety\ApplicationSafety";
                }

                _pythonProcess = Process.Start(processInfo);
                _isRunning = true;

                _pythonProcess.ErrorDataReceived += (s, e) => 
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        File.AppendAllText("csharp_debug.log", $"[Python Road Error] {e.Data}\n");
                        Debug.WriteLine("Python Road Error: " + e.Data);
                    }
                };
                _pythonProcess.BeginErrorReadLine();

                _readThread = new Thread(ReadLoop)
                {
                    IsBackground = true,
                    Name = "RoadMonitor-PythonReader"
                };
                _readThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                File.AppendAllText("csharp_debug.log", $"Exception in StartRoadCamera: {ex.Message}\n");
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
                        var data = JsonSerializer.Deserialize<RoadVisionData>(line);
                        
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
                            OnTtcUpdate?.Invoke(data);
                            
                            if (data.ttc < 2.5) // High risk threshold
                            {
                                OnCollisionRiskAlert?.Invoke(data.ttc);
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Road JSON Parse Error: " + ex.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine("Python Road ReadLoop error: " + e.Message);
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

    public class RoadVisionData
    {
        public double ttc { get; set; }
        public string object_type { get; set; }
        public double distance { get; set; }
        public string risk_level { get; set; }
        public string frame { get; set; }
    }
}
