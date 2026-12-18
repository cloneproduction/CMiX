// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using CMiX.UI.Controls.Number;

namespace CMiX.UI.Controls.ColorPicker
{
    // Gives a slider of a color picker its own color state, and keeps the state and the selected color the same.
    public class ColorSliderBehavior : Behavior<SliderCMiX>, IColorStateStorage
    {
        public static readonly StyledProperty<ColorState> ColorStateProperty =
            AvaloniaProperty.Register<ColorSliderBehavior, ColorState>(
                nameof(ColorState), new ColorState(0, 0, 0, 1, 0, 0, 0, 0, 0));
        public ColorState ColorState
        {
            get => GetValue(ColorStateProperty);
            set => SetValue(ColorStateProperty, value);
        }


        public static readonly StyledProperty<Color> SelectedColorProperty =
            AvaloniaProperty.Register<ColorSliderBehavior, Color>(nameof(SelectedColor), Colors.Black);
        public Color SelectedColor
        {
            get => GetValue(SelectedColorProperty);
            set => SetValue(SelectedColorProperty, value);
        }

        public static readonly RoutedEvent<ColorRoutedEventArgs> ColorChangedEvent =
            RoutedEvent.Register<ColorSliderBehavior, ColorRoutedEventArgs>(
                "ColorChanged", RoutingStrategies.Bubble);
        public static void AddColorChangedHandler(Interactive element, EventHandler<ColorRoutedEventArgs> handler)
        {
            element.AddHandler(ColorChangedEvent, handler);
        }
        public static void RemoveColorChangedHandler(Interactive element, EventHandler<ColorRoutedEventArgs> handler)
        {
            element.RemoveHandler(ColorChangedEvent, handler);
        }


        private bool ignoreColorChange;
        private bool ignoreColorPropertyChange;
        private Color previousColor = global::Avalonia.Media.Color.FromArgb(5, 5, 5, 5);
        public ObservableColor? Color { get; set; }


        static ColorSliderBehavior()
        {
            ColorStateProperty.Changed.AddClassHandler<ColorSliderBehavior>(OnColorStatePropertyChange);
            SelectedColorProperty.Changed.AddClassHandler<ColorSliderBehavior>(OnSelectedColorPropertyChange);
        }


        private static void OnColorStatePropertyChange(ColorSliderBehavior behavior, AvaloniaPropertyChangedEventArgs args)
        {
            behavior.Color?.UpdateEverything();
        }

        private static void OnSelectedColorPropertyChange(ColorSliderBehavior sender, AvaloniaPropertyChangedEventArgs args)
        {
            if (sender.ignoreColorPropertyChange || sender.Color is null)
                return;

            var newValue = args.GetNewValue<Color>();
            sender.ignoreColorChange = true;
            sender.Color.Alpha = newValue.A / 255d;
            sender.Color.Red = newValue.R / 255d;
            sender.Color.Green = newValue.G / 255d;
            sender.Color.Blue = newValue.B / 255d;
            sender.ignoreColorChange = false;
        }


        protected override void OnAttached()
        {
            base.OnAttached();
            Color = new ObservableColor(this);
            Color.PropertyChanged += Color_PropertyChanged;
            if (AssociatedObject is not null)
                AddColorChangedHandler(AssociatedObject, OnColorChanged);
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();
            if (Color is not null)
                Color.PropertyChanged -= Color_PropertyChanged;
            if (AssociatedObject is not null)
                RemoveColorChangedHandler(AssociatedObject, OnColorChanged);
        }

        private void Color_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (Color is null)
                return;

            var newColor = global::Avalonia.Media.Color.FromArgb(
                (byte)Math.Round(Color.Alpha * 255),
                (byte)Math.Round(Color.Red * 255),
                (byte)Math.Round(Color.Green * 255),
                (byte)Math.Round(Color.Blue * 255));
            if (newColor != previousColor)
            {
                AssociatedObject?.RaiseEvent(new ColorRoutedEventArgs(ColorChangedEvent, newColor));
                previousColor = newColor;
            }
        }

        private void OnColorChanged(object? sender, ColorRoutedEventArgs e)
        {
            if (!ignoreColorChange)
            {
                ignoreColorPropertyChange = true;
                SelectedColor = e.Color;
                ignoreColorPropertyChange = false;
            }
        }
    }
}
