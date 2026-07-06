using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace ApplicationSafety.Controls
{
    public partial class GaugeCard : UserControl
    {
        public static readonly DependencyProperty IconKindProperty =
            DependencyProperty.Register(nameof(IconKind), typeof(PackIconKind), typeof(GaugeCard), 
                new PropertyMetadata(PackIconKind.None, OnIconKindChanged));

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(GaugeCard), 
                new PropertyMetadata("TITLE", OnTitleChanged));

        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(string), typeof(GaugeCard), 
                new PropertyMetadata("0", OnValueChanged));

        public static readonly DependencyProperty SubtitleProperty =
            DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(GaugeCard), 
                new PropertyMetadata("Subtitle", OnSubtitleChanged));

        public static readonly DependencyProperty ProgressValueProperty =
            DependencyProperty.Register(nameof(ProgressValue), typeof(double), typeof(GaugeCard), 
                new PropertyMetadata(0.0, OnProgressValueChanged));

        public static readonly DependencyProperty IconBrushProperty =
            DependencyProperty.Register(nameof(IconBrush), typeof(Brush), typeof(GaugeCard), 
                new PropertyMetadata(null, OnIconBrushChanged));

        public static readonly DependencyProperty ValueBrushProperty =
            DependencyProperty.Register(nameof(ValueBrush), typeof(Brush), typeof(GaugeCard), 
                new PropertyMetadata(null, OnValueBrushChanged));

        public PackIconKind IconKind
        {
            get => (PackIconKind)GetValue(IconKindProperty);
            set => SetValue(IconKindProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string Value
        {
            get => (string)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public string Subtitle
        {
            get => (string)GetValue(SubtitleProperty);
            set => SetValue(SubtitleProperty, value);
        }

        public double ProgressValue
        {
            get => (double)GetValue(ProgressValueProperty);
            set => SetValue(ProgressValueProperty, value);
        }

        public Brush IconBrush
        {
            get => (Brush)GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public Brush ValueBrush
        {
            get => (Brush)GetValue(ValueBrushProperty);
            set => SetValue(ValueBrushProperty, value);
        }

        public GaugeCard()
        {
            InitializeComponent();
        }

        private static void OnIconKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card)
            {
                card.Icon.Kind = (PackIconKind)e.NewValue;
            }
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card)
            {
                card.TitleText.Text = (string)e.NewValue;
            }
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card)
            {
                card.ValueText.Text = (string)e.NewValue;
            }
        }

        private static void OnSubtitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card)
            {
                card.SubtitleText.Text = (string)e.NewValue;
            }
        }

        private static void OnProgressValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card)
            {
                card.ProgressBar.Value = (double)e.NewValue;
            }
        }

        private static void OnIconBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card && e.NewValue is Brush brush)
            {
                card.Icon.Foreground = brush;
            }
        }

        private static void OnValueBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is GaugeCard card && e.NewValue is Brush brush)
            {
                card.ValueText.Foreground = brush;
            }
        }
    }
}
