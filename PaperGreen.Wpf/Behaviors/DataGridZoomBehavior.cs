using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PaperGreen.Wpf.Behaviors
{
    public static class DataGridZoomBehavior
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(DataGridZoomBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(DependencyObject element, bool value)
            => element.SetValue(IsEnabledProperty, value);

        public static bool GetIsEnabled(DependencyObject element)
            => (bool)element.GetValue(IsEnabledProperty);

        public static readonly DependencyProperty ZoomProperty =
            DependencyProperty.RegisterAttached(
                "Zoom",
                typeof(double),
                typeof(DataGridZoomBehavior),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnZoomChanged));

        public static void SetZoom(DependencyObject element, double value)
            => element.SetValue(ZoomProperty, value);

        public static double GetZoom(DependencyObject element)
            => (double)element.GetValue(ZoomProperty);

        public static readonly DependencyProperty StepProperty =
            DependencyProperty.RegisterAttached(
                "Step",
                typeof(double),
                typeof(DataGridZoomBehavior),
                new PropertyMetadata(0.1));

        public static void SetStep(DependencyObject element, double value)
            => element.SetValue(StepProperty, value);

        public static double GetStep(DependencyObject element)
            => (double)element.GetValue(StepProperty);

        public static readonly DependencyProperty MinZoomProperty =
            DependencyProperty.RegisterAttached(
                "MinZoom",
                typeof(double),
                typeof(DataGridZoomBehavior),
                new PropertyMetadata(0.7));

        public static void SetMinZoom(DependencyObject element, double value)
            => element.SetValue(MinZoomProperty, value);

        public static double GetMinZoom(DependencyObject element)
            => (double)element.GetValue(MinZoomProperty);

        public static readonly DependencyProperty MaxZoomProperty =
            DependencyProperty.RegisterAttached(
                "MaxZoom",
                typeof(double),
                typeof(DataGridZoomBehavior),
                new PropertyMetadata(1.6));

        public static void SetMaxZoom(DependencyObject element, double value)
            => element.SetValue(MaxZoomProperty, value);

        public static double GetMaxZoom(DependencyObject element)
            => (double)element.GetValue(MaxZoomProperty);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not UIElement ui) return;

            if ((bool)e.NewValue)
                ui.PreviewMouseWheel += Ui_PreviewMouseWheel;
            else
                ui.PreviewMouseWheel -= Ui_PreviewMouseWheel;
        }

        private static void Ui_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
                return;

            if (sender is not DependencyObject d)
                return;

            double zoom = GetZoom(d);
            double step = GetStep(d);
            double min = GetMinZoom(d);
            double max = GetMaxZoom(d);

            zoom += e.Delta > 0 ? step : -step;
            zoom = Math.Clamp(zoom, min, max);

            SetZoom(d, zoom);
            e.Handled = true;
        }

        private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;

            double zoom = (double)e.NewValue;
            fe.LayoutTransform = new ScaleTransform(zoom, zoom);
        }
    }
}