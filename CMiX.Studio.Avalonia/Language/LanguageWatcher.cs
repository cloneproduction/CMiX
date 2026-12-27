// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Language;

// Gives the application the words of the language that the user picked in Preferences.
public sealed class LanguageWatcher
{
    private readonly InterfaceState interfaceState;
    private readonly Log log;

    public LanguageWatcher(InterfaceState interfaceState, Log log)
    {
        this.interfaceState = interfaceState;
        this.log = log;
    }

    // Raised after the application has the words of the new language.
    public event EventHandler? Changed;

    // The host calls this once, before the main window exists.
    public void Attach()
    {
        interfaceState.PropertyChanged += OnInterfaceStateChanged;
        SetTable();
    }

    private void OnInterfaceStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(InterfaceState.Language))
            return;

        SetTable();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetTable()
    {
        var choice = interfaceState.Language;
        var table = choice.Table();
        UiText.SetTable(Application.Current!, table);

        if (choice != LanguageChoice.English && ReferenceEquals(table, TextTable.English))
            log.Warning($"The words of the language {choice.Name} are missing. The Studio shows English.");
    }
}
