// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups.Input;

// The entry of a popup under a drag: it finds the entry, lights it and picks it.
internal static class PopupEntries
{
    // An entry has IsEntry. A text box of the popup, a trailing control and a disabled entry are no entry.
    public static Control? EntryOf(Visual hit, Control popupContent)
    {
        foreach (var visual in hit.GetSelfAndVisualAncestors())
        {
            if (visual is TextBox || PopupPressDrag.IsTrailing(visual))
                return null;

            if (visual is Control entry && PopupPressDrag.GetIsEntry(entry))
            {
                if (entry.IsEffectivelyEnabled)
                    return entry;
                return null;
            }

            if (visual == popupContent)
                return null;
        }

        return null;
    }

    public static void Light(Control? entry)
    {
        if (entry is MenuItem item)
        {
            LightMenuItem(item);
            return;
        }

        entry?.Classes.Set("highlighted", true);
    }

    public static void Unlight(Control? entry)
    {
        if (entry is MenuItem item)
        {
            if (!item.IsSubMenuOpen)
                item.IsSelected = false;
            return;
        }

        entry?.Classes.Set("highlighted", false);
    }

    // The pointer over a menu entry selects it and opens its submenu. The submenus of the other entries of that menu close.
    private static void LightMenuItem(MenuItem item)
    {
        if (ItemsControl.ItemsControlFromItemContainer(item) is { } menu)
        {
            foreach (var container in menu.GetRealizedContainers())
            {
                if (container is not MenuItem other || ReferenceEquals(other, item))
                    continue;
                other.Close();
                other.IsSelected = false;
            }
        }

        item.IsSelected = true;
        if (item.HasSubMenu)
            item.Open();
    }

    public static void Pick(Control entry)
    {
        switch (entry)
        {
            case ComboBoxItem comboItem when ItemsControl.ItemsControlFromItemContainer(comboItem) is ComboBox combo:
                combo.SelectedIndex = combo.IndexFromContainer(comboItem);
                combo.IsDropDownOpen = false;
                break;

            case ListBoxItem listItem when ItemsControl.ItemsControlFromItemContainer(listItem) is ListBox list:
                list.SelectedIndex = list.IndexFromContainer(listItem);
                break;

            case MenuItem item:
                PickMenuItem(item);
                break;

            case Button button:
                PickButton(button);
                break;

            default:
                entry.RaiseEvent(new RoutedEventArgs(PopupPressDrag.PickEvent, entry));
                break;
        }
    }

    // The same as a click of the menu: a check entry toggles, the entry runs its command, and the menu closes.
    private static void PickMenuItem(MenuItem item)
    {
        if (item.HasSubMenu)
            return;

        if (item.ToggleType == MenuItemToggleType.CheckBox)
            item.IsChecked = !item.IsChecked;
        else if (item.ToggleType == MenuItemToggleType.Radio)
            item.IsChecked = true;

        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        if (!item.StaysOpenOnClick)
            item.GetLogicalAncestors().OfType<MenuBase>().LastOrDefault()?.Close();
    }

    // The automation peer clicks the button as the pointer does: the Click event, then the command.
    private static void PickButton(Button button)
    {
        var peer = ControlAutomationPeer.CreatePeerForElement(button);
        if (peer.GetProvider<IInvokeProvider>() is { } invoke)
            invoke.Invoke();
        else if (peer.GetProvider<IToggleProvider>() is { } toggle)
            toggle.Toggle();
    }
}
