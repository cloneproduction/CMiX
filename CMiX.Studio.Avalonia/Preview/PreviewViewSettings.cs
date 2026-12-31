// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// What one Preview panel shows of its image. The guides and their options are saved in the PanelSettings of the area.
public sealed class PreviewViewSettings : ObservableObject
{
    private const string GuidesKey = "PreviewGuides";
    private const string HidesGuidesKey = "PreviewHidesGuides";
    private const string GridCellsKey = "PreviewGridCells";
    private const string GridGapKey = "PreviewGridGap";
    private const string RadialPartsKey = "PreviewRadialParts";

    private const int DefaultGridCells = 16;
    private const int DefaultRadialParts = 6;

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
    } = DefaultGridCells;

    public PreviewGridGap GridGap
    {
        get;
        set => SetProperty(ref field, value);
    }

    public int RadialParts
    {
        get;
        set => SetProperty(ref field, value);
    } = DefaultRadialParts;

    // A new guide sets it to false.
    public bool HidesGuides
    {
        get;
        set => SetProperty(ref field, value);
    }

    // A value that is absent or not allowed gives its default. The zoom and the channel stay.
    public void ReadFrom(string? text)
    {
        var root = ObjectOf(text);
        ReadGuides(root[GuidesKey] as JsonArray ?? []);
        GridCells = ChoiceOf(root[GridCellsKey], GridCellsChoices, DefaultGridCells);
        GridGap = GridGapOf(TextOf(root[GridGapKey]));
        RadialParts = ChoiceOf(root[RadialPartsKey], RadialPartsChoices, DefaultRadialParts);
        // Last, because a new guide sets it to false.
        HidesGuides = root[HidesGuidesKey] is JsonValue value && value.TryGetValue(out bool hides) && hides;
    }

    // Replaces only the keys of the guides and keeps the other keys of the text.
    public string WriteInto(string? text)
    {
        var root = ObjectOf(text);
        root[GuidesKey] = new JsonArray(Guides.Select(guide => (JsonNode)guide.ToString()).ToArray());
        root[HidesGuidesKey] = HidesGuides;
        root[GridCellsKey] = GridCells;
        root[GridGapKey] = GridGap.ToString();
        root[RadialPartsKey] = RadialParts;
        return root.ToJsonString();
    }

    private void ReadGuides(JsonArray saved)
    {
        var names = saved.Select(TextOf).ToHashSet();
        foreach (var guide in Enum.GetValues<PreviewGuide>())
        {
            var isOn = names.Contains(guide.ToString());
            if (isOn && !Guides.Contains(guide))
                Guides.Add(guide);
            else if (!isOn)
                Guides.Remove(guide);
        }
    }

    // A text that is not a JSON object gives an empty object. The count reads the keys, and two equal keys throw there.
    private static JsonObject ObjectOf(string? text)
    {
        try
        {
            return JsonNode.Parse(text ?? "") is JsonObject { Count: > 0 } root ? root : [];
        }
        catch (Exception)
        {
            return [];
        }
    }

    // The read of a text with half a character throws.
    private static string? TextOf(JsonNode? node)
    {
        try
        {
            return node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static int ChoiceOf(JsonNode? node, IReadOnlyList<int> choices, int start)
    {
        if (node is JsonValue value && value.TryGetValue(out int number) && choices.Contains(number))
            return number;

        return start;
    }

    private static PreviewGridGap GridGapOf(string? name) =>
        Enum.GetValues<PreviewGridGap>().FirstOrDefault(gap => gap.ToString() == name);

    private void OnGuidesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace)
            HidesGuides = false;

        HasGrid = Guides.Contains(PreviewGuide.Grid);
        HasRadial = Guides.Contains(PreviewGuide.Radial);
        OnPropertyChanged(nameof(Guides));
    }
}
