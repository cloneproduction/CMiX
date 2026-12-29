// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels;

// A block is a body with the class block: it has the surface, the corners and the padding of a card.
public class PanelSectionBodyBlockTests
{
    private static PanelSectionBody Block(Control content) =>
        new() { Classes = { "block" }, Content = content };

    [AvaloniaFact]
    public void Show_ABlock_HasTheColorOfACard()
    {
        var block = Block(new Border { Height = 20 });
        TestWindow.Show(new StackPanel { Children = { block } }, 200, 100);

        Assert.Equal(Tokens.Color("SurfaceCardBrush"), Assert.IsAssignableFrom<ISolidColorBrush>(block.Background).Color);
        Assert.Equal(1, PanelSectionBody.GetDepth(block));
    }

    [AvaloniaFact]
    public void Show_ABlock_HasRoundCornersAndNoOutline()
    {
        var block = Block(new Border { Height = 20 });
        TestWindow.Show(new StackPanel { Children = { block } }, 200, 100);

        Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), block.CornerRadius);
        Assert.Equal(default, block.BorderThickness);
    }

    [AvaloniaFact]
    public void Show_ABodyThatIsNoBlock_HasNoSurface()
    {
        var body = new PanelSectionBody { Content = new Border { Height = 20 } };
        TestWindow.Show(new StackPanel { Children = { body } }, 200, 100);

        Assert.Null(body.Background);
        Assert.Equal(default, body.CornerRadius);
        Assert.False(body.StartsSurface);
    }

    [AvaloniaFact]
    public void Show_ABlock_HasEightAroundItsContent()
    {
        var content = new Border { Height = 20 };
        var block = Block(content);
        TestWindow.Show(new StackPanel { Children = { block } }, 200, 100);

        var box = new Rect(content.Bounds.Size).TransformToAABB(content.TransformToVisual(block)!.Value);

        Assert.Equal(new Rect(block.Bounds.Size).Deflate(8), box);
    }

    [AvaloniaFact]
    public void Show_TwoBlocksMarkedAsGroups_AreEightApart()
    {
        var first = Block(new Border { Height = 20 });
        var second = Block(new Border { Height = 20 });
        StackPanelSections.SetIsGroup(first, true);
        StackPanelSections.SetIsGroup(second, true);
        TestWindow.Show(new StackPanelSections { Children = { first, second } }, 200, 200);

        Assert.Equal(8, second.Bounds.Y - first.Bounds.Bottom);
    }
}
