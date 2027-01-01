// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Nodes;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview.Guides;

public class PreviewGuidesTests
{
    private readonly PreviewGuides guides = new();

    [Fact]
    public void Create_NoChange_HasNoGuideAndTheOptionsOfTheStart()
    {
        Assert.Empty(guides.Shown);
        Assert.Equal(16, guides.GridCells);
        Assert.Equal(PreviewGridGap.None, guides.GridGap);
        Assert.Equal(6, guides.RadialParts);
        Assert.False(guides.IsHidden);
    }

    [Fact]
    public void Shown_ANewOneWhileHidden_ShowsTheGuidesAgain()
    {
        foreach (var guide in new[] { PreviewGuide.Thirds, PreviewGuide.Grid })
        {
            guides.IsHidden = true;
            guides.Shown.Add(guide);
            Assert.False(guides.IsHidden);
        }
    }

    [Fact]
    public void Shown_OneTakenOutWhileHidden_StayHidden()
    {
        guides.Shown.Add(PreviewGuide.Thirds);
        guides.Shown.Add(PreviewGuide.Grid);
        guides.IsHidden = true;

        guides.Shown.Remove(PreviewGuide.Thirds);
        Assert.True(guides.IsHidden);

        guides.Shown.Clear();
        Assert.True(guides.IsHidden);
    }

    [Fact]
    public void HasGridAndHasRadial_WhileHidden_FollowTheirGuide()
    {
        guides.Shown.Add(PreviewGuide.Grid);
        guides.IsHidden = true;
        Assert.True(guides.HasGrid);
        Assert.False(guides.HasRadial);

        guides.Shown.Add(PreviewGuide.Radial);
        guides.Shown.Remove(PreviewGuide.Grid);
        Assert.False(guides.HasGrid);
        Assert.True(guides.HasRadial);

        guides.Shown.Clear();
        Assert.False(guides.HasRadial);
    }

    [Fact]
    public void Shown_AddAndRemove_RaiseOneChangeEach()
    {
        var changes = new List<string?>();
        guides.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        guides.Shown.Add(PreviewGuide.Center);
        guides.Shown.Remove(PreviewGuide.Center);

        Assert.Equal([nameof(PreviewGuides.Shown), nameof(PreviewGuides.Shown)], changes);
    }

    private static readonly string[] SavedKeys = ["PreviewGuides", "PreviewHidesGuides", "PreviewGridCells", "PreviewGridGap", "PreviewRadialParts"];

    private static string[] KeysOf(string text) => JsonNode.Parse(text)!.AsObject().Select(pair => pair.Key).ToArray();

    private void ChangeEachSavedValue()
    {
        guides.Shown.Add(PreviewGuide.Radial);
        guides.Shown.Add(PreviewGuide.Grid);
        guides.GridCells = 32;
        guides.GridGap = PreviewGridGap.Large;
        guides.RadialParts = 12;
        guides.IsHidden = true;
    }

    private void AssertDefaults() => Create_NoChange_HasNoGuideAndTheOptionsOfTheStart();

    [Fact]
    public void ReadFrom_TheTextOfWriteInto_GivesTheSameHiddenGuidesAndOptions()
    {
        ChangeEachSavedValue();
        var read = new PreviewGuides();

        read.ReadFrom(guides.WriteInto(null));

        Assert.Equal([PreviewGuide.Grid, PreviewGuide.Radial], read.Shown.Order());
        Assert.True(read.HasGrid);
        Assert.True(read.HasRadial);
        Assert.Equal(32, read.GridCells);
        Assert.Equal(PreviewGridGap.Large, read.GridGap);
        Assert.Equal(12, read.RadialParts);
        Assert.True(read.IsHidden);
    }

    [Fact]
    public void ReadFromAndWriteInto_ASavedText_GivesItsGuidesAndTheSameText()
    {
        const string saved = "{\"PreviewGuides\":[\"Thirds\",\"Grid\"],\"PreviewHidesGuides\":true,\"PreviewGridCells\":32,\"PreviewGridGap\":\"Large\",\"PreviewRadialParts\":8}";

        guides.ReadFrom(saved);

        Assert.Equal([PreviewGuide.Thirds, PreviewGuide.Grid], guides.Shown);
        Assert.True(guides.IsHidden);
        Assert.Equal(32, guides.GridCells);
        Assert.Equal(PreviewGridGap.Large, guides.GridGap);
        Assert.Equal(8, guides.RadialParts);
        Assert.Equal(saved, guides.WriteInto(null));
    }

    [Fact]
    public void ReadFrom_ATextWithTheSameSettings_RaisesNothing()
    {
        ChangeEachSavedValue();
        var changes = new List<string?>();
        guides.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        guides.ReadFrom(guides.WriteInto(null));
        guides.ReadFrom(guides.WriteInto("{\"Other\":1}"));

        Assert.Empty(changes);
        Assert.Equal([PreviewGuide.Radial, PreviewGuide.Grid], guides.Shown);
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
        Assert.Equal(SavedKeys, KeysOf(guides.WriteInto(text)));

        guides.ReadFrom(text);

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

        guides.ReadFrom(text);

        AssertDefaults();
    }

    [Fact]
    public void ReadFrom_OneWrongValue_KeepsTheOtherValues()
    {
        guides.ReadFrom("{\"PreviewGuides\":[\"Grid\",\"Spiral\",\"Grid\",\"Center\"],\"PreviewHidesGuides\":true,\"PreviewGridCells\":17,\"PreviewGridGap\":\"Small\",\"PreviewRadialParts\":8}");

        Assert.Equal([PreviewGuide.Center, PreviewGuide.Grid], guides.Shown.Order());
        Assert.True(guides.IsHidden);
        Assert.Equal(16, guides.GridCells);
        Assert.Equal(PreviewGridGap.Small, guides.GridGap);
        Assert.Equal(8, guides.RadialParts);
    }

    [Fact]
    public void WriteInto_ATextWithOtherKeys_ReplacesOnlyTheGuides()
    {
        guides.Shown.Add(PreviewGuide.Thirds);

        var root = JsonNode.Parse(guides.WriteInto("{\"Other\":{\"A\":[1,null]},\"PreviewGuides\":[\"Grid\"]}"))!.AsObject();

        Assert.Equal("{\"A\":[1,null]}", root["Other"]!.ToJsonString());
        Assert.Equal("[\"Thirds\"]", root["PreviewGuides"]!.ToJsonString());
        Assert.Equal(1 + SavedKeys.Length, root.Count);
    }

    [Fact]
    public void WriteInto_TheKeysOfTheGuidesAndOfTheTree_AreApart()
    {
        Assert.Empty(KeysOf(guides.WriteInto(null)).Intersect(KeysOf(new TreeViewSettings().WriteInto(null)), StringComparer.OrdinalIgnoreCase));
    }
}
