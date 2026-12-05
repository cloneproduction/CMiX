using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Xunit;
using Image = CMiX.Core.Texturing.Sources.Image;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add
{
    // AddableTypes.LabelOf gives the label of a type in the menus of the tree and in the add panels.
    public class AddableTypesTests
    {
        [Fact]
        public void LabelOf_AModifierType_DropsTheSuffix()
        {
            Assert.Equal("Translate", AddableTypes.LabelOf(typeof(TranslateModifier)));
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

        [Fact]
        public void GroupsOf_TypesWithNoCategory_GivesOneGroupWithNoHeaderInTheOrderOfTheTypes()
        {
            var group = Assert.Single(AddableTypes.GroupsOf(new[] { typeof(TranslateModifier), typeof(Image) }));

            Assert.False(group.HasHeader);
            Assert.Equal(new[] { "Translate", "Image" }, group.Items.Select(item => item.Text));
            Assert.Equal(new object[] { typeof(TranslateModifier), typeof(Image) }, group.Items.Select(item => item.Value));
        }

        [Fact]
        public void GroupsOf_TheModulators_GivesOneGroupPerCategoryInternalFirst()
        {
            var groups = AddableTypes.GroupsOf(new[] { typeof(LFOModulator), typeof(RedisFloatModulator), typeof(RandomModulator) });

            Assert.Equal(new[] { "Internal", "External" }, groups.Select(group => group.Header));
            Assert.Equal(new[] { "LFO", "Random" }, groups[0].Items.Select(item => item.Text));
            Assert.Equal(new[] { "Redis Float" }, groups[1].Items.Select(item => item.Text));
        }

        private sealed class PlainModifier
        {
        }
    }
}
