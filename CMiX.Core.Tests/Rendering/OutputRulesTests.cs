// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering;

public class OutputRulesTests
{
    private readonly OutputRules rules;
    private readonly Project project;
    private readonly Composition root;
    private readonly Composition nested;

    // A root group on output 3 holds a nested group.
    public OutputRulesTests()
    {
        var provider = TestServiceProviderFactory.Create();
        rules = provider.GetRequiredService<OutputRules>();
        project = provider.GetRequiredService<Project>();

        project.CompositionManager.AddItem(typeof(Composition));
        root = (Composition)project.CompositionManager.SelectedItem;
        root.SelectedOutput.Value = 3;

        root.LayerManager.AddItem(typeof(Composition));
        nested = (Composition)root.LayerManager.SelectedItem;
    }

    [Fact]
    public void OutputOf_ANestedStack_GivesTheOutputOfItsRootItem()
    {
        Assert.Equal(3, rules.OutputOf(root.LayerManager));
        Assert.Equal(3, rules.OutputOf(nested.LayerManager));
    }

    [Fact]
    public void OutputOf_TheRootStack_GivesZero()
    {
        Assert.Equal(0, rules.OutputOf(project.CompositionManager));
    }

    [Fact]
    public void OutputAfterMove_ToTheRoot_KeepsTheShownOutput()
    {
        Assert.Equal(3, rules.OutputAfterMove(nested.LayerManager, project.CompositionManager));
    }

    [Fact]
    public void OutputAfterMove_IntoAGroup_GivesZero()
    {
        Assert.Equal(0, rules.OutputAfterMove(project.CompositionManager, root.LayerManager));
        Assert.Equal(0, rules.OutputAfterMove(root.LayerManager, nested.LayerManager));
    }
}
