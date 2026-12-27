// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Language;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Language;

public class TextExtensionTests
{
    private static readonly TextTable Chinese = new(
    [
        KeyValuePair.Create("Play", "播放"),
        KeyValuePair.Create("Pin", "固定"),
        KeyValuePair.Create("No match", "无匹配"),
        KeyValuePair.Create("Blur Radius", "模糊半径"),
        KeyValuePair.Create("Clock source: {0}", "时钟源：{0}"),
        KeyValuePair.Create("Select a point that is not an end.", "选择一个非端点。"),
    ]);

    private static void SetTable(TextTable table) => UiText.SetTable(Application.Current!, table);

    private static string? TextOf(Control root, string name) =>
        root.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == name).Text;

    private static void InChinese(Action test)
    {
        SetTable(Chinese);
        try
        {
            test();
        }
        finally
        {
            SetTable(TextTable.English);
        }
    }

    private static void AssertFollowsTheLanguage(string english, string chinese, Func<object?> shown)
    {
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(english, shown());
            InChinese(() => Assert.Equal(chinese, shown()));
        }

        Assert.Equal(english, shown());
    }

    private static void WithView(Action<TextExtensionView> test)
    {
        var view = new TextExtensionView();
        var window = TestWindow.Show(view);
        test(view);
        window.Close();
    }

    private static void WithCompiledView(TextExtensionModel? model, Action<TextExtensionCompiledView> test)
    {
        var view = new TextExtensionCompiledView { DataContext = model };
        if (model is not null)
            view.FindControl<ItemsControl>("items")!.ItemsSource = new[] { model };

        var window = TestWindow.Show(view);
        test(view);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("written", "Select a point that is not an end.", "选择一个非端点。")]
    [InlineData("styled", "No match", "无匹配")]
    [InlineData("captionText", "Blur Radius", "模糊半径")]
    [InlineData("missing", "Nowhere", "Nowhere")]
    public void Text_WrittenInAView_FollowsTheLanguage(string name, string english, string chinese)
    {
        WithView(view => AssertFollowsTheLanguage(english, chinese, () => TextOf(view, name)));
    }

    [AvaloniaFact]
    public void Text_HeaderOfAnExpander_FollowsTheLanguage()
    {
        WithView(view => AssertFollowsTheLanguage("Play", "播放", () => view.FindControl<Expander>("expander")!.Header));
    }

    [AvaloniaFact]
    public void Text_ToolTipOfATheme_FollowsTheLanguage()
    {
        WithView(view => AssertFollowsTheLanguage("Pin", "固定",
            () => ToolTip.GetTip(view.FindControl<ContentCaptioned>("captioned")!)));
    }

    [AvaloniaFact]
    public void Text_CaptionChangedInChinese_ShowsTheNewCaption()
    {
        WithView(view => InChinese(() =>
        {
            view.FindControl<ContentCaptioned>("captioned")!.Caption = "Play";

            Assert.Equal("播放", TextOf(view, "captionText"));
        }));
    }

    [AvaloniaTheory]
    [InlineData("bound", "Play", "播放")]
    [InlineData("inTemplate", "Play", "播放")]
    [InlineData("sentence", "Clock source: Studio 2", "时钟源：Studio 2")]
    public void Text_CompiledBinding_FollowsTheLanguage(string name, string english, string chinese)
    {
        WithCompiledView(new TextExtensionModel(),
            view => AssertFollowsTheLanguage(english, chinese, () => TextOf(view, name)));
    }

    [AvaloniaFact]
    public void Text_ModelChangedInChinese_ShowsTheNewValues()
    {
        var model = new TextExtensionModel();
        WithCompiledView(model, view => InChinese(() =>
        {
            model.Name = "Pin";
            model.Peer = "Studio 3";

            Assert.Equal("固定", TextOf(view, "bound"));
            Assert.Equal("时钟源：Studio 3", TextOf(view, "sentence"));
        }));
    }

    [AvaloniaFact]
    public void Text_InATextBox_WritesNothingBack()
    {
        var model = new TextExtensionModel();
        WithCompiledView(model, view =>
        {
            var box = view.FindControl<TextBox>("box")!;
            AssertFollowsTheLanguage("Play", "播放", () => box.Text);
            Assert.Equal("Play", model.Name);

            box.Text = "typed";

            Assert.Equal("Play", model.Name);
        });
    }

    [AvaloniaFact]
    public void Text_NoModel_GivesNoText()
    {
        WithCompiledView(null, view => InChinese(() =>
        {
            Assert.Null(TextOf(view, "bound"));
            Assert.Null(TextOf(view, "sentence"));
        }));
    }

    [AvaloniaFact]
    public void Text_NullValue_GivesNoTextUntilAValueComes()
    {
        var model = new TextExtensionModel { Name = null, Peer = null };
        WithCompiledView(model, view =>
        {
            Assert.Null(TextOf(view, "bound"));
            Assert.Null(TextOf(view, "sentence"));

            model.Name = "Play";
            model.Peer = "Studio 2";

            Assert.Equal("Play", TextOf(view, "bound"));
            Assert.Equal("Clock source: Studio 2", TextOf(view, "sentence"));
        });
    }

    [AvaloniaFact]
    public void Value_OtherCultureInTheBinding_UsesTheCurrentCulture()
    {
        CultureScope.Run("fr-FR", () =>
        {
            var shown = ValueAndTextTableToTextConverter.Instance.Convert(
                [0.5, TextTable.English], typeof(string), "Offset {0}", CultureInfo.InvariantCulture);

            Assert.Equal("Offset 0,5", shown);
            Assert.Equal(UiText.Format("Offset {0}", 0.5), shown);
        });
    }

    [AvaloniaFact]
    public void Binding_ControlMadeInCode_FollowsTheLanguage()
    {
        var text = new TextBlock();
        text.Bind(TextBlock.TextProperty, UiText.Binding("Play"));

        AssertFollowsTheLanguage("Play", "播放", () => text.Text);
    }

    [AvaloniaFact]
    public void Text_TwoWindowsAndAnOpenPopup_ChangeAtOnce()
    {
        var first = new TextExtensionView();
        var second = new TextExtensionView();
        var inPopup = new TextExtensionView();
        var popup = new Popup { Child = inPopup };
        var firstWindow = TestWindow.Show(new StackPanel { Children = { first, popup } });
        var secondWindow = TestWindow.Show(second);
        popup.IsOpen = true;
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(inPopup.GetVisualRoot());
        AssertFollowsTheLanguage("No match|No match|No match", "无匹配|无匹配|无匹配",
            () => string.Join("|", TextOf(first, "styled"), TextOf(second, "styled"), TextOf(inPopup, "styled")));

        popup.IsOpen = false;
        firstWindow.Close();
        secondWindow.Close();
    }

    [AvaloniaFact]
    public void Text_ClosedView_IsCollected()
    {
        AssertCollected(ShowAndClose());
    }

    [AvaloniaFact]
    public void Text_ViewThatWasNeverShown_IsCollected()
    {
        AssertCollected(MakeView());
    }

    // The last frame can hold a closed view, so each try draws a new frame.
    private static void AssertCollected(WeakReference view)
    {
        for (var i = 0; i < 5; i++)
        {
            TestWindow.Render();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(view.IsAlive, "The table of the application still holds the view.");
    }

    // The view lives only in this frame, so nothing on the stack of the test keeps it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndClose()
    {
        var view = new TextExtensionView();
        var window = TestWindow.Show(view);
        InChinese(() => Assert.Equal("无匹配", TextOf(view, "styled")));
        window.Content = null;
        window.Close();
        Dispatcher.UIThread.RunJobs();
        return new WeakReference(view);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MakeView() => new(new TextExtensionView());
}
