// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles;

// Every text of the UI has one shadow: the copy that it draws with TextShadowBrush, else EffectTextShadow. Without the token, the text has no shadow.
public class TextShadowTests
{
    private const string Key = "EffectTextShadow";
    private const string BrushKey = "TextShadowBrush";

    private static T Show<T>(T control) where T : Control
    {
        TestWindow.Show(new StackPanel { Children = { control } }, 300, 200);
        return control;
    }

    private static void AssertHasTheTokenShadow(Visual visual)
    {
        var shadow = Assert.IsAssignableFrom<IDropShadowEffect>(visual.Effect);

        Assert.Same(Tokens.Get<object>(Key), visual.Effect);
        Assert.Equal(0, shadow.OffsetX);
        Assert.Equal(1, shadow.OffsetY);
        Assert.Equal(0, shadow.BlurRadius);
        Assert.Equal(Tokens.Get<Color>("Shade"), shadow.Color);
        Assert.Equal(Tokens.Get<double>("OpacityTextShadow"), shadow.Opacity);
    }

    private static void AssertDrawsTheTokenShadow(Visual visual)
    {
        var shadow = TextShadow.GetBrush(visual);

        Assert.Null(visual.Effect);
        Assert.Same(Tokens.Get<object>(BrushKey), shadow);
        Assert.Equal(Tokens.Get<Color>("Shade"), shadow!.Color);
        Assert.Equal(Tokens.Get<double>("OpacityTextShadow"), shadow.Opacity);
    }

    [AvaloniaFact]
    public void Show_ATextBlockShadowed_DrawsTheTokenShadow()
    {
        AssertDrawsTheTokenShadow(Show(new TextBlockShadowed { Text = "Layer" }));
    }

    [AvaloniaFact]
    public void Show_ATextBlockHighlighted_DrawsTheTokenShadow()
    {
        AssertDrawsTheTokenShadow(Show(new TextBlockHighlighted { Text = "Layer", HighlightText = "ay" }));
    }

    [AvaloniaFact]
    public void Show_ATextBlockTrimmed_DrawsTheTokenShadow()
    {
        AssertDrawsTheTokenShadow(Show(new TextBlockTrimmed { Text = "Layer" }));
    }

    [AvaloniaFact]
    public void Show_ATextBlock_HasTheTokenShadow()
    {
        AssertHasTheTokenShadow(Show(new TextBlock { Text = "Layer" }));
    }

    [AvaloniaFact]
    public void Show_AnAccessText_HasTheTokenShadow()
    {
        AssertHasTheTokenShadow(Show(new AccessText { Text = "_File" }));
    }

    [AvaloniaFact]
    public void Show_ATextOutlined_DrawsTheTokenShadow()
    {
        AssertDrawsTheTokenShadow(Show(new TextOutlined { Text = "3" }));
    }

    [AvaloniaFact]
    public void Show_AnAppIcon_DrawsTheTokenShadow()
    {
        AssertDrawsTheTokenShadow(Show(new AppIcon()));
    }

    [AvaloniaFact]
    public void Show_ATextBox_GivesTheTokenShadowToItsPresenter()
    {
        var box = Show(new TextBox { Text = "Name", Width = 160 });

        AssertHasTheTokenShadow(Parts.Find<TextPresenter>(box, "PART_TextPresenter"));
        Assert.Null(box.Effect);
    }

    [AvaloniaFact]
    public void Show_TwoTextBlocks_ShareOneShadow()
    {
        var first = new TextBlock { Text = "A" };
        var second = new TextBlock { Text = "B" };
        TestWindow.Show(new StackPanel { Children = { first, second } }, 300, 200);
        TestWindow.Render();

        Assert.NotNull(first.Effect);
        Assert.Same(first.Effect, second.Effect);
    }

    [AvaloniaFact]
    public void Show_ATextBlockWithTheShadow_KeepsTheSizeOfTheText()
    {
        var shadowed = new TextBlock { Text = "Layer" };
        var plain = new TextBlock { Text = "Layer" };
        TestWindow.Show(new StackPanel { Children = { shadowed, plain } }, 300, 200);
        plain.Effect = null;
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(shadowed.Effect);
        Assert.Equal(plain.Bounds.Size, shadowed.Bounds.Size);
    }

    [AvaloniaFact]
    public void Show_ATextBlockShadowed_HasTheSizeOfATextBlock()
    {
        var shadowed = new TextBlockShadowed { Text = "Layer" };
        var plain = new TextBlock { Text = "Layer" };
        TestWindow.Show(new StackPanel { Children = { shadowed, plain } }, 300, 200);

        Assert.Equal(plain.Bounds.Size, shadowed.Bounds.Size);
    }

    [AvaloniaFact]
    public void Show_TheBrushIsNull_TheTextBlockShadowedHasNoShadow()
    {
        var resources = Application.Current!.Resources;
        resources[BrushKey] = null;
        try
        {
            var text = Show(new TextBlockShadowed { Text = "Layer" });

            Assert.Null(TextShadow.GetBrush(text));
            Assert.Null(text.Effect);
        }
        finally
        {
            resources.Remove(BrushKey);
        }
    }

    [AvaloniaFact]
    public void Show_TheTokenIsNull_TheTextHasNoShadow()
    {
        var resources = Application.Current!.Resources;
        resources[Key] = null;
        try
        {
            var text = Show(new TextBlock { Text = "Layer" });
            var box = Show(new TextBox { Text = "Name", Width = 160 });

            Assert.Null(text.Effect);
            Assert.Null(Parts.Find<TextPresenter>(box, "PART_TextPresenter").Effect);
        }
        finally
        {
            resources.Remove(Key);
        }
    }
}
