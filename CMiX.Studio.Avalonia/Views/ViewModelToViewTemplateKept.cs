// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.LogicalTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;

namespace CMiX.Studio.Avalonia.Views;

// Keeps the view when the next item has the same type, for a card that goes to another item.
public class ViewModelToViewTemplateKept : ViewModelToViewTemplate, IRecyclingDataTemplate
{
    public Control? Build(object? data, Control? existing)
    {
        if (data is null)
            return null;

        if (existing is not null && IsViewOf(existing, data) && !HoldsASizeOfTheUser(existing))
            return existing;

        return Build(data);
    }

    private static bool IsViewOf(Control view, object data) => view.GetType().Name == data.GetType().Name;

    // Only the view knows the height that the user gives to these controls with their grip.
    private static bool HoldsASizeOfTheUser(Control view) => view.GetLogicalDescendants().Any(part => part is TextBoxResizable or ListBoxCMiX);
}
