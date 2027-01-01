// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Menus;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Choices;

// A row of icons that picks one value, with the menu of a value editor. Its theme is ListBoxInlineIcons.
// The menu has Reset only while the list has a ResetCommand.
public class ListBoxIcons : ListBox, IValueText
{
    public ListBoxIcons()
    {
        ContextMenuGuard.Install(this);
        ValueMenu.FollowWithOptionalReset(this, ResetCommandProperty);
        ContextMenuGuard.BlockOtherThanLeftPress(this);
    }

    public static readonly StyledProperty<ICommand?> ResetCommandProperty =
        AvaloniaProperty.Register<ListBoxIcons, ICommand?>(nameof(ResetCommand));
    public ICommand? ResetCommand
    {
        get => GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(ListBox);

    bool IValueText.CanCopyValueText() => ItemText.IsNamed(SelectedItem);

    string IValueText.CopyValueText() => SelectedItem?.ToString() ?? string.Empty;

    bool IValueText.CanPasteValueText(string? text) => ItemText.Find(Items, text) is not null;

    void IValueText.PasteValueText(string? text)
    {
        if (ItemText.Find(Items, text) is { } item)
            SelectedItem = item;
    }
}
