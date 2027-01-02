// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Rendering;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewSourcesTests
{
    private readonly Project project;
    private readonly PreviewSources sources;

    public PreviewSourcesTests()
    {
        var provider = TestServiceProviderFactory.Create();
        project = provider.GetRequiredService<Project>();
        sources = provider.GetRequiredService<PreviewSources>();
    }

    private Composition AddRootGroup(int output)
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var group = (Composition)project.CompositionManager.SelectedItem;
        group.SelectedOutput.Value = output;
        TestServiceProviderFactory.Pump();
        return group;
    }

    private int[] UsedOutputs() => sources.Outputs.Where(source => source.IsUsed).Select(source => source.Output).ToArray();

    [AvaloniaFact]
    public void Outputs_NoRootItem_GivesNineUnusedOutputsWithTheirSlots()
    {
        Assert.Equal(Enumerable.Range(1, OutputMappingManager.SlotCount), sources.Outputs.Select(source => source.Output));
        Assert.Empty(UsedOutputs());
        Assert.Same(project.OutputMappingManager.Items[1], sources.Outputs[1].Slot);
        Assert.Equal("CMiX Output 2", sources.Outputs[1].SenderName);
        Assert.Null(sources.Preview.Slot);
    }

    [AvaloniaFact]
    public void Outputs_RootItemsOnTwoOneAndZero_UsesOutputOneAndTwo()
    {
        AddRootGroup(2);
        AddRootGroup(1);
        AddRootGroup(0);

        Assert.Equal([1, 2], UsedOutputs());
        Assert.Equal(OutputMappingManager.SlotCount, sources.Outputs.Count);
    }

    [AvaloniaFact]
    public void Outputs_AnOutputChange_FollowsTheOutputsAndKeepsTheInstances()
    {
        var group = AddRootGroup(2);
        var kept = sources.Outputs.ToArray();
        var changes = 0;
        sources.Changed += () => changes++;

        group.SelectedOutput.Value = 1;
        TestServiceProviderFactory.Pump();
        Assert.Equal([1], UsedOutputs());

        group.SelectedOutput.Value = 0;
        TestServiceProviderFactory.Pump();
        Assert.Empty(UsedOutputs());
        Assert.Equal(kept, sources.Outputs);
        Assert.Equal(2, changes);
    }

    [AvaloniaFact]
    public void Outputs_ARootItemHiddenAndShown_FollowsTheVisibility()
    {
        var group = AddRootGroup(2);
        Assert.Equal([2], UsedOutputs());

        group.Hidden.Value = true;
        TestServiceProviderFactory.Pump();
        Assert.Empty(UsedOutputs());

        group.Hidden.Value = false;
        TestServiceProviderFactory.Pump();
        Assert.Equal([2], UsedOutputs());
    }

    [AvaloniaFact]
    public void Outputs_ARootItemRemoved_LeavesItsOutputUnused()
    {
        var group = AddRootGroup(2);
        Assert.Equal([2], UsedOutputs());

        project.CompositionManager.Edits.RemoveItem(group);
        TestServiceProviderFactory.Pump();

        Assert.Empty(UsedOutputs());
    }

    [AvaloniaFact]
    public void SourceOf_AnUnusedOutput_GivesPreview()
    {
        AddRootGroup(1);

        Assert.Same(sources.Preview, sources.SourceOf("Output 2"));
        Assert.Same(sources.Preview, sources.SourceOf(null));
        Assert.Same(sources.Outputs[0], sources.SourceOf("Output 1"));
    }
}
