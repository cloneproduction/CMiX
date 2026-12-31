// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// What one Preview panel shows of its image.
public sealed class PreviewViewSettings : ObservableObject
{
    public static IReadOnlyList<int> GridCellsChoices { get; } = [8, 16, 32];

    public static IReadOnlyList<int> RadialPartsChoices { get; } = [4, 5, 6, 8, 12];

    public PreviewViewSettings()
    {
        Guides.CollectionChanged += OnGuidesChanged;
    }

    public PreviewZoom Zoom { get; } = new();

    public PreviewChannel Channel
    {
        get;
        set => SetProperty(ref field, value);
    }

    // A change in the list raises PropertyChanged for Guides.
    public ObservableCollection<PreviewGuide> Guides { get; } = [];

    // Also true while the guides are hidden.
    public bool HasGrid
    {
        get;
        private set => SetProperty(ref field, value);
    }

    // Also true while the guides are hidden.
    public bool HasRadial
    {
        get;
        private set => SetProperty(ref field, value);
    }

    // The number of columns of the Grid.
    public int GridCells
    {
        get;
        set => SetProperty(ref field, value);
    } = 16;

    public PreviewGridGap GridGap
    {
        get;
        set => SetProperty(ref field, value);
    }

    public int RadialParts
    {
        get;
        set => SetProperty(ref field, value);
    } = 6;

    // A new guide sets it to false.
    public bool HidesGuides
    {
        get;
        set => SetProperty(ref field, value);
    }

    private void OnGuidesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace)
            HidesGuides = false;

        HasGrid = Guides.Contains(PreviewGuide.Grid);
        HasRadial = Guides.Contains(PreviewGuide.Radial);
        OnPropertyChanged(nameof(Guides));
    }
}
