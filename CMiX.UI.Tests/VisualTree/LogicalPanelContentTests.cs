// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using CMiX.UI.Tests.Support;
using CMiX.UI.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.VisualTree;

public class LogicalPanelContentTests
{
    private sealed class PanelHost : Control
    {
        public static readonly StyledProperty<Control?> PanelProperty =
            LogicalPanelContent.Register<PanelHost>(nameof(Panel), owner => owner.LogicalChildren);
        public Control? Panel
        {
            get => GetValue(PanelProperty);
            set => SetValue(PanelProperty, value);
        }
    }

    [AvaloniaFact]
    public void Register_PanelAssigned_BecomesALogicalChild()
    {
        var host = new PanelHost();
        var first = new Border();
        var second = new Border();

        host.Panel = first;
        var parentOfFirst = first.Parent;
        host.Panel = second;

        Assert.Same(host, parentOfFirst);
        Assert.Null(first.Parent);
        Assert.Same(host, second.Parent);
    }

    [AvaloniaFact]
    public void Register_OwnerLeavesTheWindow_ThePanelLeavesTheLogicalTree()
    {
        var panel = new Border();
        var window = TestWindow.Show(new PanelHost { Panel = panel });
        var wasAttached = ((ILogical)panel).IsAttachedToLogicalTree;

        window.Content = null;

        Assert.True(wasAttached);
        Assert.False(((ILogical)panel).IsAttachedToLogicalTree);
    }
}
