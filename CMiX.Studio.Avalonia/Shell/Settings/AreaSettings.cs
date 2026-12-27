// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Text.Json.Serialization;
using CMiX.UI.Areas.Tree;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// One node of the tree of areas in studio-settings.json. A leaf has Choice. A split has Direction, Ratio, First and Second.
public class AreaSettings
{
    // The Key of the PanelChoice of a leaf.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Choice { get; set; }

    // The Source of a leaf, only when it is set.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Source { get; set; }

    // The PanelSettings of a leaf, only when it is set.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PanelSettings { get; set; }

    // "Horizontal" or "Vertical", the names of SplitDirection.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Direction { get; set; }

    // The share of the first child, from 0 to 1.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double Ratio { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AreaSettings? First { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AreaSettings? Second { get; set; }

    public static AreaSettings From(AreaNode node)
    {
        return node.Match(FromSplit, FromLeaf);
    }

    private static AreaSettings FromSplit(AreaSplit split)
    {
        return new AreaSettings
        {
            Direction = split.Direction.ToString(),
            Ratio = split.Ratio,
            First = From(split.First),
            Second = From(split.Second),
        };
    }

    private static AreaSettings FromLeaf(AreaLeaf leaf)
    {
        return new AreaSettings { Choice = leaf.Key, Source = leaf.Source, PanelSettings = leaf.PanelSettings };
    }

    // A node that is not valid gives a leaf with the fallback choice.
    public AreaNode ToNode(string fallbackChoice)
    {
        if (Direction is null)
            return ToLeaf(fallbackChoice);

        return ToSplit(fallbackChoice);
    }

    private AreaNode ToLeaf(string fallbackChoice)
    {
        if (string.IsNullOrEmpty(Choice))
            return new AreaLeaf(fallbackChoice);

        return new AreaLeaf(Choice) { Source = Source, PanelSettings = PanelSettings };
    }

    private AreaNode ToSplit(string fallbackChoice)
    {
        if (First is null || Second is null || !AreaSplit.IsShare(Ratio))
            return new AreaLeaf(fallbackChoice);

        if (!Enum.GetNames<SplitDirection>().Contains(Direction!))
            return new AreaLeaf(fallbackChoice);

        var direction = Enum.Parse<SplitDirection>(Direction!);

        return new AreaSplit(direction, Ratio, First.ToNode(fallbackChoice), Second.ToNode(fallbackChoice));
    }
}
