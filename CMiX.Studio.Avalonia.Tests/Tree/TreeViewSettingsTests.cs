// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Nodes;
using CMiX.Studio.Avalonia.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree;

public class TreeViewSettingsTests
{
    [Fact]
    public void Read_NoText_ShowsEveryKindButTheModifiers()
    {
        var settings = TreeViewSettings.Read(null);

        Assert.True(settings.ShowsFilters);
        Assert.True(settings.ShowsEntities);
        Assert.True(settings.ShowsCameras);
        Assert.True(settings.ShowsLights);
        Assert.False(settings.ShowsModifiers);
        Assert.False(settings.ShowsVisibleOnly);
    }

    [Fact]
    public void Read_TheTextOfWrite_GivesTheSameToggles()
    {
        var written = new TreeViewSettings { ShowsFilters = false, ShowsLights = false, ShowsModifiers = true, ShowsVisibleOnly = true };

        var read = TreeViewSettings.Read(written.Write());

        Assert.False(read.ShowsFilters);
        Assert.True(read.ShowsEntities);
        Assert.True(read.ShowsCameras);
        Assert.False(read.ShowsLights);
        Assert.True(read.ShowsModifiers);
        Assert.True(read.ShowsVisibleOnly);
        Assert.Equal(written.Write(), read.Write());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"ShowsFilters\":\"yes\"}")]
    [InlineData("[1,2]")]
    public void Read_ATextThatDoesNotParse_GivesTheDefaults(string text)
    {
        Assert.Equal(new TreeViewSettings().Write(), TreeViewSettings.Read(text).Write());
    }

    [Fact]
    public void Read_ATextWithoutAToggle_KeepsTheDefaultOfThatToggle()
    {
        var read = TreeViewSettings.Read("{\"ShowsFilters\":false}");

        Assert.False(read.ShowsFilters);
        Assert.False(read.ShowsModifiers);
        Assert.True(read.ShowsEntities);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("3")]
    [InlineData("{")]
    [InlineData("{\"Other\":1,\"Other\":2}")]
    public void WriteInto_ATextThatIsNoObject_HoldsOnlyTheToggles(string? text)
    {
        var settings = new TreeViewSettings { ShowsLights = false };

        Assert.Equal(settings.Write(), settings.WriteInto(text));
    }

    [Fact]
    public void WriteInto_ATextWithOtherKeys_ReplacesOnlyTheToggles()
    {
        var settings = new TreeViewSettings { ShowsLights = false };

        for (var round = 0; round < 2; round++)
        {
            var root = JsonNode.Parse(settings.WriteInto("{\"Other\":{\"A\":[1,null]},\"ShowsLights\":true}"))!.AsObject();

            Assert.Equal("{\"A\":[1,null]}", root["Other"]!.ToJsonString());
            Assert.False((bool)root["ShowsLights"]!);
            Assert.Equal(7, root.Count);
        }
    }
}
