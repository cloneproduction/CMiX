// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // What a side panel of the main window can show. The user picks it in the list that opens from the icon at the top of the panel.
    // Each choice is its own type, so the panel picks the view with a data template.
    // To add a choice: add a type here, add it to All, and add a data template for it in PanelSide.
    public abstract class PanelChoice
    {
        protected PanelChoice(string name, string iconKey)
        {
            Name = name;
            IconKey = iconKey;
        }

        // The text of the choice in the list. The panel shows only the icon.
        public string Name { get; }

        // The key of the icon of the choice.
        public string IconKey { get; }

        public static PanelChoice Tree { get; } = new TreePanelChoice();
        public static PanelChoice Tabs { get; } = new TabsPanelChoice();
        public static PanelChoice Assets { get; } = new AssetsPanelChoice();
        public static PanelChoice Inspector { get; } = new InspectorPanelChoice();
        public static PanelChoice Settings { get; } = new SettingsPanelChoice();

        public static IReadOnlyList<PanelChoice> All { get; } = new[] { Tree, Tabs, Assets, Inspector, Settings };

        // The choice with this Name. A name that no choice has gives the fallback.
        public static PanelChoice NamedOr(string? name, PanelChoice fallback)
        {
            foreach (var choice in All)
            {
                if (choice.Name == name)
                    return choice;
            }

            return fallback;
        }

        public override string ToString() => Name;
    }

    // The project tree: one flat list of rows.
    public sealed class TreePanelChoice : PanelChoice
    {
        public TreePanelChoice() : base("Tree", "Tree") { }
    }

    // The tabs of the app, with the master beat under them.
    public sealed class TabsPanelChoice : PanelChoice
    {
        public TabsPanelChoice() : base("Tabs", "Tabs") { }
    }

    // The assets of the project: the folders and files that the items point to.
    public sealed class AssetsPanelChoice : PanelChoice
    {
        public AssetsPanelChoice() : base("Assets", "Resources") { }
    }

    // The editor of the item that is selected in the tree.
    public sealed class InspectorPanelChoice : PanelChoice
    {
        public InspectorPanelChoice() : base("Inspector", "Inspector") { }
    }

    // The settings of the Studio.
    public sealed class SettingsPanelChoice : PanelChoice
    {
        public SettingsPanelChoice() : base("Settings", "Settings") { }
    }
}
