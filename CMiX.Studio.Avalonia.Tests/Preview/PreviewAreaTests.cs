// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewAreaTests
{
    private readonly Project project;
    private readonly Main main;
    private readonly PreviewArea area;
    private readonly List<string?> changes = [];

    public PreviewAreaTests()
    {
        var provider = TestServiceProviderFactory.Create();
        project = provider.GetRequiredService<Project>();
        main = provider.GetRequiredService<Main>();
        area = main.CreatePreviewArea();
        area.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
    }

    private Composition AddRootGroup(int output)
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var group = (Composition)project.CompositionManager.SelectedItem;
        SetOutput(group, output);
        return group;
    }

    private static void SetOutput(Composition group, int output)
    {
        group.SelectedOutput.Value = output;
        TestServiceProviderFactory.Pump();
    }

    private void AssertShowsPreview()
    {
        Assert.True(area.ShowsPreview);
        Assert.Null(area.ShownOutput);
        Assert.Same(main.PreviewReceivers.ReceiverOf("CMiX Preview"), area.Receiver);
    }

    private void AssertShowsOutput(int output)
    {
        Assert.False(area.ShowsPreview);
        Assert.Same(main.PreviewSources.Outputs[output - 1], area.ShownOutput);
        Assert.Same(main.PreviewReceivers.ReceiverOf($"CMiX Output {output}"), area.Receiver);
    }

    [AvaloniaFact]
    public void Source_TheOutputGoesAndComesBackTwoTimes_ShowsPreviewThenTheOutput()
    {
        AssertShowsPreview();
        var group = AddRootGroup(1);
        area.Attach();
        area.ShowOutput(1);
        AssertShowsOutput(1);

        for (var round = 0; round < 2; round++)
        {
            changes.Clear();
            SetOutput(group, 0);
            AssertShowsPreview();
            Assert.Equal("Output 1", area.Source);
            Assert.Equal([nameof(area.ShowsPreview), nameof(area.ShownOutput), nameof(area.Receiver)], changes);

            changes.Clear();
            SetOutput(group, 1);
            AssertShowsOutput(1);
            Assert.Equal([nameof(area.ShowsPreview), nameof(area.ShownOutput), nameof(area.Receiver)], changes);
        }
    }

    [AvaloniaFact]
    public void ShowPreview_WhileAnUnusedOutputShowsPreview_RemovesTheKeptOutput()
    {
        var group = AddRootGroup(1);
        area.Attach();

        for (var round = 0; round < 2; round++)
        {
            area.ShowOutput(1);
            SetOutput(group, 0);
            Assert.Equal("Output 1", area.Source);
            changes.Clear();

            area.ShowPreviewCommand.Execute(null);

            Assert.Null(area.Source);
            Assert.Equal([nameof(area.Source)], changes);

            SetOutput(group, 1);
            AssertShowsPreview();
        }
    }

    [AvaloniaFact]
    public void ShownOutput_NullTwoTimes_ChangesNothing()
    {
        AddRootGroup(1);
        area.Attach();
        area.ShownOutput = main.PreviewSources.Outputs[0];
        changes.Clear();

        for (var round = 0; round < 2; round++)
        {
            area.ShownOutput = null;

            Assert.Equal("Output 1", area.Source);
            AssertShowsOutput(1);
            Assert.Empty(changes);
        }
    }

    [AvaloniaFact]
    public void ShowOutput_AnUnusedOutputTwoTimes_ChangesNothing()
    {
        AddRootGroup(1);
        area.Attach();
        area.ShowOutput(1);
        changes.Clear();

        for (var round = 0; round < 2; round++)
        {
            area.ShowOutput(2);

            Assert.Equal("Output 1", area.Source);
            AssertShowsOutput(1);
            Assert.Empty(changes);
        }
    }

    [AvaloniaFact]
    public void ShowOrHideChannel_TwoTimes_ShowsTheChannelThenAll()
    {
        foreach (var channel in new[] { PreviewChannel.Red, PreviewChannel.Alpha })
        {
            area.ShowOrHideChannel(channel);
            Assert.Equal(channel, area.Channel);

            area.ShowOrHideChannel(channel);
            Assert.Equal(PreviewChannel.All, area.Channel);
        }

        area.ShowOrHideChannel(PreviewChannel.Red);
        area.ShowOrHideChannel(PreviewChannel.Green);
        Assert.Equal(PreviewChannel.Green, area.Channel);
    }

    [AvaloniaFact]
    public void Channel_ChangedWhileDetached_ChangesTheReceiverAtOnce()
    {
        area.Attach();
        area.Detach();

        for (var round = 0; round < 2; round++)
        {
            changes.Clear();
            area.Channel = PreviewChannel.Red;
            Assert.Same(main.PreviewReceivers.ChannelReceiverOf("CMiX Preview", PreviewChannel.Red), area.Receiver);
            Assert.Single(changes, nameof(area.Receiver));

            area.Channel = PreviewChannel.All;
            AssertShowsPreview();
            Assert.DoesNotContain(nameof(area.ShowsPreview), changes);
            Assert.DoesNotContain(nameof(area.ShownOutput), changes);
        }
    }

    [AvaloniaFact]
    public void Receiver_TwoAreasOnOneSourceAndOneChannel_IsOneReceiver()
    {
        AddRootGroup(1);
        var other = main.CreatePreviewArea();
        Assert.Same(area.Receiver, other.Receiver);

        for (var round = 0; round < 2; round++)
        {
            area.ShowOutput(1);
            area.Channel = PreviewChannel.Alpha;
            Assert.NotSame(area.Receiver, other.Receiver);

            other.ShowOutput(1);
            other.Channel = PreviewChannel.Alpha;
            Assert.Same(area.Receiver, other.Receiver);

            other.ShowPreview();
            other.Channel = PreviewChannel.All;
            Assert.NotSame(area.Receiver, other.Receiver);
        }
    }

    [AvaloniaFact]
    public void Attach_TwoTimesThenDetachAndAttachAgain_ListensOneTimeAndReadsTheSourcesAgain()
    {
        var group = AddRootGroup(1);
        area.ShowOutput(1);

        for (var round = 0; round < 2; round++)
        {
            area.Attach();
            area.Attach();
            changes.Clear();
            SetOutput(group, 0);
            AssertShowsPreview();
            Assert.Single(changes, nameof(area.Receiver));

            // One Detach ends it, so the two calls of Attach made one subscription.
            area.Detach();
            changes.Clear();
            SetOutput(group, 1);
            AssertShowsPreview();
            Assert.Empty(changes);

            area.Attach();
            AssertShowsOutput(1);
        }
    }
}
