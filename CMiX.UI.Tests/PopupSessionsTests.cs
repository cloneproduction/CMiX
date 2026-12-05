// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using CMiX.UI.Popups.Input;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // PopupSessions lists every popup that opens in a window.
    public class PopupSessionsTests
    {
        // A popup with no target and no content is not in the tree of a window. Avalonia opens it at its logical parent.
        [AvaloniaFact]
        public void Open_APopupWithOnlyALogicalParent_ListsItAndMarksItsOwner()
        {
            var owner = new Border { Width = 100, Height = 100 };
            PopupOwner.SetIsEnabled(owner, true);
            var window = TestWindow.Show(new StackPanel { Children = { owner } });
            var popup = new Popup();
            ((ISetLogicalParent)popup).SetParent(owner);

            popup.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(popup, PopupSessions.In(window)!.Open);
            Assert.True(owner.Classes.Contains(PopupOwner.PopupOpenPseudoClass));

            popup.IsOpen = false;
        }
    }
}
