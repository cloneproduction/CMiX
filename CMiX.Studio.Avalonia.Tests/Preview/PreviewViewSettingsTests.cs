// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Nodes;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Tree;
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

    private static readonly string[] SavedKeys = ["PreviewGuides", "PreviewHidesGuides", "PreviewGridCells", "PreviewGridGap", "PreviewRadialParts"];

    private static string[] KeysOf(string text) => JsonNode.Parse(text)!.AsObject().Select(pair => pair.Key).ToArray();

    private void ChangeEachSavedValue()
    {
        settings.Guides.Add(PreviewGuide.Radial);
        settings.Guides.Add(PreviewGuide.Grid);
        settings.GridCells = 32;
        settings.GridGap = PreviewGridGap.Large;
        settings.RadialParts = 12;
        settings.HidesGuides = true;
    }

    private void AssertDefaults() => Create_NoChange_HasNoGuideAndTheOptionsOfTheStart();

    [Fact]
    public void ReadFrom_TheTextOfWriteInto_GivesTheSameHiddenGuidesAndOptions()
    {
        ChangeEachSavedValue();
        var read = new PreviewViewSettings();

        read.ReadFrom(settings.WriteInto(null));

        Assert.Equal([PreviewGuide.Grid, PreviewGuide.Radial], read.Guides.Order());
        Assert.True(read.HasGrid);
        Assert.True(read.HasRadial);
        Assert.Equal(32, read.GridCells);
        Assert.Equal(PreviewGridGap.Large, read.GridGap);
        Assert.Equal(12, read.RadialParts);
        Assert.True(read.HidesGuides);
    }

    [Fact]
    public void ReadFrom_ATextWithTheSameSettings_RaisesNothing()
    {
        ChangeEachSavedValue();
        var changes = new List<string?>();
        settings.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        settings.ReadFrom(settings.WriteInto(null));
        settings.ReadFrom(settings.WriteInto("{\"Other\":1}"));

        Assert.Empty(changes);
        Assert.Equal([PreviewGuide.Radial, PreviewGuide.Grid], settings.Guides);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("3")]
    [InlineData("{")]
    [InlineData("{\"PreviewGridCells\":8,\"PreviewGridCells\":32}")]
    public void ReadFromAndWriteInto_ATextThatIsNoObject_GiveTheDefaultsAndOnlyTheOwnKeys(string? text)
    {
        ChangeEachSavedValue();
        Assert.Equal(SavedKeys, KeysOf(settings.WriteInto(text)));

        settings.ReadFrom(text);

        AssertDefaults();
        Assert.Equal(new TreeViewSettings().Write(), TreeViewSettings.Read(text).Write());
    }

    [Theory]
    [InlineData("{\"ShowsFilters\":false}")]
    [InlineData("{\"PreviewGuides\":null,\"PreviewHidesGuides\":null,\"PreviewGridCells\":null,\"PreviewGridGap\":null,\"PreviewRadialParts\":null}")]
    [InlineData("{\"PreviewGuides\":\"Grid\",\"PreviewHidesGuides\":\"yes\",\"PreviewGridCells\":\"8\",\"PreviewGridGap\":1,\"PreviewRadialParts\":[4]}")]
    [InlineData("{\"PreviewGuides\":[\"Spiral\",\"grid\",\"6\",\"Thirds, GoldenRatio\",6,null,{},[\"Grid\"],\"\\ud800\"],\"PreviewHidesGuides\":1}")]
    [InlineData("{\"PreviewGridCells\":17,\"PreviewGridGap\":\"Huge\",\"PreviewRadialParts\":0}")]
    [InlineData("{\"PreviewGridCells\":8.5,\"PreviewGridGap\":\"\\ud800\",\"PreviewRadialParts\":99999999999}")]
    public void ReadFrom_AbsentOrWrongValues_GivesTheDefaults(string text)
    {
        ChangeEachSavedValue();

        settings.ReadFrom(text);

        AssertDefaults();
    }

    [Fact]
    public void ReadFrom_OneWrongValue_KeepsTheOtherValues()
    {
        settings.ReadFrom("{\"PreviewGuides\":[\"Grid\",\"Spiral\",\"Grid\",\"Center\"],\"PreviewHidesGuides\":true,\"PreviewGridCells\":17,\"PreviewGridGap\":\"Small\",\"PreviewRadialParts\":8}");

        Assert.Equal([PreviewGuide.Center, PreviewGuide.Grid], settings.Guides.Order());
        Assert.True(settings.HidesGuides);
        Assert.Equal(16, settings.GridCells);
        Assert.Equal(PreviewGridGap.Small, settings.GridGap);
        Assert.Equal(8, settings.RadialParts);
    }

    [Fact]
    public void WriteInto_ATextWithOtherKeys_ReplacesOnlyTheGuides()
    {
        settings.Guides.Add(PreviewGuide.Thirds);

        var root = JsonNode.Parse(settings.WriteInto("{\"Other\":{\"A\":[1,null]},\"PreviewGuides\":[\"Grid\"]}"))!.AsObject();

        Assert.Equal("{\"A\":[1,null]}", root["Other"]!.ToJsonString());
        Assert.Equal("[\"Thirds\"]", root["PreviewGuides"]!.ToJsonString());
        Assert.Equal(1 + SavedKeys.Length, root.Count);
    }

    [Fact]
    public void WriteInto_TheKeysOfTheGuidesAndOfTheTree_AreApart()
    {
        Assert.Empty(KeysOf(settings.WriteInto(null)).Intersect(KeysOf(new TreeViewSettings().WriteInto(null)), StringComparer.OrdinalIgnoreCase));
    }
}
