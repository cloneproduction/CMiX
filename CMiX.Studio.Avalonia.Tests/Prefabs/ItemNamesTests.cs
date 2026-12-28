// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.UI.Language;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public class ItemNamesTests
{
    private const string HiddenInMenu = "no menu offers the type, so its short name has no word";

    // The types whose shown default name does not start with the shown short name, and why.
    private static readonly (Type Type, string Reason)[] OtherWords =
    [
        (typeof(BillboardModifier), HiddenInMenu),
        (typeof(CharWriterModifier), HiddenInMenu),
        (typeof(RenderRandomEntityModifier), HiddenInMenu),
        (typeof(RenderSequenceEntityModifier), HiddenInMenu),
    ];

    private static IControl Create(Type type) =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    private static void AssertShown(string? chinese, string? name, object? item)
    {
        Assert.Equal(name, ItemNames.Of(name, item));
        LanguageScope.RunInChinese(() => Assert.Equal(chinese, ItemNames.Of(name, item)));
        Assert.Equal(name, ItemNames.Of(name, item));
    }

    [AvaloniaTheory]
    [InlineData(typeof(Blur), "Blur", "模糊")]
    [InlineData(typeof(Blur), "Blur.001", "模糊.001")]
    [InlineData(typeof(Blur), "Blur.1", "模糊.1")]
    [InlineData(typeof(Blur), "Blur.001.001", "模糊.001.001")]
    [InlineData(typeof(Blur), "Blur.1000", "模糊.1000")]
    [InlineData(typeof(ZoomModifier), "Zoom Modifier", "变焦修改器")]
    [InlineData(typeof(StepModulator), "Step Modulator.002", "步进调制器.002")]
    public void Of_ADefaultName_IsTranslated(Type type, string name, string chinese)
    {
        AssertShown(chinese, name, Create(type));
    }

    [AvaloniaTheory]
    [InlineData(typeof(Layer), "Blur")]
    [InlineData(typeof(Layer), "Blur.001")]
    [InlineData(typeof(Layer), "Sky")]
    [InlineData(typeof(Layer), "天空")]
    [InlineData(typeof(Blur), "blur")]
    [InlineData(typeof(Blur), "Blur 2")]
    [InlineData(typeof(Blur), "Blur.")]
    [InlineData(typeof(Blur), "Blur.001 ")]
    [InlineData(typeof(Blur), "Blur.left")]
    [InlineData(typeof(Blur), "Blurred")]
    [InlineData(typeof(ZoomModifier), "Zoom")]
    public void Of_ANameThatAUserTyped_StaysAsItIs(Type type, string name)
    {
        AssertShown(name, name, Create(type));
    }

    [AvaloniaFact]
    public void Of_AnOutput_TranslatesOnlyTheNameOfItsNumber()
    {
        var outputs = TestServiceProviderFactory.Create().GetRequiredService<Project>().OutputMappingManager.Items;

        AssertShown("输出 3", "Output 3", outputs[2]);
        AssertShown("输出 9", outputs[8].Name.Value, outputs[8]);
        AssertShown("Output 4", "Output 4", outputs[2]);
        AssertShown("Output Mapping", "Output Mapping", outputs[2]);
        AssertShown("Left wall", "Left wall", outputs[2]);
    }

    [AvaloniaFact]
    public void Of_NoItemOrNoName_GivesTheNameBack()
    {
        var blur = Create(typeof(Blur));

        AssertShown("Blur", "Blur", null);
        AssertShown("Blur", "Blur", new object());
        AssertShown(null, null, blur);
        AssertShown("", "", blur);
        AssertShown(null, null, null);
    }

    [AvaloniaFact]
    public void Of_ATypeWithNoWord_GivesTheNameBack()
    {
        var blur = Create(typeof(Blur));

        LanguageScope.Run([], () => Assert.Equal("Blur.001", ItemNames.Of("Blur.001", blur)));
    }

    [AvaloniaFact]
    public void Of_ACopyOfACopy_KeepsTheNumberOfTheProject()
    {
        var stack = TestServiceProviderFactory.Create().GetRequiredService<Project>().CompositionManager;
        stack.AddItem(typeof(Layer));
        var layer = (Layer)stack.ManagerData.Items[^1];
        layer.Name.Value = "Layer";

        var first = (Layer)stack.DuplicateItem(layer);
        var second = (Layer)stack.DuplicateItem(first);

        Assert.Equal(["Layer.001", "Layer.002"], [first.Name.Value, second.Name.Value]);
        LanguageScope.RunInChinese(() =>
        {
            var word = UiText.Of("Layer");
            Assert.NotEqual("Layer", word);
            Assert.Equal([word, word + ".001", word + ".002"], new[] { layer, first, second }.Select(item => ItemNames.Of(item.Name.Value, item)));
        });
    }

    // The menu shows the short name, the tree shows the default name: 步进 and 步进调制器.
    [AvaloniaFact]
    public void Of_TheDefaultNameOfEveryType_StartsWithTheShortNameOfTheType()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var items = typeof(IPrefab).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IPrefab).IsAssignableFrom(type))
            .Select(type => (IPrefab)factory.Create(type))
            .ToList();
        Assert.True(items.Count > 80, $"Only {items.Count} types were found. The search is broken.");

        LanguageScope.RunInChinese(() =>
        {
            var wrong = items
                .Select(item => (Type: item.GetType(), Name: ItemNames.Of(TypeDisplayName.DefaultNameOf(item.GetType()), item)!))
                .Where(shown => !shown.Name.StartsWith(AddableTypes.ShownLabelOf(shown.Type), StringComparison.Ordinal))
                .ToList();

            var unknown = wrong.Where(shown => OtherWords.All(other => other.Type != shown.Type))
                .Select(shown => $"{shown.Type.Name}: {AddableTypes.ShownLabelOf(shown.Type)} and {shown.Name}");
            Assert.True(!unknown.Any(), string.Join(Environment.NewLine, unknown));
            Assert.All(OtherWords, other => Assert.Contains(wrong, shown => shown.Type == other.Type));
            Assert.All(OtherWords, other => Assert.DoesNotContain(other.Type, AddableTypes.AllModifiers()));
        });
    }
}
