// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing;

public partial class Composition : ComposableBase, IStack
{
    public Composition(PartFactory parts, Project project) : base(parts)
    {
        LayerManager = parts.Make<PrefabManager>();

        // An item that holds or wears this group, at any depth, cannot go into its stack.
        LayerManager.CanAddExistingItem = control => !ComposableLoopRules.WouldLoop(this, control);
        Project = project;

        SelectedOutput.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<int>.Value))
                OnPropertyChanged(nameof(SelectedOutputMapping));
        };
    }

    public PrefabManager LayerManager { get; set; }
    PrefabManager IStack.Stack => LayerManager;
    public Project Project { get; }

    public IReadOnlyList<OutputMapping> Outputs => Project.OutputMappingManager.Items;

    public OutputMapping SelectedOutputMapping
    {
        get => Project.OutputMappingManager.Items.ElementAtOrDefault(SelectedOutput.Value - 1);
        set => SelectedOutput.Value = Project.OutputMappingManager.Items.ToList().IndexOf(value) + 1;
    }

    [ObservableProperty]
    private bool outputSettingsIsExpanded = true;

    public override void FromModel(IControlModel model)
    {
        base.FromModel(model);

        // A number that is not an output gives the first output. 0 is the value of a nested item and stays.
        if (SelectedOutput.Value != 0 && SelectedOutputMapping is null)
            SelectedOutput.Value = 1;

        MoveFiltersToTheStack();
    }

    // An older file keeps the filters of the group in its own list, and the top filter runs first.
    // In the stack the filter nearest the layers runs first, so the list turns over at the top of the stack.
    // The move sends no message: every peer makes it when it loads the group.
    private void MoveFiltersToTheStack()
    {
        var filters = TextureModifierManager.Collection;
        var listIsHidden = filters.Hidden.Value;

        foreach (var filter in filters.ManagerData.Items.ToList())
        {
            LayerManager.Collection.InsertItem(filter, 0);
            filters.RemoveItem(filter);

            if (listIsHidden && filter is IPrefab prefab)
                prefab.Hidden.Value = true;
        }
    }

    public override void Dispose()
    {
        LayerManager.Dispose();
        base.Dispose();
    }
}
