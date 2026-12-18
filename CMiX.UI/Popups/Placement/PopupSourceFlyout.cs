// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Diagnostics;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;

namespace CMiX.UI.Popups.Placement
{
    // The host of a popup that is a flyout.
    internal sealed class PopupSourceFlyout : PopupSource
    {
        private readonly PopupFlyoutBase flyout;

        public PopupSourceFlyout(PopupFlyoutBase flyout)
        {
            this.flyout = flyout;
        }

        public override AvaloniaObject Options => flyout;

        public override Popup? Popup => Content?.Parent as Popup;

        // The presenter that holds the content of an open flyout.
        public override Control? Content => (flyout as IPopupHostProvider)?.PopupHost?.Presenter?.Child;

        public override Control? Opener => flyout.Target;

        public override bool IsOpen => flyout.IsOpen;

        public override bool IsMenu => flyout is MenuFlyout;

        public override event EventHandler? Opened
        {
            add => flyout.Opened += value;
            remove => flyout.Opened -= value;
        }

        public override event EventHandler? Closed
        {
            add => flyout.Closed += value;
            remove => flyout.Closed -= value;
        }

        public override void Close() => flyout.Hide();

        public override void UseCustomPlacement(CustomPopupPlacementCallback callback)
        {
            flyout.Placement = PlacementMode.Custom;
            flyout.CustomPopupPlacementCallback = callback;
        }

        public override void ClearCustomPlacement()
        {
            flyout.ClearValue(PopupFlyoutBase.PlacementProperty);
            flyout.ClearValue(PopupFlyoutBase.CustomPopupPlacementCallbackProperty);
        }
    }
}
