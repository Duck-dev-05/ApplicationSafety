using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ApplicationSafety.Controls
{
    public partial class GearSelector : UserControl
    {
        public static readonly DependencyProperty CurrentGearProperty =
            DependencyProperty.Register(nameof(CurrentGear), typeof(string), typeof(GearSelector), 
                new PropertyMetadata("D", OnCurrentGearChanged));

        public string CurrentGear
        {
            get => (string)GetValue(CurrentGearProperty);
            set => SetValue(CurrentGearProperty, value);
        }

        public GearSelector()
        {
            InitializeComponent();
        }

        private static void OnCurrentGearChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GearSelector selector)
            {
                selector.UpdateGearDisplay((string)e.NewValue);
            }
        }

        public void UpdateGearDisplay(string gear)
        {
            // Reset all gear backgrounds to collapsed
            GearP_Background.Visibility = Visibility.Collapsed;
            GearR_Background.Visibility = Visibility.Collapsed;
            GearN_Background.Visibility = Visibility.Collapsed;
            GearS_Background.Visibility = Visibility.Collapsed;
            GearL_Background.Visibility = Visibility.Collapsed;

            // Reset all gear text to dim style
            GearP.Style = (Style)FindResource("GearText");
            GearR.Style = (Style)FindResource("GearText");
            GearN.Style = (Style)FindResource("GearText");
            GearS.Style = (Style)FindResource("GearText");
            GearL.Style = (Style)FindResource("GearText");

            // Reset GearD to default state
            GearD.FontSize = 26;
            GearD.FontWeight = FontWeights.Black;
            GearD.Foreground = (Brush)FindResource("TextDim");
            GearD.Margin = new Thickness(0);

            // Highlight the selected gear
            switch (gear)
            {
                case "P":
                    GearP_Background.Visibility = Visibility.Visible;
                    GearP.Style = null;
                    GearP.FontSize = 26;
                    GearP.FontWeight = FontWeights.Black;
                    GearP.Foreground = Brushes.White;
                    GearP.Margin = new Thickness(0);
                    break;
                case "R":
                    GearR_Background.Visibility = Visibility.Visible;
                    GearR.Style = null;
                    GearR.FontSize = 26;
                    GearR.FontWeight = FontWeights.Black;
                    GearR.Foreground = Brushes.White;
                    GearR.Margin = new Thickness(0);
                    break;
                case "N":
                    GearN_Background.Visibility = Visibility.Visible;
                    GearN.Style = null;
                    GearN.FontSize = 26;
                    GearN.FontWeight = FontWeights.Black;
                    GearN.Foreground = Brushes.White;
                    GearN.Margin = new Thickness(0);
                    break;
                case "D":
                    GearD_Background.Visibility = Visibility.Visible;
                    GearD.FontSize = 26;
                    GearD.FontWeight = FontWeights.Black;
                    GearD.Foreground = Brushes.White;
                    GearD.Margin = new Thickness(0);
                    break;
                case "S":
                    GearS_Background.Visibility = Visibility.Visible;
                    GearS.Style = null;
                    GearS.FontSize = 26;
                    GearS.FontWeight = FontWeights.Black;
                    GearS.Foreground = Brushes.White;
                    GearS.Margin = new Thickness(0);
                    break;
                case "L":
                    GearL_Background.Visibility = Visibility.Visible;
                    GearL.Style = null;
                    GearL.FontSize = 26;
                    GearL.FontWeight = FontWeights.Black;
                    GearL.Foreground = Brushes.White;
                    GearL.Margin = new Thickness(0);
                    break;
            }
        }
    }
}
