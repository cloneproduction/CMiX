// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Converters;
using CMiX.UI.Panels;

namespace CMiX.UI.Controls.Parts
{
    // A border with the corners of its place and the full outline. The radius is CornerRadiusAll and the line is OutlineThickness, read live.
    public class BorderPositioned : Border
    {
        // True: the content is clipped to the round corners. For content that is not a border, for example a checkerboard.
        public static readonly StyledProperty<bool> ClipsContentProperty =
            AvaloniaProperty.Register<BorderPositioned, bool>(nameof(ClipsContent));

        // Start keeps only the left corners of the place, End only the right ones and Top only the top ones.
        public static readonly StyledProperty<CornerSide> CornersProperty =
            AvaloniaProperty.Register<BorderPositioned, CornerSide>(nameof(Corners));

        private static readonly StyledProperty<CornerRadius> RadiusTokenProperty =
            AvaloniaProperty.Register<BorderPositioned, CornerRadius>("RadiusToken");

        private static readonly StyledProperty<CornerRadius> PlaceCornersProperty =
            AvaloniaProperty.Register<BorderPositioned, CornerRadius>("PlaceCorners");

        private IDisposable[] bindings = [];

        public bool ClipsContent
        {
            get => GetValue(ClipsContentProperty);
            set => SetValue(ClipsContentProperty, value);
        }

        public CornerSide Corners
        {
            get => GetValue(CornersProperty);
            set => SetValue(CornersProperty, value);
        }

        // The shape is bound at style priority, so a value that the template or a local setter gives wins.
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            bindings =
            [
                this.Bind(RadiusTokenProperty, this.GetResourceObservable("CornerRadiusAll")),
                this.Bind(CornerRadiusProperty, this.GetObservable(PlaceCornersProperty), BindingPriority.Style),
                this.Bind(BorderThicknessProperty, this.GetResourceObservable("OutlineThickness"), BindingPriority.Style),
                this.Bind(ClipToBoundsProperty, this.GetObservable(ClipsContentProperty), BindingPriority.Style),
            ];
            UpdateShape();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            foreach (var binding in bindings)
                binding.Dispose();
            bindings = [];
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (IsPlaceOrToken(change.Property))
                UpdateShape();
        }

        private static bool IsPlaceOrToken(AvaloniaProperty property) =>
            property == PositionedControl.PositionProperty
            || property == PositionedControl.StitchedProperty
            || property == PositionedControl.ColumnPositionProperty
            || property == CornersProperty
            || property == RadiusTokenProperty;

        private void UpdateShape()
        {
            var position = PositionedControl.GetPosition(this);
            var stitched = PositionedControl.GetStitched(this);
            var column = PositionedControl.GetColumnPosition(this);
            var radius = GetValue(RadiusTokenProperty).TopLeft;
            SetValue(PlaceCornersProperty, ControlPositionRules.CornersOf(position, stitched, column, radius, Corners));
        }
    }
}
