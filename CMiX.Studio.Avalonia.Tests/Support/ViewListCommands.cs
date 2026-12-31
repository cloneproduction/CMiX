// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Prefabs;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The commands that the views of a list get from the converter of the application.
internal static class ViewListCommands
{
    public static ICommand Of(PrefabManager list, ListAction action)
    {
        var converter = (IValueConverter)Application.Current!.FindResource("PrefabManagerToListCommand")!;
        return Assert.IsAssignableFrom<ICommand>(converter.Convert(list, typeof(ICommand), action, CultureInfo.InvariantCulture));
    }
}
