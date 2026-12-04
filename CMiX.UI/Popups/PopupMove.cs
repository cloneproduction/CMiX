// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.UI.Drag;
using CMiX.UI.Interaction;

namespace CMiX.UI.Popups
{
    // A drag of the title of a popup UnderCursor moves the popup, as a window moves by its title bar. A move of DragStartRules.Distance
    // starts the drag: the title shows the move cursor and holds the pointer, and the open submenus of the popup close. The release ends the drag. A click does nothing.
    // The handlers are on PopupSurface, the control that holds the title. Install it once for the application.
    public static class PopupMove
    {
        private const string TitlePart = "PART_Title";

        private static readonly Cursor moveCursor = DragCursorMoveWindow.Create();

        private static bool installed;
        private static IPointer? pointer;
        private static Control? title;
        private static PopupAnchoring? anchoring;
        private static PixelPoint pressedAt;
        private static PixelPoint lastAt;
        private static double scaling = 1;
        private static bool moving;

        public static void Install()
        {
            if (installed)
                return;

            installed = true;
            InputElement.PointerPressedEvent.AddClassHandler<PopupSurface>(OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerMovedEvent.AddClassHandler<PopupSurface>(OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<PopupSurface>(OnReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerCaptureLostEvent.AddClassHandler<PopupSurface>(OnCaptureLost, RoutingStrategies.Bubble);
        }

        private static void OnPressed(PopupSurface surface, PointerPressedEventArgs e)
        {
            End();
            if (!e.GetCurrentPoint(surface).Properties.IsLeftButtonPressed || TitleUnder(surface, e.Source) is not { } pressed)
                return;

            if (PopupOf(surface) is not { } popup || PopupAnchoring.Of(popup) is not { PlaceUsed: PopupPlace.UnderCursor } rule)
                return;

            pointer = e.Pointer;
            title = pressed;
            anchoring = rule;
            pressedAt = ScreenOf.Pointer(e, pressed);
            lastAt = pressedAt;
            scaling = TopLevel.GetTopLevel(pressed)?.RenderScaling ?? 1;
        }

        private static void OnMoved(PopupSurface surface, PointerEventArgs e)
        {
            if (title == null || anchoring == null || !ReferenceEquals(e.Pointer, pointer) || TitleUnder(surface, title) == null)
                return;

            var at = ScreenOf.Pointer(e, title);
            if (!moving)
            {
                if (!DragStartRules.IsDrag(Dip(pressedAt), Dip(at)))
                    return;

                moving = true;
                title.Cursor = moveCursor;
                e.Pointer.Capture(title);
                CloseSubmenus(surface);
            }

            e.Handled = true;
            anchoring.MoveBy(Dip(at) - Dip(lastAt));
            lastAt = at;
        }

        private static void OnReleased(PopupSurface surface, PointerReleasedEventArgs e)
        {
            if (!ReferenceEquals(e.Pointer, pointer))
                return;

            if (moving)
            {
                e.Handled = true;
                e.Pointer.Capture(null);
            }

            End();
        }

        private static void OnCaptureLost(PopupSurface surface, PointerCaptureLostEventArgs e)
        {
            if (moving && ReferenceEquals(e.Pointer, pointer))
                End();
        }

        private static void End()
        {
            pointer = null;
            title?.ClearValue(InputElement.CursorProperty);
            title = null;
            anchoring = null;
            moving = false;
        }

        private static Point Dip(PixelPoint point) => new(point.X / scaling, point.Y / scaling);

        // The title part of this surface that holds the source, or null.
        private static Control? TitleUnder(PopupSurface surface, object? source)
        {
            if (source is not Visual visual)
                return null;

            return visual.GetSelfAndVisualAncestors().OfType<Control>()
                .FirstOrDefault(part => part.Name == TitlePart && ReferenceEquals(part.TemplatedParent, surface));
        }

        // The popup that shows the surface: the parent of its popup root, or the first popup among its logical ancestors.
        private static Popup? PopupOf(PopupSurface surface)
        {
            if (TopLevel.GetTopLevel(surface) is PopupRoot { Parent: Popup popup })
                return popup;

            return surface.GetLogicalAncestors().OfType<Popup>().FirstOrDefault();
        }

        // The submenus of the rows of the popup close. A row with the pointer over it opens its submenu again.
        private static void CloseSubmenus(PopupSurface surface)
        {
            foreach (var row in surface.GetVisualDescendants().OfType<MenuItem>().Where(row => row.IsSubMenuOpen))
                row.Close();
        }
    }
}
