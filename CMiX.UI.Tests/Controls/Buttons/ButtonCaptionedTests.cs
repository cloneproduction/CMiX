using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Buttons;

// ButtonCaptioned is a real Button. Its Caption is the label, unless a Content is set.
public class ButtonCaptionedTests
{
    [AvaloniaFact]
    public void Create_AButtonCaptioned_IsAButton()
    {
        Assert.IsAssignableFrom<Button>(new ButtonCaptioned());
    }

    [AvaloniaFact]
    public void Caption_ATextSet_IsTheLabel()
    {
        var button = new ButtonCaptioned { Caption = "Apply" };

        Assert.Equal("Apply", button.Content);
    }

    [AvaloniaFact]
    public void Caption_ANewText_ChangesTheLabel()
    {
        var button = new ButtonCaptioned { Caption = "Apply" };

        button.Caption = "Validate";

        Assert.Equal("Validate", button.Content);
    }

    [AvaloniaFact]
    public void Caption_AContentThatIsSet_IsNotReplaced()
    {
        var button = new ButtonCaptioned { Content = "Own label" };

        button.Caption = "Apply";

        Assert.Equal("Own label", button.Content);
    }

    [AvaloniaFact]
    public void Click_TheButton_RunsTheCommand()
    {
        var ran = 0;
        var button = new ButtonCaptioned { Caption = "Apply", Command = new RelayCommand(() => ran++) };
        var window = TestWindow.Show(button, 300, 100);

        PointerInput.Click(window, button, MouseButton.Left);

        Assert.Equal(1, ran);
    }

    [AvaloniaFact]
    public void Show_ACaption_ShowsItOnScreen()
    {
        var button = new ButtonCaptioned { Caption = "Apply" };
        TestWindow.Show(button, 300, 100);

        var text = button.GetVisualDescendants().OfType<TextBlock>().Single();

        Assert.Equal("Apply", text.Text);
    }

    private static readonly Dictionary<string, string> Chinese = new() { ["Apply"] = "应用", ["Reset"] = "重置" };

    [AvaloniaFact]
    public void Caption_LanguageChangedTwoTimes_FollowsTheLanguage()
    {
        var button = new ButtonCaptioned { Caption = "Apply" };

        for (var i = 0; i < 2; i++)
        {
            LanguageScope.Run(Chinese, () =>
            {
                Assert.Equal("应用", button.Content);
                Assert.Equal("Apply", button.Caption);
            });
            Assert.Equal("Apply", button.Content);
        }
    }

    [AvaloniaFact]
    public void Caption_ChangedInChinese_ShowsOnlyTheNewCaption()
    {
        var button = new ButtonCaptioned { Caption = "Apply" };

        LanguageScope.Run(Chinese, () =>
        {
            button.Caption = "Reset";
            Assert.Equal("重置", button.Content);
        });

        Assert.Equal("Reset", button.Content);
    }

    [AvaloniaFact]
    public void Content_SetBeforeOrAfterTheCaption_StaysInEachLanguage()
    {
        var before = new ButtonCaptioned { Content = "Own label", Caption = "Apply" };
        var after = new ButtonCaptioned { Caption = "Apply", Content = "Own label" };

        LanguageScope.Run(Chinese, () =>
        {
            Assert.Equal("Own label", before.Content);
            Assert.Equal("Own label", after.Content);

            after.Caption = "Reset";
            Assert.Equal("Own label", after.Content);
        });

        Assert.Equal("Own label", before.Content);
        Assert.Equal("Own label", after.Content);
    }
}
