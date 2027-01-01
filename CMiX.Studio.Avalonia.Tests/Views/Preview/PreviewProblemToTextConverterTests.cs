// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

public class PreviewProblemToTextConverterTests
{
    private static object? Convert(object? problem) =>
        new PreviewProblemToTextConverter().Convert([problem, "CMiX Preview"], typeof(string), null, CultureInfo.InvariantCulture);

    [AvaloniaTheory]
    [InlineData(PreviewProblem.NoSender, "No image from the engine (sender CMiX Preview)")]
    [InlineData(PreviewProblem.WrongFormat, "The engine sends a format that the preview cannot show. Send R8G8B8A8.")]
    [InlineData(PreviewProblem.OtherGpu, "Cannot open the engine image. Run the engine and the Studio on the same GPU.")]
    [InlineData(PreviewProblem.NoGpuPreview, "No GPU preview in this rendering mode.")]
    [InlineData(PreviewProblem.Failed, "The preview stopped on an error. See the Log.")]
    [InlineData(PreviewProblem.DeviceLost, "GPU device reset. The preview restarts automatically.")]
    public void Convert_AProblem_GivesItsMessage(PreviewProblem problem, string message)
    {
        var text = Convert(problem);

        Assert.Equal(message, text);
    }

    [AvaloniaFact]
    public void Convert_NoSenderInChinese_KeepsTheNameOfTheSender()
    {
        LanguageScope.RunInChinese(() => Assert.Equal("没有来自渲染引擎的图像（发送端 CMiX Preview）", Convert(PreviewProblem.NoSender)));
    }

    [AvaloniaFact]
    public void Convert_NoSenderOfAnOutput_NamesThatSender()
    {
        var text = new PreviewProblemToTextConverter().Convert([PreviewProblem.NoSender, "CMiX Output 2"], typeof(string), null,
                                                               CultureInfo.InvariantCulture);

        Assert.Equal("No image from the engine (sender CMiX Output 2)", text);
    }

    [Theory]
    [InlineData(PreviewProblem.None)]
    [InlineData(null)]
    public void Convert_NoProblem_GivesNoText(PreviewProblem? problem)
    {
        var text = Convert(problem);

        Assert.Null(text);
    }
}
