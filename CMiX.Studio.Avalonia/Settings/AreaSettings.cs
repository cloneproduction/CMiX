// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.UI.Areas.Tree;

namespace CMiX.Studio.Avalonia.Settings
{
    // One node of the tree of areas in studio-settings.json. A leaf has Choice. A split has Direction, Ratio, First and Second.
    public class AreaSettings
    {
        // The Key of the PanelChoice of a leaf.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Choice { get; set; }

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
            return new AreaSettings { Choice = leaf.Key };
        }

        // A node that is not valid gives a leaf with the fallback choice.
        public AreaNode ToNode(string fallbackChoice)
        {
            if (Direction == null)
                return ToLeaf(fallbackChoice);

            return ToSplit(fallbackChoice);
        }

        private AreaNode ToLeaf(string fallbackChoice)
        {
            if (string.IsNullOrEmpty(Choice))
                return new AreaLeaf(fallbackChoice);

            return new AreaLeaf(Choice);
        }

        private AreaNode ToSplit(string fallbackChoice)
        {
            if (First == null || Second == null || !AreaSplit.IsShare(Ratio))
                return new AreaLeaf(fallbackChoice);

            SplitDirection direction;
            if (Direction == nameof(SplitDirection.Horizontal))
                direction = SplitDirection.Horizontal;
            else if (Direction == nameof(SplitDirection.Vertical))
                direction = SplitDirection.Vertical;
            else
                return new AreaLeaf(fallbackChoice);

            return new AreaSplit(direction, Ratio, First.ToNode(fallbackChoice), Second.ToNode(fallbackChoice));
        }
    }
}
