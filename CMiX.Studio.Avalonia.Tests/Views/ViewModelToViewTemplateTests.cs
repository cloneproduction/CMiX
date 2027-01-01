using System.IO;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.LocatorFixtures.Models;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using StudioViews = CMiX.Studio.Avalonia.Views;

namespace CMiX.Studio.Avalonia.Tests.Views
{
    // The locator finds a view by the type name of the model, only in the root namespace.
    public class ViewModelToViewTemplateTests
    {
        private const string Root = "CMiX.Studio.Avalonia.Tests.LocatorFixtures.Screens";

        private static ViewModelToViewTemplate Fixture() =>
            new(typeof(ViewModelToViewTemplateTests).Assembly, Root);

        [Fact]
        public void Scan_AViewInTheRootNamespace_FindsIt()
        {
            Assert.True(Fixture().Match(new Alpha()));
        }

        [Fact]
        public void Scan_AViewInAChildNamespace_IgnoresIt()
        {
            Assert.False(Fixture().Match(new Beta()));
        }

        [Fact]
        public void Scan_TheStudioDialogs_IgnoresThem()
        {
            Assert.False(new ViewModelToViewTemplate().Match(new LocatorFixtures.Models.DialogMessage()));
        }

        [Fact]
        public void Scan_TypesThatAreNotConcreteControls_IgnoresThem()
        {
            var template = Fixture();

            Assert.False(template.Match(new Delta()));
            Assert.False(template.Match(new Epsilon()));
        }

        [Fact]
        public void ModelWithoutAView_AndNull_DoNotMatch()
        {
            var template = Fixture();

            Assert.False(template.Match(new Zeta()));
            Assert.False(template.Match(null));
        }

        [AvaloniaFact]
        public void Build_AModel_CreatesItsView()
        {
            var template = Fixture();

            Assert.IsType<LocatorFixtures.Screens.Alpha>(template.Build(new Alpha()));
        }

        [Fact]
        public void Match_EveryViewOfACoreClass_IsFound()
        {
            var coreClasses = typeof(ControlFactory).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .ToLookup(type => type.Name);
            var template = new ViewModelToViewTemplate();

            bool IsFound(string view) =>
                coreClasses[view].Any(type => template.Match(RuntimeHelpers.GetUninitializedObject(type)));

            var missing = ViewFolderTests.CoreFoldersOfViews().Keys
                .Where(view => !IsFound(Path.GetFileNameWithoutExtension(view)))
                .ToList();

            Assert.Empty(missing);
        }

        [AvaloniaFact]
        public void Match_TheStudioViews_FindsEachByItsModel()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Filters.Blur));
            var template = new ViewModelToViewTemplate();

            Assert.True(template.Match(blur));
            Assert.IsType<StudioViews.Blur>(template.Build(blur));
        }

        [AvaloniaFact]
        public void Build_TheNextItemWithTheViewOfTheOneBefore_KeepsTheViewOnlyForTheSameType()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var template = new ViewModelToViewTemplateKept();
            var view = template.Build(factory.Create(typeof(CMiX.Core.Texturing.Filters.Blur)), null);

            Assert.IsType<StudioViews.Blur>(view);
            Assert.Same(view, template.Build(factory.Create(typeof(CMiX.Core.Texturing.Filters.Blur)), view));
            Assert.IsType<StudioViews.Wave>(template.Build(factory.Create(typeof(CMiX.Core.Texturing.Filters.Wave)), view));
            Assert.Null(template.Build(null, view));
        }

        // The user gives a height to a part of these views, and the next item must not have it.
        [AvaloniaTheory]
        [InlineData(typeof(CMiX.Core.Modulation.Modifiers.SplitModifier))]
        [InlineData(typeof(CMiX.Core.Modulation.Modifiers.ColorPaletteModifier))]
        public void Build_TheNextItemOfAViewWithASizeOfTheUser_MakesANewView(Type type)
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var template = new ViewModelToViewTemplateKept();
            var view = template.Build(factory.Create(type), null);

            Assert.NotSame(view, template.Build(factory.Create(type), view));
        }
    }
}

namespace CMiX.Studio.Avalonia.Tests.LocatorFixtures.Models
{
    public class Alpha { }
    public class Beta { }
    public class Delta { }
    public class Epsilon { }
    public class Zeta { }
    public class DialogMessage { }
}

namespace CMiX.Studio.Avalonia.Tests.LocatorFixtures.Screens
{
    public class Alpha : Control { }
    public class Delta { }
    public abstract class Epsilon : Control { }
}

namespace CMiX.Studio.Avalonia.Tests.LocatorFixtures.Screens.Nested
{
    public class Beta : Control { }
}
