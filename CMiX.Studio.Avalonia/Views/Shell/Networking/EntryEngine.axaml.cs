// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// One engine in one line. The surface comes from the entry of the list that holds it.
public partial class EntryEngine : UserControl
{
    // Runs with the EngineRow when the user presses the × of a lost engine.
    public static readonly StyledProperty<ICommand?> RemoveCommandProperty =
        AvaloniaProperty.Register<EntryEngine, ICommand?>(nameof(RemoveCommand));

    public EntryEngine()
    {
        InitializeComponent();
    }

    public ICommand? RemoveCommand
    {
        get => GetValue(RemoveCommandProperty);
        set => SetValue(RemoveCommandProperty, value);
    }
}
