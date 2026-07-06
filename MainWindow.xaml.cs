using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Speech.Synthesis;

namespace ApplicationSafety
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DispatcherTimer? _clockTimer;
        private DispatcherTimer? _turnSignalTimer;
        private bool _turnSignalLeftOn = false;
        private bool _turnSignalRightOn = false;
        private bool _headlightsOn = false;
        private bool _blinkState = false;
        private bool _isSilentMode = false;
        private int _currentDriveMode = 0;
        private readonly string[] _driveModes = { "SPORT MODE", "ECO MODE", "COMFORT MODE" };
        private string _currentGear = "D";
        private DriverSafetyService? _safetyService;
        private System.Windows.Controls.Image? _cameraPreviewImage;
        private System.Windows.Controls.TextBlock? _safetyStatusText;
        private System.Windows.Controls.TextBlock? _tripScoreText;
        private System.Windows.Controls.TextBlock? _ttcRiskText;
        private SpeechSynthesizer? _synthesizer;
        
        private FleetSafeDrivingScoreEngine? _scoreEngine;
        private DispatcherTimer? _simulatorTimer;
        private Random _random = new Random();
        
        private SafetyAlertType _currentSpeakingAlert = SafetyAlertType.None;

        public MainWindow()
        {
            InitializeComponent();
            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SetOutputToDefaultAudioDevice();
            
            InitializeClock();
            InitializeTurnSignals();
            InitializeSafetyMonitoring();
            this.KeyDown += MainWindow_KeyDown;
            DriveModeBorder.MouseLeftButtonUp += DriveModeBorder_MouseLeftButtonUp;
            this.Closing += MainWindow_Closing;
        }

        private void InitializeClock()
        {
            _clockTimer = new DispatcherTimer();
            _clockTimer.Interval = TimeSpan.FromSeconds(1);
            _clockTimer.Tick += UpdateClock;
            _clockTimer.Start();
            UpdateClock(null!, null!);
        }

        private void UpdateClock(object? sender, EventArgs? e)
        {
            ClockText.Text = DateTime.Now.ToString("HH:mm");
        }

        private void InitializeTurnSignals()
        {
            _turnSignalTimer = new DispatcherTimer();
            _turnSignalTimer.Interval = TimeSpan.FromMilliseconds(500);
            _turnSignalTimer.Tick += BlinkTurnSignals;
        }

        private void InitializeSafetyMonitoring()
        {
            _safetyService = new DriverSafetyService();
            _safetyService.OnSafetyAlert += OnSafetyAlert;
            _safetyService.OnFrameUpdate += OnFrameUpdate;
            
            // Get references to camera panel elements
            _cameraPreviewImage = CameraPreviewImage;
            _safetyStatusText = SafetyStatusText;
            _tripScoreText = TripScoreText;
            _ttcRiskText = TtcRiskText;
            
            // Initialize Engine
            _scoreEngine = new FleetSafeDrivingScoreEngine();
            _scoreEngine.StartApiServer(8080);
            
            // Start TTC Simulator
            _simulatorTimer = new DispatcherTimer();
            _simulatorTimer.Interval = TimeSpan.FromMilliseconds(2000); // Check every 2s
            _simulatorTimer.Tick += SimulateTelemetry;
            _simulatorTimer.Start();

            // Start camera monitoring
            if (!_safetyService.StartCamera())
            {
                var warnBrush = (Brush?)FindResource("Warn");
                if (_safetyStatusText != null)
                {
                    _safetyStatusText.Text = "NO CAMERA";
                    if (warnBrush != null)
                        _safetyStatusText.Foreground = warnBrush;
                }
            }
        }

        private void SimulateTelemetry(object? sender, EventArgs e)
        {
            if (_ttcRiskText == null) return;
            
            // Simulate TTC between 1.0 and 8.0 seconds
            double ttc = 2.0 + (_random.NextDouble() * 6.0);
            
            // 5% chance of a sudden near-miss
            if (_random.NextDouble() < 0.05)
                ttc = 1.2;

            if (ttc < 2.5)
            {
                _ttcRiskText.Text = $"{ttc:F1}s WARN";
                _ttcRiskText.Foreground = (Brush?)FindResource("Warn") ?? Brushes.Orange;
                _scoreEngine?.RecordVehicleEvent(VehicleEventType.NearMiss, ttc);
                UpdateScoreUI();
                PlayWarningSound(SafetyAlertType.None); // Beep for collision risk
            }
            else
            {
                _ttcRiskText.Text = $"{ttc:F1}s SAFE";
                _ttcRiskText.Foreground = (Brush?)FindResource("Cyan") ?? Brushes.Cyan;
            }
        }

        private void UpdateScoreUI()
        {
            if (_tripScoreText != null && _scoreEngine != null)
            {
                int score = _scoreEngine.CurrentScore;
                _tripScoreText.Text = score.ToString();
                if (score < 80)
                    _tripScoreText.Foreground = (Brush?)FindResource("Warn") ?? Brushes.Orange;
                if (score < 60)
                    _tripScoreText.Foreground = (Brush?)FindResource("Danger") ?? Brushes.Red;
            }
        }

        private void OnSafetyAlert(bool isDanger, SafetyAlertType alertType)
        {
            Dispatcher.Invoke(() =>
            {
                var warnBrush = (Brush?)FindResource("Warn");
                var warnDimBrush = (Brush?)FindResource("WarnDim");
                var successBrush = (Brush?)FindResource("Success");
                var successDimBrush = (Brush?)FindResource("SuccessDim");
                
                if (isDanger && warnBrush != null && warnDimBrush != null)
                {
                    if (_safetyStatusText != null)
                    {
                        _scoreEngine?.RecordDriverBehavior(alertType);
                        string timePrefix = DateTime.Now.ToString("HH:mm:ss") + " - ";
                        
                        switch (alertType)
                        {
                            case SafetyAlertType.Drowsiness:
                                _safetyStatusText.Text = timePrefix + "DROWSY!";
                                PlayWarningSound(SafetyAlertType.Drowsiness);
                                break;
                            case SafetyAlertType.Distraction:
                                _safetyStatusText.Text = timePrefix + "DISTRACTED!";
                                PlayWarningSound(SafetyAlertType.Distraction);
                                break;
                            case SafetyAlertType.GazeAway:
                                _safetyStatusText.Text = timePrefix + "LOOK AT ROAD!";
                                PlayWarningSound(SafetyAlertType.GazeAway);
                                break;
                            case SafetyAlertType.Headphones:
                                _safetyStatusText.Text = timePrefix + "HEADPHONES DETECTED!";
                                PlayWarningSound(SafetyAlertType.Headphones);
                                break;
                            case SafetyAlertType.Phone:
                                _safetyStatusText.Text = timePrefix + "PHONE DETECTED!";
                                PlayWarningSound(SafetyAlertType.Phone);
                                break;
                            case SafetyAlertType.Yawning:
                                _safetyStatusText.Text = timePrefix + "FATIGUE WARNING!";
                                PlayWarningSound(SafetyAlertType.Yawning);
                                break;
                            default:
                                _safetyStatusText.Text = timePrefix + "WARNING!";
                                PlayWarningSound(SafetyAlertType.None);
                                break;
                        }
                        _safetyStatusText.Foreground = warnBrush;
                        if (SafetyStatusBorder != null)
                            SafetyStatusBorder.Background = warnDimBrush;
                        UpdateScoreUI();
                    }
                    WarningAlert.Visibility = Visibility.Visible;
                }
                else if (successBrush != null && successDimBrush != null)
                {
                    if (_safetyStatusText != null)
                    {
                        _safetyStatusText.Text = "SAFE";
                        _safetyStatusText.Foreground = successBrush;
                        if (SafetyStatusBorder != null)
                            SafetyStatusBorder.Background = successDimBrush;
                    }
                    WarningAlert.Visibility = Visibility.Collapsed;
                    PlayClearedSound();
                }
            });
        }

        private void PlayWarningSound(SafetyAlertType alertType)
        {
            if (_isSilentMode) return;
            
            if (_synthesizer != null && _synthesizer.State == SynthesizerState.Speaking)
            {
                // Drowsiness is the highest priority. If we are currently speaking something else, cancel it!
                if (alertType == SafetyAlertType.Drowsiness && _currentSpeakingAlert != SafetyAlertType.Drowsiness)
                {
                    _synthesizer.SpeakAsyncCancelAll();
                }
                else
                {
                    return; // Otherwise wait for the current speech to finish
                }
            }

            _currentSpeakingAlert = alertType;

            Task.Run(() =>
            {
                try
                {
                    switch (alertType)
                    {
                        case SafetyAlertType.Drowsiness:
                            _synthesizer?.SpeakAsync("Warning! You appear to be falling asleep. Please pull over immediately.");
                            break;
                        case SafetyAlertType.Distraction:
                            _synthesizer?.SpeakAsync("Please keep your eyes on the road.");
                            break;
                        case SafetyAlertType.GazeAway:
                            _synthesizer?.SpeakAsync("Attention! Look at the road ahead.");
                            break;
                        case SafetyAlertType.Headphones:
                            _synthesizer?.SpeakAsync("Headphones detected. Please remove them for your safety.");
                            break;
                        case SafetyAlertType.Phone:
                            _synthesizer?.SpeakAsync("Phone detected. Please put your phone away.");
                            break;
                        case SafetyAlertType.Yawning:
                            _synthesizer?.SpeakAsync("You seem tired. Consider taking a break.");
                            break;
                        default:
                            System.Media.SystemSounds.Exclamation.Play();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Sound playback failed: {ex.Message}");
                }
            });
        }

        private void PlayClearedSound()
        {
            Task.Run(() =>
            {
                try
                {
                    // Soft single chime to confirm the warning has cleared
                    System.Media.SystemSounds.Asterisk.Play();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Clear sound playback failed: {ex.Message}");
                }
            });
        }

        private void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            _isSilentMode = !_isSilentMode;
            if (_isSilentMode)
            {
                MuteIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.VolumeOff;
                MuteIcon.Foreground = (Brush?)FindResource("Warn") ?? Brushes.Red;
                _synthesizer?.SpeakAsyncCancelAll();
            }
            else
            {
                MuteIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.VolumeHigh;
                MuteIcon.Foreground = (Brush?)FindResource("TextDim") ?? Brushes.Gray;
            }
        }

        private void OnFrameUpdate(WriteableBitmap bitmap)
        {
            Dispatcher.Invoke(() =>
            {
                if (_cameraPreviewImage != null)
                    _cameraPreviewImage.Source = bitmap;
            });
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _safetyService?.Dispose();
            _synthesizer?.Dispose();
            _scoreEngine?.Dispose();
        }

        private void BlinkTurnSignals(object? sender, EventArgs? e)
        {
            _blinkState = !_blinkState;
            
            var warnBrush = (Brush?)FindResource("Warn");
            var textDimBrush = (Brush?)FindResource("TextDim");
            
            if (_turnSignalLeftOn && warnBrush != null && textDimBrush != null)
            {
                TurnSignalLeft.Opacity = _blinkState ? 1.0 : 0.3;
                TurnSignalLeft.Foreground = _blinkState ? warnBrush : textDimBrush;
            }
            else if (textDimBrush != null)
            {
                TurnSignalLeft.Opacity = 0.3;
                TurnSignalLeft.Foreground = textDimBrush;
            }

            if (_turnSignalRightOn && warnBrush != null && textDimBrush != null)
            {
                TurnSignalRight.Opacity = _blinkState ? 1.0 : 0.3;
                TurnSignalRight.Foreground = _blinkState ? warnBrush : textDimBrush;
            }
            else if (textDimBrush != null)
            {
                TurnSignalRight.Opacity = 0.3;
                TurnSignalRight.Foreground = textDimBrush;
            }
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            // Toggle left turn signal with Left Arrow
            if (e.Key == Key.Left)
            {
                _turnSignalLeftOn = !_turnSignalLeftOn;
                if (_turnSignalLeftOn)
                {
                    _turnSignalRightOn = false;
                    _turnSignalTimer.Start();
                }
                else if (!_turnSignalRightOn)
                {
                    _turnSignalTimer.Stop();
                    ResetTurnSignals();
                }
            }

            // Toggle right turn signal with Right Arrow
            if (e.Key == Key.Right)
            {
                _turnSignalRightOn = !_turnSignalRightOn;
                if (_turnSignalRightOn)
                {
                    _turnSignalLeftOn = false;
                    _turnSignalTimer.Start();
                }
                else if (!_turnSignalLeftOn)
                {
                    _turnSignalTimer.Stop();
                    ResetTurnSignals();
                }
            }

            // Toggle headlights with H key
            if (e.Key == Key.H)
            {
                ToggleHeadlights();
            }

            // Toggle warning alert with W key
            if (e.Key == Key.W)
            {
                ToggleWarningAlert();
            }

            // Change gear with P, R, N, D, S, L keys
            if (e.Key == Key.P) ChangeGear("P");
            else if (e.Key == Key.R) ChangeGear("R");
            else if (e.Key == Key.N) ChangeGear("N");
            else if (e.Key == Key.D) ChangeGear("D");
            else if (e.Key == Key.S) ChangeGear("S");
            else if (e.Key == Key.L) ChangeGear("L");
        }

        private void ResetTurnSignals()
        {
            var textDimBrush = (Brush?)FindResource("TextDim");
            if (textDimBrush != null)
            {
                TurnSignalLeft.Opacity = 0.3;
                TurnSignalLeft.Foreground = textDimBrush;
                TurnSignalRight.Opacity = 0.3;
                TurnSignalRight.Foreground = textDimBrush;
            }
            _blinkState = false;
        }

        private void ToggleHeadlights()
        {
            _headlightsOn = !_headlightsOn;
            var cyanBrush = (Brush?)FindResource("Cyan");
            var textDimBrush = (Brush?)FindResource("TextDim");
            
            if (cyanBrush != null && textDimBrush != null)
            {
                HeadlightIndicator.Foreground = _headlightsOn ? cyanBrush : textDimBrush;
            }
        }

        private void ToggleWarningAlert()
        {
            WarningAlert.Visibility = WarningAlert.Visibility == Visibility.Collapsed
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void DriveModeBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _currentDriveMode = (_currentDriveMode + 1) % _driveModes.Length;
            DriveModeText.Text = _driveModes[_currentDriveMode];
            
            var textDimBrush = (Brush?)FindResource("TextDim");
            var successBrush = (Brush?)FindResource("Success");
            var cyanBrush = (Brush?)FindResource("Cyan");
            
            // Change color based on mode
            switch (_currentDriveMode)
            {
                case 0: // SPORT
                    if (textDimBrush != null)
                        DriveModeText.Foreground = textDimBrush;
                    break;
                case 1: // ECO
                    if (successBrush != null)
                        DriveModeText.Foreground = successBrush;
                    break;
                case 2: // COMFORT
                    if (cyanBrush != null)
                        DriveModeText.Foreground = cyanBrush;
                    break;
            }
        }

        private void ChangeGear(string newGear)
        {
            _currentGear = newGear;
            GearSelector.UpdateGearDisplay(newGear);
        }
    }
}