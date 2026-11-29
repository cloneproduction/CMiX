// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups;

namespace CMiX.UI.Interaction
{
    // A right press anywhere cancels the mode and is taken. A left press outside the owner and its SearchScope commits the mode and goes on.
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

        private PressEndsMode(Control owner, IModeTemporary mode, LeftPress leftPress)
        {
            _owner = owner;
            _mode = mode;
            _leftPress = leftPress;
        }

        // Gives null when the owner is not in a window.
        public static PressEndsMode? Start(Control owner, IModeTemporary mode) => Hook(owner, mode, LeftPress.CommitsOutside);

        // A left press anywhere commits the mode and is taken, so the drop click of a grab selects nothing. Gives null when the owner is not in a window.
        public static PressEndsMode? StartTakingClick(Control owner, IModeTemporary mode) => Hook(owner, mode, LeftPress.CommitsAndIsTaken);

        private static PressEndsMode? Hook(Control owner, IModeTemporary mode, LeftPress leftPress)
        {
            var ends = new PressEndsMode(owner, mode, leftPress);
            var press = WindowPress.HookHandledToo(owner, RoutingStrategies.Tunnel, ends.OnPressed);
            if (press == null)
                return null;

            ends._press = press;
            return ends;
        }

        public void Dispose()
        {
            _press?.Dispose();
            _press = null;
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

            if (!IsInOwner(e.Source))
                _mode.CommitMode();
        }

        private bool IsInOwner(object? source)
        {
            if (source is not Visual visual)
                return false;

            return visual == _owner || _owner.IsVisualAncestorOf(visual) || SearchScope.Holds(_owner, visual);
        }
    }
}
