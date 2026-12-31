// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// What one Preview panel shows of its image.
public sealed class PreviewViewSettings : ObservableObject
{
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

        OnPropertyChanged(nameof(Guides));
    }
}
