// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Themes;

// TestAppBuilder gives StudioFonts.Options to the application of the tests.
public class StudioFontsTests
{
    [AvaloniaTheory]
    [InlineData("模糊")]
    [InlineData("，。（）")]
    public void Options_ChineseLetter_UsesYaHei(string text)
    {
        Assert.Equal(["Microsoft YaHei UI"], ShownFonts(text));
    }

    [AvaloniaFact]
    public void Options_LatinLetter_KeepsTheFont()
    {
        Assert.Equal(["Segoe UI"], ShownFonts("Blur"));
        Assert.Equal(["Segoe UI", "Microsoft YaHei UI"], ShownFonts("Blur 模糊"));
    }

    private static string[] ShownFonts(string text)
    {
        var textBlock = new TextBlock { Text = text };
        var window = new Window { Content = textBlock };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            return textBlock.TextLayout.TextLines[0].TextRuns
                .OfType<ShapedTextRun>()
                .Select(run => run.GlyphRun.GlyphTypeface.FamilyName)
                .ToArray();
        }
        finally
        {
            window.Close();
        }
    }
}
