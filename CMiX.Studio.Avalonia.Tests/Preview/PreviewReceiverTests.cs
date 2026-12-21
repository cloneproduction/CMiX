// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewReceiverTests
{
    private readonly FakeTimeProvider time = new();
    private readonly string senderName = Guid.NewGuid().ToString();

    private static MemoryMappedFile CreateMap(string name, uint format)
    {
        var map = MemoryMappedFile.CreateNew(name, 280);
        using var view = map.CreateViewAccessor(0, 280);
        view.Write(0, 0x1234u);
        view.Write(4, 1920u);
        view.Write(8, 1080u);
        view.Write(12, format);
        return map;
    }

    private void AdvanceTwoSeconds()
    {
        time.Now += time.TimestampFrequency * 2;
    }

    [AvaloniaFact]
    public void Services_Main_GivesTheSingletonReceiver()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<PreviewReceiver>(), provider.GetRequiredService<Main>().Preview);
    }

    [AvaloniaFact]
    public async Task Tick_NoSender_GivesNoSenderAndOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, senderName);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_ASenderWithFormat10_GivesWrongFormat()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, senderName);
        using var map = CreateMap(senderName, 10);

        await receiver.Tick();

        Assert.Equal(PreviewProblem.WrongFormat, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_TwiceInTheSameState_WritesOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, senderName);

        await receiver.Tick();
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_TheSenderAppearsWithAWrongFormat_WritesASecondLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, time, senderName);

        await receiver.Tick();
        using var map = CreateMap(senderName, 10);
        AdvanceTwoSeconds();
        await receiver.Tick();

        Assert.Equal(PreviewProblem.WrongFormat, receiver.Problem);
        Assert.Equal(2, log.All.Count);
    }

    [AvaloniaFact]
    public async Task Tick_FailsTwice_WritesOneLogLine()
    {
        var log = new Log(time);
        using var receiver = new PreviewReceiver(log, new TimeFailing { Fails = true }, senderName);

        await receiver.Tick();
        await receiver.Tick();

        Assert.Single(log.All);
    }

    [AvaloniaFact]
    public async Task Tick_FailsAgainAfterAGoodTick_WritesASecondLine()
    {
        var log = new Log(time);
        var failingTime = new TimeFailing { Fails = true };
        using var receiver = new PreviewReceiver(log, failingTime, senderName);

        await receiver.Tick();
        failingTime.Fails = false;
        await receiver.Tick();
        failingTime.Fails = true;
        await receiver.Tick();

        Assert.Equal(2, log.All.Count(entry => entry.Text.Contains("the copy fails")));
    }

    private sealed class TimeFailing : TimeProvider
    {
        public bool Fails { get; set; }

        public override long GetTimestamp()
        {
            if (Fails)
                throw new InvalidOperationException("test");
            return 0;
        }
    }
}
