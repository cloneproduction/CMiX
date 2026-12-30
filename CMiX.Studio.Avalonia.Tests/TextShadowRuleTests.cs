// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Every text and icon has one shadow: the effect, or the copy that the control draws.
public class TextShadowRuleTests
{
    [AvaloniaFact]
    public void Show_TheMainWindow_EveryTextAndIconHasOneShadow()
    {
        using var windows = new TestWindows();
        var shown = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();

        var parts = shown.Window.GetVisualDescendants().OfType<Control>()
            .Where(part => part is TextBlock or TextPresenter or TextOutlined or AppIcon && part.IsEffectivelyVisible)
            .ToList();
        var wrong = parts.Where(part => part.Effect is null == TextShadow.GetBrush(part) is null).Select(part => $"{part.GetType().Name} {part.Name}").ToList();

        Assert.True(parts.Count > 10, "The scan found almost no text. The scan is broken.");
        Assert.True(wrong.Count == 0, "These have no shadow or two:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }
}
