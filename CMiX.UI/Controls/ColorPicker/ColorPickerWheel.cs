// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using CMiX.UI.Drag;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.ColorPicker
{
    // The hue and saturation disc of the color picker. A press sets the color, and a drag moves the point that sets it.
    [TemplatePart(PART_CursorEllipse, typeof(Ellipse))]
    public class ColorPickerWheel : ColorPickerBase, IDragTarget
    {
        private const string PART_CursorEllipse = "PART_CursorEllipse";

        private Ellipse? _cursorEllipse;
        private DragGesture? _gesture;

        // The point that sets the color during a drag. It stays on the disc.
        private Point _point;

        // The hue and the saturation before the press, for a cancel.
        private double _pressHue;
        private double _pressSaturation;

        protected override Type StyleKeyOverride => typeof(ColorPickerWheel);

        public ColorPickerWheel()
        {
            PointerPressed += OnPointerPressed;
            ColorChanged += ColorPickerWheel_ColorChanged;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _cursorEllipse = e.NameScope.Find<Ellipse>(PART_CursorEllipse);

            SetCursor();
        }

        private void ColorPickerWheel_ColorChanged(object? sender, ColorRoutedEventArgs e) => SetCursor();

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            if (_gesture != null)
                return;

            _pressHue = Color.HsvHue;
            _pressSaturation = Color.HsvSaturation;
            _gesture = DragGesture.StartWithHiddenCursor(this, this, this, e);
            _point = ClampToDisc(e.GetPosition(this));
            SetColor(_point);
            PseudoClasses.Set(":dragging", true);
            e.Handled = true;
        }

        // The point stays on the disc, so a drag back from far outside moves the indicator at once, as in Blender.
        void IDragTarget.DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers)
        {
            if (modifiers.HasFlag(KeyModifiers.Shift))
                delta *= CursorWin32.FineSpeed;

            _point = ClampToDisc(_point + delta);
            SetColor(_point);
            SetCursor();
        }

        void IDragTarget.Click()
        {
        }

        void IDragTarget.Restore()
        {
            Color.HsvHue = _pressHue;
            Color.HsvSaturation = _pressSaturation;
            Color.UpdateEverything();
        }

        // The cursor goes back on the indicator of the color. The indicator is inside the circle.
        Point IDragTarget.CursorHome() => GetColorLocation() ?? _point;

        void IDragTarget.DragEnded()
        {
            PseudoClasses.Set(":dragging", false);
            _gesture = null;
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
        }

        private void SetCursor()
        {
            if (_cursorEllipse == null)
                return;

            Point? location = GetColorLocation();
            if (location == null)
                return;

            Canvas.SetLeft(_cursorEllipse, location.Value.X - _cursorEllipse.Width / 2);
            Canvas.SetTop(_cursorEllipse, location.Value.Y - _cursorEllipse.Height / 2);
        }


        private void SetColor(Point mousePosition)
        {
            if (_cursorEllipse == null)
                return;

            var centerPoint = new Point(Width / 2, Height / 2);

            var radius = (Height - _cursorEllipse.Height) / 2;

            var dx = Math.Abs(mousePosition.X - centerPoint.X);
            var dy = Math.Abs(mousePosition.Y - centerPoint.Y);

            // At the exact center there is no direction. The color has no saturation and keeps its hue.
            if (dx == 0 && dy == 0)
            {
                Color.HsvSaturation = 0;
                Color.UpdateEverything();
                return;
            }

            var angle = Math.Atan(dy / dx) / Math.PI * 180;
            var distance = Math.Pow(Math.Pow(dx, 2) + Math.Pow(dy, 2), 0.5);
            var saturation = distance / radius;

            if (mousePosition.X < centerPoint.X)
                angle = 180 - angle;

            if (mousePosition.Y > centerPoint.Y)
                angle = 360 - angle;

            Color.HsvHue = angle;
            Color.HsvSaturation = saturation;

            if (saturation > 1.0)
                Color.HsvSaturation = 1.0;

            Color.UpdateEverything();
        }

        // The point with the same direction from the center, and a distance of at most the radius of the indicator.
        private Point ClampToDisc(Point point)
        {
            if (_cursorEllipse == null)
                return point;

            var center = new Point(Width / 2, Height / 2);
            var radius = (Height - _cursorEllipse.Height) / 2;
            global::Avalonia.Vector fromCenter = point - center;
            var distance = fromCenter.Length;
            if (distance <= radius)
                return point;

            return center + fromCenter * (radius / distance);
        }

        private Point? GetColorLocation()
        {
            if (_cursorEllipse == null)
                return null;

            var angle = Color.HsvHue * Math.PI / 180;
            var radius = (Height - _cursorEllipse.Height) / 2 * Color.HsvSaturation;

            var centerPoint = new Point(Width / 2, Height / 2);

            var x = centerPoint.X + Math.Cos(angle) * radius;
            var y = centerPoint.Y - Math.Sin(angle) * radius;

            return new Point(x, y);
        }
    }
}
