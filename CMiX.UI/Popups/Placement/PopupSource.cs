// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;

namespace CMiX.UI.Popups.Placement
{
    // One host of a popup at a place: a Popup, a flyout or a context menu. Each kind gives its parts the same way.
    internal abstract class PopupSource
    {
        // The object that holds the options of the place, the width, the title and the tip.
        public abstract AvaloniaObject Options { get; }

        // The popup that shows the content. A flyout and a context menu have one only while they are open.
        public abstract Popup? Popup { get; }

        public abstract Control? Content { get; }

        // The control that opened the popup.
        public abstract Control? Opener { get; }

        public abstract bool IsOpen { get; }

        // True for a context menu and a menu flyout. The entries of a menu pick.
        public virtual bool IsMenu => false;

        // The menu bar near the popup. The pointer near the bar is near the popup.
        public virtual Menu? Bar => null;

        public abstract event EventHandler? Opened;

        public abstract event EventHandler? Closed;

        public abstract void Close();

        public abstract void UseCustomPlacement(CustomPopupPlacementCallback callback);

        public abstract void ClearCustomPlacement();
    }
}
