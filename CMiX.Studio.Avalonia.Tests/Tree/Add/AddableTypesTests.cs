using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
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
