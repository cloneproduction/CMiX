// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.UI.Areas.Tree;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The interface settings of the Studio, live, for the views and the Preferences. PreferencesSettings.Interface holds
// the preferences. StudioSettings.Interface holds the areas and the engine count.
// A change goes through SettingsFile.Change.
public sealed partial class InterfaceState : ObservableObject
{
    private readonly SettingsFile<PreferencesSettings>? preferences;
    private readonly SettingsFile<StudioSettings>? file;

    // With no files, nothing is read or saved.
    public InterfaceState()
    {
    }

    public InterfaceState(SettingsFile<PreferencesSettings> preferences, SettingsFile<StudioSettings> file)
    {
        this.preferences = preferences;
        this.file = file;
    }

    // The default values of the preferences.
    private static readonly InterfaceSettings Defaults = new();

    // The default values of the areas and the engine count.
    private static readonly StudioInterfaceSettings StateDefaults = new();

    // The part of the height that the Tempo area takes in the default tree, from 0 to 1.
    private const double TempoRowShare = 0.12;

    // The part of the width that the Tree area takes next to the Inspector area in the default tree.
    private const double SidePanelShare = 0.5;

    // The key hints in the footer of the main window. On by default.
    [ObservableProperty]
    private bool showKeyHints = Defaults.ShowKeyHints;

    // The start page at the start of the Studio. On by default.
    [ObservableProperty]
    private bool showStartPage = Defaults.ShowStartPage;

    // The render list in the Log after each change. Off by default.
    [ObservableProperty]
    private bool logRenderList = Defaults.LogRenderList;

    // How many engines the list of the Network panel shows.
    [ObservableProperty]
    private int engineListCount = StateDefaults.EngineListCount;

    private LanguageChoice language = LanguageChoice.English;

    // The language of the Studio. A pick writes its code. Load sets the field, so it writes nothing.
    public LanguageChoice Language
    {
        get => language;
        set
        {
            if (SetProperty(ref language, value))
                ChangePreferences(settings => settings.Language = value.Code);
        }
    }

    public IReadOnlyList<LanguageChoice> Languages => LanguageChoice.All;

    // The tree of areas of the window. The Changed event of the tree writes the tree into the settings. Maximized is not saved.
    // The default tree has no handler. Only a tree from Load writes into the settings.
    [ObservableProperty]
    private AreaTree areas = DefaultTree();

    // A missing or broken file gives the defaults.
    public void Load()
    {
        if (preferences is null || file is null)
            return;

        var settings = preferences.Current.Interface;
        ShowKeyHints = settings.ShowKeyHints;
        ShowStartPage = settings.ShowStartPage;
        LogRenderList = settings.LogRenderList;
        SetProperty(ref language, LanguageOf(settings.Language), nameof(Language));

        var state = file.Current.Interface ?? new StudioInterfaceSettings();
        EngineListCount = EngineListCountOf(state);
        if (state.Areas is not null)
            Areas = new AreaTree(state.Areas.ToNode(PanelChoice.Tree.Key));
        else
            Areas = DefaultTree();
    }

    // A list shows at least one engine, so 0 and less say that nothing is kept.
    private static int EngineListCountOf(StudioInterfaceSettings settings)
    {
        if (settings.EngineListCount > 0)
            return settings.EngineListCount;

        return StateDefaults.EngineListCount;
    }

    // No code and an unknown code give English.
    private static LanguageChoice LanguageOf(string? code) =>
        LanguageChoice.All.FirstOrDefault(choice => choice.Code == code) ?? LanguageChoice.English;

    // The Tempo area above the Tree area side by side with the Inspector area.
    private static AreaTree DefaultTree()
    {
        var left = new AreaLeaf(PanelChoice.Tree.Key);
        var right = new AreaLeaf(PanelChoice.Inspector.Key);
        var sidePanels = new AreaSplit(SplitDirection.Horizontal, SidePanelShare, left, right);
        var tempo = new AreaLeaf(PanelChoice.Tempo.Key);
        return new AreaTree(new AreaSplit(SplitDirection.Vertical, TempoRowShare, tempo, sidePanels));
    }

    partial void OnAreasChanged(AreaTree? oldValue, AreaTree newValue)
    {
        if (oldValue is not null)
            oldValue.Changed -= OnAreasTreeChanged;

        newValue.Changed += OnAreasTreeChanged;
    }

    private void OnAreasTreeChanged(object? sender, EventArgs e) => ChangeState(settings => settings.Areas = AreaSettings.From(Areas.Root));

    partial void OnShowKeyHintsChanged(bool value) => ChangePreferences(settings => settings.ShowKeyHints = value);

    partial void OnShowStartPageChanged(bool value) => ChangePreferences(settings => settings.ShowStartPage = value);

    partial void OnLogRenderListChanged(bool value) => ChangePreferences(settings => settings.LogRenderList = value);

    partial void OnEngineListCountChanged(int value) => ChangeState(settings => settings.EngineListCount = value);

    // Changes one key of the current preferences. The other keys keep their values.
    private void ChangePreferences(Action<InterfaceSettings> change)
    {
        if (preferences is null)
            return;

        preferences.Change(settings => change(settings.Interface));
    }

    // Changes the areas or the engine count. The other keys keep their values.
    private void ChangeState(Action<StudioInterfaceSettings> change)
    {
        if (file is null)
            return;

        file.Change(settings => change(settings.Interface ??= new StudioInterfaceSettings()));
    }
}
