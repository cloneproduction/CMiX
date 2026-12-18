// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.UI.Values;

namespace CMiX.UI.Panels
{
    // The body of a card and of a section: it holds the content with its padding.
    // Tab and Shift+Tab in an edit box go from value to value inside the body. The parts inside the body do not clip.
    // The body gives its side inset to the sections inside it, so a section can reach the edges of the body.
    public class PanelSectionBody : ContentPresenter
    {
        static PanelSectionBody()
        {
            EditCycle.IsLoopProperty.OverrideDefaultValue<PanelSectionBody>(true);
        }

        // The left and the right of the padding of the nearest body above that has a side padding. It is 0 when no such body is above.
        public static readonly AttachedProperty<Thickness> InsetProperty =
            AvaloniaProperty.RegisterAttached<PanelSectionBody, Control, Thickness>("Inset", inherits: true);

        public static Thickness GetInset(Control control) => control.GetValue(InsetProperty);
        public static void SetInset(Control control, Thickness value) => control.SetValue(InsetProperty, value);

        // The number of bodies above. A section takes its background from it. It is 0 when no body is above.
        public static readonly AttachedProperty<int> DepthProperty =
            AvaloniaProperty.RegisterAttached<PanelSectionBody, Control, int>("Depth", inherits: true);

        public static int GetDepth(Control control) => control.GetValue(DepthProperty);
        public static void SetDepth(Control control, int value) => control.SetValue(DepthProperty, value);

        // True when the body is a surface of its own, as the body of a card: the depth starts again at 1.
        public static readonly StyledProperty<bool> StartsSurfaceProperty =
            AvaloniaProperty.Register<PanelSectionBody, bool>(nameof(StartsSurface));

        public bool StartsSurface
        {
            get => GetValue(StartsSurfaceProperty);
            set => SetValue(StartsSurfaceProperty, value);
        }

        private Visual? _parent;

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _parent = this.GetVisualParent();
            if (_parent is not null)
                _parent.PropertyChanged += OnParentPropertyChanged;
            UpdateDepth();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (_parent is not null)
                _parent.PropertyChanged -= OnParentPropertyChanged;
            _parent = null;
        }

        private void OnParentPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == DepthProperty)
                UpdateDepth();
        }

        private void UpdateDepth()
        {
            if (StartsSurface)
            {
                SetDepth(this, 1);
                return;
            }

            var above = 0;
            if (_parent is not null)
                above = _parent.GetValue(DepthProperty);
            SetDepth(this, above + 1);
        }

        // A body with no side padding gives no inset: the sections inside it take the inset of the body above.
        private void UpdateInset()
        {
            if (Padding.Left == 0 && Padding.Right == 0)
            {
                ClearValue(InsetProperty);
                return;
            }

            SetInset(this, new Thickness(Padding.Left, 0, Padding.Right, 0));
        }

        private readonly Style _noClip = new(selector => selector.Is<ContentControl>())
        {
            Setters = { new Setter(ClipToBoundsProperty, false) }
        };

        // The content has its style before the body exists, so the body adds its style again for each new child.
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == PaddingProperty)
                UpdateInset();

            if (change.Property == StartsSurfaceProperty)
                UpdateDepth();

            if (change.Property == ChildProperty)
            {
                Styles.Remove(_noClip);
                Styles.Add(_noClip);
            }
        }
    }
}
