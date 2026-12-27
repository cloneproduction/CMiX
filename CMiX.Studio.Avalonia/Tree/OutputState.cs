// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

// The Output setting of one use of a composable. A use in a group shows the output of the group and cannot change it.
public sealed class OutputState : ObservableObject, IDisposable
{
    private readonly IComposable item;
    private readonly PrefabManager stack;
    private readonly OutputRules rules;
    private readonly IReadOnlyList<IComposable> rootItems;

    public OutputState(IComposable item, PrefabManager stack, OutputRules rules, OutputMappingManager outputs)
    {
        this.item = item;
        this.stack = stack;
        this.rules = rules;
        Outputs = outputs.Items;
        FollowsItsGroup = rules.FollowsItsGroup(stack);
        rootItems = rules.RootItemsAbove(stack);
        item.SelectedOutput.PropertyChanged += OnSelectedOutputChanged;
        foreach (var rootItem in rootItems)
            rootItem.SelectedOutput.PropertyChanged += OnSelectedOutputChanged;
    }

    public IReadOnlyList<OutputMapping> Outputs { get; }

    public bool FollowsItsGroup { get; }

    public bool IsEditable => !FollowsItsGroup;

    public OutputMapping? SelectedOutputMapping
    {
        get => Outputs.ElementAtOrDefault(rules.OutputOf(item, stack) - 1);
        set
        {
            if (FollowsItsGroup || value is null)
                return;

            item.SelectedOutput.Value = Outputs.ToList().IndexOf(value) + 1;
        }
    }

    private void OnSelectedOutputChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(nameof(SelectedOutputMapping));

    public void Dispose()
    {
        item.SelectedOutput.PropertyChanged -= OnSelectedOutputChanged;
        foreach (var rootItem in rootItems)
            rootItem.SelectedOutput.PropertyChanged -= OnSelectedOutputChanged;
    }
}
