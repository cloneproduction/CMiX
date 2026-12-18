// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Input;
using CMiX.UI.Search;

namespace CMiX.UI.Modes
{
    // A right press anywhere cancels the mode and is taken, also while the left button is held. A left press outside the owner and its SearchScope commits the mode and goes on.
    // In a mode of StartTakingClick, Escape cancels the mode and is taken.
    public sealed class PressEndsMode : IDisposable
    {
        private enum LeftPress
        {
            CommitsOutside,
            CommitsAndIsTaken,
        }

        private readonly Control _owner;
        private readonly IModeTemporary _mode;
        private readonly LeftPress _leftPress;
        private WindowPress? _press;
        private TopLevel? _moves;
        private TopLevel? _escapeKeys;
        // The key hints of the window show the hints of the owner while the mode runs.
        private KeyHintPointer? _hints;

        private PressEndsMode(Control owner, IModeTemporary mode, LeftPress leftPress)
        {
            _owner = owner;
            _mode = mode;
            _leftPress = leftPress;
        }

        // Gives null when the owner is not in a window.
        public static PressEndsMode? Start(Control owner, IModeTemporary mode) => Hook(owner, mode, LeftPress.CommitsOutside);

        // A left press anywhere commits the mode and is taken, so the drop click of a grab selects nothing. Gives null when the owner is not in a window.
        public static PressEndsMode? StartTakingClick(Control owner, IModeTemporary mode)
        {
            var ends = Hook(owner, mode, LeftPress.CommitsAndIsTaken);
            ends?.HookEscape();
            return ends;
        }

        private static PressEndsMode? Hook(Control owner, IModeTemporary mode, LeftPress leftPress)
        {
            var ends = new PressEndsMode(owner, mode, leftPress);
            var press = WindowPress.HookHandledToo(owner, RoutingStrategies.Tunnel, ends.OnPressed);
            if (press == null)
                return null;

            ends._press = press;
            ends._moves = press.TopLevel;
            ends._moves.AddHandler(InputElement.PointerMovedEvent, ends.OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            ends._hints = KeyHintPointer.Of(press.TopLevel);
            ends.HoldHints();
            return ends;
        }

        // A mode that takes every left press holds the footer everywhere. Else a pointer inside the owner gives the hints under it.
        private void HoldHints()
        {
            if (_leftPress == LeftPress.CommitsAndIsTaken)
            {
                _hints?.HoldTakingClick(_owner);
                return;
            }

            _hints?.Hold(_owner);
        }

        private void HookEscape()
        {
            _escapeKeys = _press!.TopLevel;
            _escapeKeys.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        public void Dispose()
        {
            _hints?.Release(_owner);
            _hints = null;
            _press?.Dispose();
            _press = null;
            _moves?.RemoveHandler(InputElement.PointerMovedEvent, OnMoved);
            _moves = null;
            _escapeKeys?.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            _escapeKeys = null;
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || !_mode.IsInMode)
                return;

            _mode.CancelMode();
            e.Handled = true;
        }

        // Avalonia raises a right press while the left button is held as a move.
        private void OnMoved(object? sender, PointerEventArgs e)
        {
            if (!_mode.IsInMode || e.GetCurrentPoint(_owner).Properties.PointerUpdateKind != PointerUpdateKind.RightButtonPressed)
                return;

            _mode.CancelMode();
            e.Handled = true;
        }

        private void OnPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!_mode.IsInMode)
                return;

            var properties = e.GetCurrentPoint(_owner).Properties;
            if (properties.IsRightButtonPressed)
            {
                _mode.CancelMode();
                OutsideClick.Take(e);
                return;
            }

            if (!properties.IsLeftButtonPressed)
                return;

            if (_leftPress == LeftPress.CommitsAndIsTaken)
            {
                _mode.CommitMode();
                OutsideClick.Take(e);
                return;
            }

            if (!Holds(_owner, e.Source as Visual))
                _mode.CommitMode();
        }

        // True when the visual is the owner, a part of the owner, or a part of the SearchScope of the owner. A press there does not commit.
        internal static bool Holds(Control owner, Visual? visual)
        {
            if (visual == null)
                return false;

            return visual == owner || owner.IsVisualAncestorOf(visual) || SearchScope.Holds(owner, visual);
        }
    }
}
