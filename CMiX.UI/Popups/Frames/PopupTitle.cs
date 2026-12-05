// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Frames
{
    // The title row of a popup: a quiet name and a line above the content. No text, no title row.
    // Set it on PopupFrame, DropdownFrame or PopupCard. A host whose template holds a frame gives its own Text to the frame,
    // as the context menu does (see ContextMenu.axaml). PopupAnchoring gives the Text of a flyout to its presenter.
    public static class PopupTitle
    {
        public static readonly AttachedProperty<string?> TextProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, string?>("Text", typeof(PopupTitle));

        public static void SetText(AvaloniaObject element, string? value) => element.SetValue(TextProperty, value);
        public static string? GetText(AvaloniaObject element) => element.GetValue(TextProperty);

        // The height of the title row, its line and the gap to the content, from the tokens that PopupSurface.axaml uses.
        public static double HeightOf(Control scope)
        {
            var rule = ThemeResource.Get<Thickness>(scope, "PaddingRule", default);
            var gap = ThemeResource.Get(scope, "SpacingItem", 0d);
            return ThemeResource.Get(scope, "ControlHeightMD", 0d) + gap + rule.Top + ThemeResource.Get(scope, "SeparatorSize", 0d) + rule.Bottom + gap;
        }
    }
}
