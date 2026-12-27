// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class AreaSettingsTests
{
    private const string Fallback = "Tree";

    private static AreaSplit ThreeAreas() =>
        new(SplitDirection.Horizontal, 0.3, new AreaLeaf("Tree"),
            new AreaSplit(SplitDirection.Vertical, 0.6, new AreaLeaf("Inspector"), new AreaLeaf("Assets")));

    private static void AssertLeaf(string key, AreaNode node) => Assert.Equal(key, Assert.IsType<AreaLeaf>(node).Key);

    [Fact]
    public void From_ThreeAreas_GivesTheShapeOfTheTree()
    {
        var settings = AreaSettings.From(ThreeAreas());

        Assert.Null(settings.Choice);
        Assert.Equal("Horizontal", settings.Direction);
        Assert.Equal(0.3, settings.Ratio);
        Assert.Equal("Tree", settings.First!.Choice);
        Assert.Equal("Vertical", settings.Second!.Direction);
        Assert.Equal(0.6, settings.Second.Ratio);
        Assert.Equal("Inspector", settings.Second.First!.Choice);
        Assert.Equal("Assets", settings.Second.Second!.Choice);
    }

    [Fact]
    public void ToNode_FromThenToNode_KeepsTheTree()
    {
        var node = AreaSettings.From(ThreeAreas()).ToNode(Fallback);

        var split = Assert.IsType<AreaSplit>(node);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Equal(0.3, split.Ratio);
        AssertLeaf("Tree", split.First);
        var nested = Assert.IsType<AreaSplit>(split.Second);
        Assert.Equal(SplitDirection.Vertical, nested.Direction);
        Assert.Equal(0.6, nested.Ratio);
        AssertLeaf("Inspector", nested.First);
        AssertLeaf("Assets", nested.Second);
    }

    [Fact]
    public void ToNode_ALeafWithASource_KeepsTheSource()
    {
        var leaf = new AreaLeaf("Preview") { Source = "Output 1" };

        var node = AreaSettings.From(leaf).ToNode(Fallback);

        Assert.Equal("Output 1", Assert.IsType<AreaLeaf>(node).Source);
    }

    [Fact]
    public void From_ALeafWithNoSource_WritesNoSource()
    {
        var json = JsonSerializer.Serialize(AreaSettings.From(new AreaLeaf("Preview")));

        Assert.DoesNotContain("Source", json);
    }

    [Fact]
    public void ToNode_ALeafWithPanelSettings_KeepsThePanelSettings()
    {
        var leaf = new AreaLeaf("Tree") { PanelSettings = "{\"ShowsFilters\":false}" };

        var node = AreaSettings.From(leaf).ToNode(Fallback);

        Assert.Equal("{\"ShowsFilters\":false}", Assert.IsType<AreaLeaf>(node).PanelSettings);
    }

    [Fact]
    public void From_ALeafWithNoPanelSettings_WritesNoPanelSettings()
    {
        var json = JsonSerializer.Serialize(AreaSettings.From(new AreaLeaf("Tree")));

        Assert.DoesNotContain("PanelSettings", json);
    }

    [Fact]
    public void ToNode_ALeafWithAnUnknownChoice_KeepsTheChoice()
    {
        AssertLeaf("Future", new AreaSettings { Choice = "Future" }.ToNode(Fallback));
    }

    [Fact]
    public void ToNode_ALeafWithNoChoice_GivesTheFallbackLeaf()
    {
        AssertLeaf(Fallback, new AreaSettings().ToNode(Fallback));
        AssertLeaf(Fallback, new AreaSettings { Choice = "" }.ToNode(Fallback));
    }

    [Fact]
    public void ToNode_ASplitWithAMissingChild_GivesTheFallbackLeaf()
    {
        var settings = new AreaSettings { Direction = "Horizontal", Ratio = 0.5, First = new AreaSettings { Choice = "Assets" } };

        AssertLeaf(Fallback, settings.ToNode(Fallback));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-0.2)]
    [InlineData(7)]
    public void ToNode_ARatioThatIsNotAShare_GivesTheFallbackLeaf(double ratio)
    {
        var settings = new AreaSettings
        {
            Direction = "Vertical",
            Ratio = ratio,
            First = new AreaSettings { Choice = "Assets" },
            Second = new AreaSettings { Choice = "Inspector" },
        };

        AssertLeaf(Fallback, settings.ToNode(Fallback));
    }

    [Theory]
    [InlineData("Diagonal")]
    [InlineData("horizontal")]
    [InlineData("7")]
    [InlineData("1")]
    [InlineData("Horizontal,Vertical")]
    [InlineData("")]
    public void ToNode_AnUnknownDirection_GivesTheFallbackLeaf(string direction)
    {
        var settings = new AreaSettings
        {
            Direction = direction,
            Ratio = 0.5,
            First = new AreaSettings { Choice = "Assets" },
            Second = new AreaSettings { Choice = "Inspector" },
        };

        AssertLeaf(Fallback, settings.ToNode(Fallback));
    }

    [Fact]
    public void ToNode_AnInvalidNestedNode_GivesTheFallbackLeafInItsPlace()
    {
        var settings = new AreaSettings
        {
            Direction = "Horizontal",
            Ratio = 0.4,
            First = new AreaSettings { Choice = "Assets" },
            Second = new AreaSettings { Direction = "Vertical", Ratio = 0.5, First = new AreaSettings { Choice = "Tabs" } },
        };

        var split = Assert.IsType<AreaSplit>(settings.ToNode(Fallback));
        AssertLeaf("Assets", split.First);
        AssertLeaf(Fallback, split.Second);
    }

    [Fact]
    public void Serialize_TwoAreas_WritesTheJsonOfThePlan()
    {
        var tree = new AreaSplit(SplitDirection.Horizontal, 0.3, new AreaLeaf("Tree"), new AreaLeaf("Inspector"));

        var json = JsonSerializer.Serialize(AreaSettings.From(tree));

        Assert.Equal(
            "{\"Direction\":\"Horizontal\",\"Ratio\":0.3,\"First\":{\"Choice\":\"Tree\"},\"Second\":{\"Choice\":\"Inspector\"}}",
            json);
    }

    [Fact]
    public void Deserialize_TheJsonOfThePlan_GivesTheTree()
    {
        var json = "{ \"Direction\": \"Horizontal\", \"Ratio\": 0.3, \"First\": { \"Choice\": \"Tree\" }, \"Second\": { \"Choice\": \"Inspector\" } }";

        var split = Assert.IsType<AreaSplit>(JsonSerializer.Deserialize<AreaSettings>(json)!.ToNode(Fallback));

        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Equal(0.3, split.Ratio);
        AssertLeaf("Tree", split.First);
        AssertLeaf("Inspector", split.Second);
    }
}
