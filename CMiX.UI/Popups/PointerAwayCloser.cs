// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.Interaction;

namespace CMiX.UI.Popups
{
    // Closes a popup, a flyout or a menu when the pointer goes away from it.
    // The owner calls Start when the content opens and Stop when it closes.
    // Start does nothing while isEnabled gives false, so the closer is the one place that decides whether the pointer is watched.
    // The pointer is away when it is farther than the distance from the content, from the control that opened it, and from the companion.
    // The companion is a second control that belongs to the content, such as a panel that opens beside a menu.
    // It is not away after the user typed in a text box of the content, or while a value of the content is
    // in edit mode, because a close would lose the text.
    // It does not close while a control of the content holds the pointer, for example a slider that is dragged,
    // because the drag goes on far from the content. It does nothing on the release itself: the control that held
    // the pointer ends its drag first, for example a slider that puts the cursor back on its thumb. The next move
    // of the pointer decides.
    internal sealed class PointerAwayCloser
    {
        public const double DefaultDistance = 64;

        private readonly Func<double> distance;
        private readonly Func<bool> isEnabled;
        private readonly Func<Control?> content;
        private readonly Func<Control?> target;
        private readonly Func<IEnumerable<Control?>> companions;
        private readonly Action close;
        private TopLevel? topLevel;
        private Control? watchedContent;
        private bool keyPressed;

        public PointerAwayCloser(Func<double> distance, Func<bool> isEnabled, Func<Control?> content, Func<Control?> target, Action close,
                                 Func<Control?>? companion = null)
            : this(distance, isEnabled, content, target, close, () => new[] { companion?.Invoke() })
        {
        }

        // The companions are the controls that count as a part of the content, such as the open child popups of a popup.
        public PointerAwayCloser(Func<double> distance, Func<bool> isEnabled, Func<Control?> content, Func<Control?> target, Action close,
                                 Func<IEnumerable<Control?>> companions)
        {
            this.distance = distance;
            this.isEnabled = isEnabled;
            this.content = content;
            this.target = target;
            this.close = close;
            this.companions = companions;
        }

        public void Start(TopLevel? pointerSource)
        {
            Stop();
            if (!isEnabled())
                return;

            topLevel = pointerSource;
            topLevel?.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);

            watchedContent = content();
            keyPressed = false;
            watchedContent?.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        public void Stop()
        {
            topLevel?.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            topLevel = null;
            watchedContent?.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            watchedContent = null;
        }

        private void OnKeyDown(object? sender, KeyEventArgs e) => keyPressed = true;

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            var popupContent = content();
            if (popupContent == null)
                return;

            if (IsHeldByContent(e, popupContent))
                return;

            if (IsNear(popupContent, e) || IsNear(target(), e) || companions().Any(companion => IsNear(companion, e)) || IsTyping(popupContent) || IsEditing(popupContent))
                return;

            close();
        }

        private static bool IsHeldByContent(PointerEventArgs e, Control popupContent) =>
            e.Pointer.Captured is Visual held && (held == popupContent || held.GetVisualAncestors().Contains(popupContent));

        private bool IsNear(Control? control, PointerEventArgs e)
        {
            if (control == null)
                return false;

            var size = control.Bounds.Size;
            var pos = e.GetPosition(control);
            var far = distance();

            return pos.X >= -far && pos.Y >= -far && pos.X <= size.Width + far && pos.Y <= size.Height + far;
        }

        public static bool IsEditing(Control? content) => ModesOf(content).Count > 0;

        // Commits every mode of the content and says whether there was one. The controls of a popup cannot do it
        // themselves: a popup is a window of its own, and a press in the main window does not reach it.
        public static bool CommitModes(Control? content)
        {
            var modes = ModesOf(content);
            modes.ForEach(mode => mode.CommitMode());
            return modes.Count > 0;
        }

        // Cancels every mode of the content and says whether there was one.
        public static bool CancelModes(Control? content)
        {
            var modes = ModesOf(content);
            modes.ForEach(mode => mode.CancelMode());
            return modes.Count > 0;
        }

        // The controls in a mode and the edits of the TextEdit boxes in the content.
        private static List<IModeTemporary> ModesOf(Control? content)
        {
            if (content == null)
                return new List<IModeTemporary>();

            var descendants = content.GetVisualDescendants().ToList();
            var edits = descendants.OfType<TextBox>().Where(TextEdit.IsSetOn).Select(TextEdit.Of);
            return descendants.OfType<IModeTemporary>().Concat(edits).Where(mode => mode.IsInMode).ToList();
        }

        // Some popups focus a text box when they open, so the focus alone does not mean typing.
        private bool IsTyping(Control popupContent) =>
            keyPressed && popupContent.GetVisualDescendants().OfType<TextBox>().Any(box => box.IsFocused);
    }
}
