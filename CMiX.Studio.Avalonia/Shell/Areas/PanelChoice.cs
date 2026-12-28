// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Areas;

// What a side panel of the main window can show. The user picks it in the list that opens from the icon at the top of the panel.
// Each choice is its own type, so the panel picks the view with a data template.
// To add a choice: add a type here, add it to All, and add a data template for it in PanelSide.
public abstract class PanelChoice
{
    protected PanelChoice(string key, string name, string iconKey)
    {
        Key = key;
        Name = name;
        IconKey = iconKey;
    }

    // The key of the choice in the area tree of studio-settings.json. Saved layouts use it: do not change it.
    public string Key { get; }

    // The text of the choice in the list. The panel shows only the icon.
    public string Name { get; }

    // The key of the icon of the choice.
    public string IconKey { get; }

    // True when the panel becomes active and gets the keys as soon as the pointer goes into it.
    public virtual bool TakesKeysFromPointer => true;

    public static PanelChoice Tree { get; } = new TreePanelChoice();
    public static PanelChoice Tabs { get; } = new TabsPanelChoice();
    public static PanelChoice Assets { get; } = new AssetsPanelChoice();
    public static PanelChoice Inspector { get; } = new InspectorPanelChoice();
    public static PanelChoice Settings { get; } = new SettingsPanelChoice();
    public static PanelChoice Tempo { get; } = new TempoPanelChoice();
    public static PanelChoice Network { get; } = new NetworkPanelChoice();
    public static PanelChoice Log { get; } = new LogPanelChoice();
    public static PanelChoice Preview { get; } = new PreviewPanelChoice();

    public static IReadOnlyList<PanelChoice> All { get; } = [Tree, Tabs, Assets, Inspector, Settings, Tempo, Network, Log, Preview];

    // The choice with this Key. A key that no choice has gives the fallback.
    public static PanelChoice KeyedOr(string? key, PanelChoice fallback)
    {
        foreach (var choice in All)
        {
            if (choice.Key == key)
                return choice;
        }

        return fallback;
    }

    // The choice that an area with this key shows. A key that no choice has gives the Tree.
    public static PanelChoice OfAreaKey(string? key) => KeyedOr(key, Tree);

    public override string ToString() => Name;
}
