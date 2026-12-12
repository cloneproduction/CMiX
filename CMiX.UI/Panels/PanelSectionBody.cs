// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Styling;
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

        // The left and the right of the padding of the nearest body above. It is 0 when no body is above.
        public static readonly AttachedProperty<Thickness> InsetProperty =
            AvaloniaProperty.RegisterAttached<PanelSectionBody, Control, Thickness>("Inset", inherits: true);

        public static Thickness GetInset(Control control) => control.GetValue(InsetProperty);
        public static void SetInset(Control control, Thickness value) => control.SetValue(InsetProperty, value);

        public PanelSectionBody()
        {
            SetInset(this, default);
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
                SetInset(this, new Thickness(Padding.Left, 0, Padding.Right, 0));

            if (change.Property == ChildProperty)
            {
                Styles.Remove(_noClip);
                Styles.Add(_noClip);
            }
        }
    }
}
