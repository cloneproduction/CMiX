using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Controls.Pickers;
using Xunit;
using Image = CMiX.Core.Texturing.Sources.Image;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add;

// AddableTypes.LabelOf gives the label of a type in the menus of the tree and in the add panels.
public class AddableTypesTests
{
    [Fact]
    public void LabelOf_AModifierType_DropsTheSuffix()
    {
        Assert.Equal("Translate", AddableTypes.LabelOf(typeof(TranslateModifier)));
    }

    // Step is also the size of a step, and Zoom is also the scale of a texture.
    [AvaloniaTheory]
    [InlineData(typeof(StepModulator), "Step", "步进")]
    [InlineData(typeof(ZoomModifier), "Zoom", "变焦")]
    [InlineData(typeof(ScaleModifier), "Scale", "缩放")]
    [InlineData(typeof(Blur), "Blur", "模糊")]
    public void ShownLabelOf_AType_IsTheWordOfItsKind(Type type, string english, string chinese)
    {
        Assert.Equal(english, AddableTypes.ShownLabelOf(type));

        LanguageScope.RunInChinese(() => Assert.Equal(chinese, AddableTypes.ShownLabelOf(type)));
    }

    [AvaloniaTheory]
    [InlineData(typeof(IModulator))]
    [InlineData(typeof(ITextureFilter))]
    [InlineData(typeof(ITextureSource))]
    public void GroupsOf_InChinese_KeepsTheOrderOfTheEnglishNames(Type interfaceType)
    {
        var types = AddableTypes.ForInterface(interfaceType);
        var english = AddableTypes.GroupsOf(types);

        LanguageScope.RunInChinese(() =>
        {
            var chinese = AddableTypes.GroupsOf(types);

            Assert.Equal(ValuesOf(english), ValuesOf(chinese));
            Assert.DoesNotContain(chinese, group => english.Any(other => other.Header == group.Header));
        });
    }

    private static List<object?> ValuesOf(IEnumerable<PickerGroup> groups) => groups.SelectMany(group => group.Items).Select(item => item.Value).ToList();

    [Fact]
    public void LabelOf_AModulatorType_DropsTheSuffix()
    {
        Assert.Equal("LFO", AddableTypes.LabelOf(typeof(LFOModulator)));
    }

    [Fact]
    public void LabelOf_TheLISAModulator_IsLISA()
    {
        Assert.Equal("LISA", AddableTypes.LabelOf(typeof(LISAModulator)));
    }

    [Fact]
    public void LabelOf_ATextureType_KeepsTheName()
    {
        Assert.Equal("Image", AddableTypes.LabelOf(typeof(Image)));
    }

    [Fact]
    public void LabelOf_ATypeWithAModifierLabel_UsesTheLabel()
    {
        Assert.Equal("Visibility", AddableTypes.LabelOf(typeof(ComposableVisibilityModifier)));
    }

    [Fact]
    public void LabelOf_ATypeThatIsNoModifier_KeepsTheSuffix()
    {
        Assert.Equal("Plain Modifier", AddableTypes.LabelOf(typeof(PlainModifier)));
    }

    [Fact]
    public void GroupsOf_TypesWithNoCategory_GivesOneGroupWithNoHeaderInTheOrderOfTheTypes()
    {
        var group = Assert.Single(AddableTypes.GroupsOf([typeof(TranslateModifier), typeof(Image)]));

        Assert.False(group.HasHeader);
        Assert.Equal(["Translate", "Image"], group.Items.Select(item => item.Text));
        Assert.Equal([typeof(TranslateModifier), typeof(Image)], group.Items.Select(item => item.Value));
    }

    [Fact]
    public void GroupsOf_TheModulators_GivesOneGroupPerCategoryInternalFirst()
    {
        var groups = AddableTypes.GroupsOf([typeof(LFOModulator), typeof(RedisFloatModulator), typeof(RandomModulator)]);

        Assert.Equal(["Internal", "External"], groups.Select(group => group.Header));
        Assert.Equal(["LFO", "Random"], groups[0].Items.Select(item => item.Text));
        Assert.Equal(["Redis Float"], groups[1].Items.Select(item => item.Text));
    }

    [Fact]
    public void GroupsOf_TheModulators_GivesEachEntryThePathOfItsCategory()
    {
        var groups = AddableTypes.GroupsOf([typeof(LFOModulator), typeof(RedisFloatModulator)]);

        Assert.Equal(["Internal"], groups[0].Items.Select(item => item.Path));
        Assert.Equal(["External"], groups[1].Items.Select(item => item.Path));
    }

    [Fact]
    public void GroupsOf_TypesWithNoCategory_GivesNoPath()
    {
        var group = Assert.Single(AddableTypes.GroupsOf([typeof(TranslateModifier)]));

        Assert.All(group.Items, item => Assert.Null(item.Path));
    }

    [Fact]
    public void GroupsOf_TheFilters_GivesOneGroupPerCategoryInTheOrderOfTheEnum()
    {
        var types = AddableTypes.ForInterface(typeof(ITextureFilter));

        var groups = AddableTypes.GroupsOf(types);

        var categories = Enum.GetValues<FilterCategory>().Where(category => types.Any(type => FilterCategoryAttribute.Of(type) == category));
        Assert.Equal(categories.Select(category => category.ToString()), groups.Select(group => group.Header));
        Assert.All(groups, group => Assert.Equal(TreeCategory.Filter, group.Kind));
        foreach (var type in types)
        {
            var group = Assert.Single(groups, candidate => candidate.Items.Any(item => Equals(item.Value, type)));
            Assert.Equal(FilterCategoryAttribute.Of(type).ToString(), group.Header);
        }
    }

    [Fact]
    public void GroupsOf_TheSources_GivesOneGroupPerCategoryInTheOrderOfTheEnum()
    {
        var groups = AddableTypes.GroupsOf(AddableTypes.ForInterface(typeof(ITextureSource)));

        Assert.Equal(Enum.GetNames<SourceCategory>(), groups.Select(group => group.Header));
        Assert.All(groups, group => Assert.Equal(TreeCategory.Texture, group.Kind));
        Assert.Equal(5, groups[0].Items.Count);
        Assert.Equal(["Bubble Noise", "Fbm", "Lava", "Liquish", "Noise", "Voronoi", "Voronoise", "White Noise"], groups[1].Items.Select(item => item.Text));
        Assert.Equal(["Checker Board", "Electricity", "Grid", "Plasma", "Quasi Crystal"], groups[2].Items.Select(item => item.Text));
        Assert.Equal(["Gradient", "Gradient Mesh", "Pillow", "Rectangle", "Solid Color", "Tex Coord"], groups[3].Items.Select(item => item.Text));
    }

    [Fact]
    public void GroupsOf_TheSources_ShowsGridPatternAsGridInThePatternGroup()
    {
        var groups = AddableTypes.GroupsOf(AddableTypes.ForInterface(typeof(ITextureSource)));

        var pattern = Assert.Single(groups, group => group.Header == nameof(SourceCategory.Pattern));
        var entry = Assert.Single(pattern.Items, item => Equals(item.Value, typeof(GridPattern)));
        Assert.Equal("Grid", entry.Text);
    }

    // TreeAddIds.ForType makes the id of the Recent history from the name of the type.
    [Fact]
    public void Names_EveryAddableType_IsUnique()
    {
        var types = AddableTypes.AllModifiers()
            .Concat(AddableTypes.ForInterface(typeof(IModulator)))
            .Concat(AddableTypes.ForInterface(typeof(ITextureSource)))
            .Concat(AddableTypes.ForInterface(typeof(ITextureFilter)))
            .Distinct();

        Assert.Empty(types.GroupBy(type => type.Name).Where(group => group.Count() > 1).Select(group => group.Key));
    }

    private sealed class PlainModifier
    {
    }
}
