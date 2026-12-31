// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class PreviewViewSettingsTests
{
    private readonly PreviewViewSettings settings = new();

    [Fact]
    public void Create_NoChange_HasNoGuideAndTheOptionsOfTheStart()
    {
        Assert.Empty(settings.Guides);
        Assert.Equal(16, settings.GridCells);
        Assert.Equal(PreviewGridGap.None, settings.GridGap);
        Assert.Equal(6, settings.RadialParts);
        Assert.False(settings.HidesGuides);
    }

    [Fact]
    public void Guides_ANewOneWhileHidden_ShowsTheGuidesAgain()
    {
        foreach (var guide in new[] { PreviewGuide.Thirds, PreviewGuide.Grid })
        {
            settings.HidesGuides = true;
            settings.Guides.Add(guide);
            Assert.False(settings.HidesGuides);
        }
    }

    [Fact]
    public void Guides_OneTakenOutWhileHidden_StayHidden()
    {
        settings.Guides.Add(PreviewGuide.Thirds);
        settings.Guides.Add(PreviewGuide.Grid);
        settings.HidesGuides = true;

        settings.Guides.Remove(PreviewGuide.Thirds);
        Assert.True(settings.HidesGuides);

        settings.Guides.Clear();
        Assert.True(settings.HidesGuides);
    }

    [Fact]
    public void HasGridAndHasRadial_WhileHidden_FollowTheirGuide()
    {
        settings.Guides.Add(PreviewGuide.Grid);
        settings.HidesGuides = true;
        Assert.True(settings.HasGrid);
        Assert.False(settings.HasRadial);

        settings.Guides.Add(PreviewGuide.Radial);
        settings.Guides.Remove(PreviewGuide.Grid);
        Assert.False(settings.HasGrid);
        Assert.True(settings.HasRadial);

        settings.Guides.Clear();
        Assert.False(settings.HasRadial);
    }

    [Fact]
    public void Guides_AddAndRemove_RaiseOneChangeEach()
    {
        var changes = new List<string?>();
        settings.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        settings.Guides.Add(PreviewGuide.Center);
        settings.Guides.Remove(PreviewGuide.Center);

        Assert.Equal([nameof(PreviewViewSettings.Guides), nameof(PreviewViewSettings.Guides)], changes);
    }
}
