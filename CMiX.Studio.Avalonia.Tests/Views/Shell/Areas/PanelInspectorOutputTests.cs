// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Panels;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Gradient = CMiX.Core.Texturing.Sources.Gradient;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// A root item shows its Output. A use in a group shows the output of the group, greyed out. A worn composable shows its resolution.
public class PanelInspectorOutputTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static Composition GroupOf(PanelInspectorScreen screen) => screen.ViewModel.Project.CompositionManager.ManagerData.Items.OfType<Composition>().First();

    private static SettingsOutput? OutputOf(PanelInspectorScreen screen) => screen.Find<SettingsOutput>();

    private static object? SelectedOutputOf(PanelInspectorScreen screen) => OutputOf(screen)!.GetVisualDescendants().OfType<ListBox>().Single().SelectedItem;

    private static TreeNode RootNodeOf(PanelInspectorScreen screen, object item) => screen.Tree.Roots.Single(node => ReferenceEquals(node.Item, item));

    private static TreeNode GroupNodeOf(PanelInspectorScreen screen, object item) => RootNodeOf(screen, GroupOf(screen)).Children.Single(node => ReferenceEquals(node.Item, item));

    private static ExpanderIndented? WornByOf(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<ExpanderIndented>().FirstOrDefault(expander => expander.Header as string == "Worn by");

    [AvaloniaTheory]
    [InlineData(typeof(Layer))]
    [InlineData(typeof(Gradient))]
    public void Select_ARootSceneOrTexture_ShowsItsOutput(Type type)
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.ViewModel.Project.CompositionManager.Edits.AddItem(type);
        TestServiceProviderFactory.Pump();
        var node = screen.Tree.Roots.Single(root => root.Item?.GetType() == type);

        screen.Select(node);

        var output = OutputOf(screen);
        Assert.NotNull(output);
        Assert.True(output.IsEffectivelyVisible);
        Assert.True(output.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Select_ATextureInAGroup_ShowsTheOutputOfTheGroupGreyedOut()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var group = GroupOf(screen);
        group.SelectedOutput.Value = 2;
        group.LayerManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var gradient = group.LayerManager.ManagerData.Items.OfType<Gradient>().Single();

        screen.Select(GroupNodeOf(screen, gradient));

        Assert.True(OutputOf(screen)!.IsEffectivelyVisible);
        Assert.False(OutputOf(screen)!.IsEffectivelyEnabled);
        Assert.Same(screen.ViewModel.Project.OutputMappingManager.Items[1], SelectedOutputOf(screen));
    }

    [AvaloniaFact]
    public void Drop_ATextureToTheRootAndBack_ShowsItsOwnOutputThenTheOutputOfTheGroup()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var outputs = screen.ViewModel.Project.OutputMappingManager.Items;
        var group = GroupOf(screen);
        group.SelectedOutput.Value = 2;
        group.LayerManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var gradient = group.LayerManager.ManagerData.Items.OfType<Gradient>().Single();
        screen.Select(GroupNodeOf(screen, gradient));

        screen.Tree.Drops.Drop(GroupNodeOf(screen, gradient), screen.CompositionNode, DropPosition.Before);
        TestServiceProviderFactory.Pump();
        gradient.SelectedOutput.Value = 3;
        TestServiceProviderFactory.Pump();

        Assert.Same(gradient, screen.Editor.Content);
        Assert.True(OutputOf(screen)!.IsEffectivelyEnabled);
        Assert.Same(outputs[2], SelectedOutputOf(screen));

        screen.Tree.Drops.Drop(RootNodeOf(screen, gradient), RootNodeOf(screen, group), DropPosition.Inside);
        TestServiceProviderFactory.Pump();

        Assert.Same(gradient, screen.Editor.Content);
        Assert.False(OutputOf(screen)!.IsEffectivelyEnabled);
        Assert.Same(outputs[1], SelectedOutputOf(screen));
    }

    [AvaloniaFact]
    public void Select_AGroupThatAnEntityWears_ShowsWornByWithItsResolution()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.ViewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        var worn = screen.ViewModel.Project.CompositionManager.ManagerData.Items.OfType<Composition>().Last();
        var entity = (Entity)screen.Layer.ModelEntityManager.ManagerData.Items[0];
        entity.Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(worn);
        TestServiceProviderFactory.Pump();

        screen.Select(RootNodeOf(screen, worn));

        var wornBy = WornByOf(screen);
        Assert.NotNull(wornBy);
        Assert.True(wornBy.IsVisible);
        Assert.Same(worn.TextureResolution, Assert.IsType<TextureResolution>(wornBy.Content).DataContext);
    }

    [AvaloniaFact]
    public void SelectedOutput_OfTheGroupChangesTwiceThenUndoes_ShowsEachOutputOfTheGroup()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var outputs = screen.ViewModel.Project.OutputMappingManager.Items;
        var group = GroupOf(screen);
        group.LayerManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var gradient = group.LayerManager.ManagerData.Items.OfType<Gradient>().Single();
        screen.Select(GroupNodeOf(screen, gradient));

        using (screen.UndoManager.Suspend())
            group.SelectedOutput.Value = 2;
        TestServiceProviderFactory.Pump();
        Assert.Same(outputs[1], SelectedOutputOf(screen));

        group.SelectedOutput.Value = 3;
        TestServiceProviderFactory.Pump();
        Assert.Same(outputs[2], SelectedOutputOf(screen));

        screen.UndoManager.Undo();
        TestServiceProviderFactory.Pump();
        Assert.Same(outputs[1], SelectedOutputOf(screen));
    }

    [AvaloniaFact]
    public void SelectedOutput_OfTheOldGroupAfterAnotherSelection_RefreshesNoOldOutput()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var group = GroupOf(screen);
        group.LayerManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var gradient = group.LayerManager.ManagerData.Items.OfType<Gradient>().Single();
        screen.Select(GroupNodeOf(screen, gradient));
        var old = screen.Tree.Inspector.InspectedOutput!;
        var refreshes = 0;
        old.PropertyChanged += (_, _) => refreshes++;

        screen.Select(screen.CompositionNode);
        group.SelectedOutput.Value = 2;
        TestServiceProviderFactory.Pump();

        Assert.NotSame(old, screen.Tree.Inspector.InspectedOutput);
        Assert.Equal(0, refreshes);
    }

    [AvaloniaFact]
    public void AddExistingItem_OfTheSelectedGroupThenRemoveItemThenAgain_ShowsWornByThenHidesItThenShowsIt()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.ViewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        var worn = screen.ViewModel.Project.CompositionManager.ManagerData.Items.OfType<Composition>().Last();
        var textures = ((Entity)screen.Layer.ModelEntityManager.ManagerData.Items[0]).Texture.DiffuseTexture.TextureManager;
        screen.Select(RootNodeOf(screen, worn));
        Assert.False(screen.Tree.Inspector.IsInspectedItemWorn);

        textures.Edits.AddExistingItem(worn);
        TestServiceProviderFactory.Pump();
        Assert.True(screen.Tree.Inspector.IsInspectedItemWorn);
        Assert.True(WornByOf(screen)!.IsVisible);

        textures.Edits.RemoveItem(worn);
        TestServiceProviderFactory.Pump();
        Assert.False(screen.Tree.Inspector.IsInspectedItemWorn);
        Assert.False(WornByOf(screen)?.IsVisible ?? false);

        textures.Edits.AddExistingItem(worn);
        TestServiceProviderFactory.Pump();
        Assert.True(screen.Tree.Inspector.IsInspectedItemWorn);
        Assert.True(WornByOf(screen)!.IsVisible);
    }

    [AvaloniaFact]
    public void IsExpanded_OfWornByClosedThenOpenedByTheTree_KeepsTheOpenStateOfTheTree()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.ViewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        var worn = screen.ViewModel.Project.CompositionManager.ManagerData.Items.OfType<Composition>().Last();
        ((Entity)screen.Layer.ModelEntityManager.ManagerData.Items[0]).Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(worn);
        screen.Select(RootNodeOf(screen, worn));
        var wornBy = WornByOf(screen)!;

        wornBy.IsExpanded = false;
        Assert.False(screen.Tree.Inspector.WornByIsExpanded);

        screen.Tree.Inspector.WornByIsExpanded = true;
        TestServiceProviderFactory.Pump();
        Assert.True(wornBy.IsExpanded);
    }

    [AvaloniaFact]
    public void Select_AGroupThatNoEntityWears_ShowsNoWornBy()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.CompositionNode);

        var wornBy = WornByOf(screen);
        Assert.True(wornBy is null || !wornBy.IsVisible);
    }
}
