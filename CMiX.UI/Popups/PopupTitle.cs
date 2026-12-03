// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Popups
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
            var rule = Resource<Thickness>(scope, "PaddingRule");
            var gap = Resource<double>(scope, "SpacingItem");
            return Resource<double>(scope, "ControlHeightMD") + gap + rule.Top + Resource<double>(scope, "SeparatorSize") + rule.Bottom + gap;
        }

        private static T Resource<T>(Control scope, string key)
        {
            if (scope.TryFindResource(key, scope.ActualThemeVariant, out var value) && value is T typed)
                return typed;

            return default!;
        }
    }
}
