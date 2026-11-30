// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.UI.Menus;

namespace CMiX.UI.Areas
{
    // A right click on the control opens the Area menu of the area that holds the control, as on the header of an area in Blender.
    public static class AreaOptionsOpener
    {
        public static readonly AttachedProperty<bool> OnContextRequestProperty =
            AvaloniaProperty.RegisterAttached<Control, Control, bool>("OnContextRequest");

        public static void SetOnContextRequest(Control control, bool value) => control.SetValue(OnContextRequestProperty, value);
        public static bool GetOnContextRequest(Control control) => control.GetValue(OnContextRequestProperty);

        static AreaOptionsOpener()
        {
            OnContextRequestProperty.Changed.AddClassHandler<Control>(OnOnContextRequestChanged);
        }

        private static void OnOnContextRequestChanged(Control control, AvaloniaPropertyChangedEventArgs e)
        {
            control.RemoveHandler(Control.ContextRequestedEvent, OnContextRequested);
            if (e.GetNewValue<bool>())
            {
                control.AddHandler(Control.ContextRequestedEvent, OnContextRequested);
            }
        }

        private static void OnContextRequested(object? sender, ContextRequestedEventArgs e)
        {
            if (sender is not Control control)
            {
                return;
            }

            if (ContextMenuGuard.FromPopup(control, e) || FromTextBox(control, e))
            {
                return;
            }

            var panel = control.FindAncestorOfType<PanelAreas>();
            if (panel == null || panel.Tree == null)
            {
                return;
            }

            var area = panel.LeafOf(control);
            if (area == null)
            {
                return;
            }

            control.ContextMenu?.Close();
            var menu = AreaOptionsMenu.BuildForArea(panel, area, control);
            control.ContextMenu = menu;
            menu.Open(control);
            e.Handled = true;
        }

        // A right click in a text box is the cancel of its edit, so the text box keeps it. The picker and the empty bar open the menu.
        private static bool FromTextBox(Control control, ContextRequestedEventArgs e)
        {
            var part = e.Source as Visual;
            while (part != null && part != control)
            {
                if (part is TextBox)
                {
                    return true;
                }

                part = part.GetVisualParent();
            }

            return false;
        }
    }
}
