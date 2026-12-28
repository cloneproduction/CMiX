// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Areas;

public class PanelChoiceTests
{
    [Fact]
    public void All_TheChoices_StartWithTheTree()
    {
        var all = PanelChoice.All.ToList();

        Assert.IsType<TreePanelChoice>(PanelChoice.Tree);
        Assert.Equal(0, all.IndexOf(PanelChoice.Tree));
        Assert.Equal("Tree", PanelChoice.Tree.Name);
        Assert.Equal(new[] { PanelChoice.Tree, PanelChoice.Tabs, PanelChoice.Assets, PanelChoice.Inspector, PanelChoice.Settings, PanelChoice.Tempo, PanelChoice.Network, PanelChoice.Log, PanelChoice.Preview }, all);
    }

    // The keys are saved in the area tree of studio-settings.json. They stay the same, so saved layouts keep opening.
    [Fact]
    public void Key_EveryChoice_IsTheKeyOfSavedLayouts()
    {
        Assert.Equal(["Tree", "Tabs", "Assets", "Inspector", "Settings", "Tempo", "Network", "Log", "Preview"], PanelChoice.All.Select(choice => choice.Key));
    }

    [Fact]
    public void Settings_KeyAndName_AreSettingsAndProject()
    {
        Assert.Equal("Settings", PanelChoice.Settings.Key);
        Assert.Equal("Project", PanelChoice.Settings.Name);
        Assert.Equal("Project", PanelChoice.Settings.ToString());
    }

    [Fact]
    public void OfAreaKey_TheKeySettings_GivesTheChoiceSettings()
    {
        Assert.Same(PanelChoice.Settings, PanelChoice.OfAreaKey("Settings"));
    }

    [Fact]
    public void OfAreaKey_TheCaptionProject_GivesTheTree()
    {
        Assert.Same(PanelChoice.Tree, PanelChoice.OfAreaKey("Project"));
    }

    [Fact]
    public void TakesKeysFromPointer_EveryChoice_IsFalseOnlyForThePanelsThatShow()
    {
        Assert.Equal([PanelChoice.Tempo, PanelChoice.Network, PanelChoice.Log, PanelChoice.Preview], PanelChoice.All.Where(choice => !choice.TakesKeysFromPointer));
    }

    [Fact]
    public void KeyedOr_AnUnknownKey_GivesTheFallback()
    {
        Assert.Same(PanelChoice.Assets, PanelChoice.KeyedOr("Unknown", PanelChoice.Assets));
    }
}
