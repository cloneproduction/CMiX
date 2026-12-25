// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class FrameModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_AContent_PutsTheAssignButtonAtItsRightWithTheSameHeight()
    {
        var player = (VideoPlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));
        var content = new Border();
        var frame = new FrameModulatable { Content = content, DataContext = player.Playing };
        UserControlModulatable.SetModulatorManager(frame, player.ModulatorManager);
        var window = windows.Add(new Window { Content = new StackPanel { Children = { frame } }, Width = 400, Height = 100 });
        window.Show();
        window.Settle();

        var assign = frame.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();
        var rightOfContent = content.TranslatePoint(new Point(content.Bounds.Width, 0), frame)!.Value;

        Assert.Equal(rightOfContent, assign.TranslatePoint(new Point(0, 0), frame)!.Value);
        Assert.Equal(frame.Bounds.Width, rightOfContent.X + assign.Bounds.Width);
        Assert.Equal(frame.Bounds.Height, content.Bounds.Height);
        Assert.Equal(frame.Bounds.Height, assign.Bounds.Height);
    }
}
