// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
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
        project.CompositionManager.AddItem(typeof(Composition));
        var group = (Composition)project.CompositionManager.SelectedItem;
        group.SelectedOutput.Value = output;
        TestServiceProviderFactory.Pump();
        return group;
    }

    private string[] Texts() => sources.Sources.Select(source => source.Text).ToArray();

    [AvaloniaFact]
    public void Sources_RootItemsOnTwoOneAndZero_GivesPreviewThenOutputOneAndTwo()
    {
        AddRootGroup(2);
        AddRootGroup(1);
        AddRootGroup(0);

        Assert.Equal(["Preview", "Output 1", "Output 2"], Texts());
        Assert.Equal("CMiX Output 2", sources.Sources[2].SenderName);
    }

    [AvaloniaFact]
    public void Sources_AnOutputChange_FollowsTheOutputs()
    {
        var group = AddRootGroup(2);
        var kept = sources.Preview;

        group.SelectedOutput.Value = 1;
        TestServiceProviderFactory.Pump();
        Assert.Equal(["Preview", "Output 1"], Texts());

        group.SelectedOutput.Value = 0;
        TestServiceProviderFactory.Pump();
        Assert.Equal(["Preview"], Texts());
        Assert.Same(kept, sources.Sources[0]);
    }

    [AvaloniaFact]
    public void SourceOf_AnUnusedOutput_GivesPreview()
    {
        AddRootGroup(1);

        Assert.Same(sources.Preview, sources.SourceOf("Output 2"));
        Assert.Same(sources.Preview, sources.SourceOf(null));
        Assert.Same(sources.Sources[1], sources.SourceOf("Output 1"));
    }
}
