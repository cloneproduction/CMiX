// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Collection;

namespace CMiX.Studio.Avalonia.Views.Shell.Keyboard;

// The items of a panel that can be its current item: the title of a section or a card, an asset and a tab of the Tabs panel.
// A key on one of them changes no value of the project.
public static class PanelCurrentItem
{
    // The selected asset, else the first asset, else the shown tab, else the first title. Null when the panel has none.
    public static Control? FirstOf(PanelSide panel)
    {
        var items = ItemsOf(panel);
        var assets = items.OfType<ListBoxItem>().ToList();
        return assets.FirstOrDefault(asset => asset.IsSelected)
            ?? assets.FirstOrDefault()
            ?? items.OfType<TabItem>().FirstOrDefault()
            ?? items.FirstOrDefault();
    }

    // The item that holds the control: the control itself, else the title of its section. Null when no section holds it.
    public static Control? ItemOf(Control control)
    {
        if (IsItem(control))
            return control;

        return control.GetVisualAncestors().OfType<Expander>().Select(TitleOf).FirstOrDefault(title => title is not null && CanFocus(title));
    }

    // The next item or the place of a card that is not in the window. The caller shows the card of the place first.
    public static Control? After(PanelSide panel, Control item) => StopsOf(panel).SkipWhile(found => !ReferenceEquals(found, item)).Skip(1).FirstOrDefault();

    public static Control? Before(PanelSide panel, Control item) => StopsOf(panel).TakeWhile(found => !ReferenceEquals(found, item)).LastOrDefault();

    public static bool IsItem(Control control) => IsTitle(control) || IsAsset(control) || IsShownTab(control);

    public static bool IsTitle(Control control) => control is ToggleButton { TemplatedParent: Expander };

    public static bool CanFocus(InputElement element) =>
        element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible && element.GetVisualRoot() is not null;

    private static bool IsAsset(Control control) => control is ListBoxItem && control.FindAncestorOfType<AssetManager>() is not null;

    private static bool IsShownTab(Control control) => control is TabItem { IsSelected: true } && control.FindAncestorOfType<PanelMainTabs>() is not null;

    private static List<Control> ItemsOf(PanelSide panel) => StopsOf(panel).Where(IsItem).ToList();

    private static IEnumerable<Control> StopsOf(PanelSide panel) =>
        panel.GetVisualDescendants().OfType<Control>().Where(control => IsItem(control) && CanFocus(control) || IsPlaceWithNoCard(control));

    private static bool IsPlaceWithNoCard(Control control) =>
        control is ContentControlNearView { IsEffectivelyVisible: true } place && place.Card?.IsAttachedToVisualTree() != true;

    private static Control? TitleOf(Expander section) =>
        section.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(toggle => ReferenceEquals(toggle.TemplatedParent, section));
}
