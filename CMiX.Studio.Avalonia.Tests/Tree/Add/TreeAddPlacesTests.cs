// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add;

public class TreeAddPlacesTests
{
    private const string Nothing = "Nothing";

    private readonly TreeNode root;

    public TreeAddPlacesTests() => root = CreateScene([], Fill).Tree.Roots[0].Parent!;

    // No row of the tests is the first of a stack or the last of another list, so the index tells "next to" from "inside".
    private static void Fill(Scene scene)
    {
        var top = scene.Project.CompositionManager;
        Add<Composition>(top, "Front");
        var group = Add<Composition>(top, "Group 1").LayerManager;
        var worn = Add<Composition>(top, "Group 2");

        Add<BubbleNoise>(group, "Front texture");
        Add<Image>(group, "Image");
        Add<Blur>(group, "Blur");
        Add<Displace>(group, "Displace");
        Add<BubbleNoise>(Add<Displace>(group, "Displace, Map full").MapSelector, "Lava, the Map");
        Add<BubbleNoise>(Add<SiftHSV>(group, "Sift HSV, Match full").MatchSelector, "Lava, the Match");
        var full = Add<SiftHSV>(group, "Sift HSV, both full");
        Add<BubbleNoise>(full.MatchSelector, "Full Match");
        Add<BubbleNoise>(full.OtherSelector, "Full Other");

        var planet = Add<Layer>(group, "Planet");
        Add<Blur>(planet.TextureModifierManager, "Own Blur");
        Add<Mosaic>(planet.TextureModifierManager, "Own Mosaic");
        Add<Blur>(planet.TextureModifierManager, "Last filter");
        var sphere = Add<Entity>(planet.ModelEntityManager, "Sphere");
        Add<Entity>(planet.ModelEntityManager, "Last entity");
        Add<Camera>(planet.CameraManager, "Camera");
        Add<Camera>(planet.CameraManager, "Last camera");
        Add<LightEntity>(planet.LightManager, "Light");
        Add<LightEntity>(planet.LightManager, "Last light");

        Add<BubbleNoise>(sphere.Texture.DiffuseTexture.TextureManager, "Lava");
        sphere.Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(worn);
        Add<BubbleNoise>(sphere.Texture.DiffuseTexture.TextureManager, "Last texture");
        Add<BubbleNoise>(sphere.Texture.MaskTexture.TextureManager, "Lava, the mask");
        Add<TranslateModifier>(sphere.ModifierManager, "Translate");
        Add<ScaleModifier>(sphere.ModifierManager, "Last modifier");
    }

    private static T Add<T>(PrefabManager list, string name) where T : IPrefab
    {
        list.Edits.AddItem(typeof(T));
        var item = (T)list.ManagerData.Items[^1];
        item.Name.Value = name;
        return item;
    }

    // Group 2 has two rows. The first one is the row under Sphere.
    private TreeNode Row(string name) =>
        name == Nothing ? root : TreeWalk.FindNode(root.Children, row => ((IPrefab)row.Item!).Name.Value == name)!;

    private static string NameOf(TreeNode row) => row.Item is IPrefab prefab ? prefab.Name.Value : "the root";

    // The place in the words of the table of the plan.
    private static string TextOf(TreeAddPlace? place)
    {
        if (place is null)
            return "No place";

        var text = PositionOf(place);
        if (place.Role is not null)
            text += ", " + place.Role;

        return place.IsInNewScene ? text + ", in a new scene" : text;
    }

    private static string PositionOf(TreeAddPlace place)
    {
        var (list, index) = (place.Place.List, place.Place.Index);
        var rows = place.Owner.Children.Where(row => ReferenceEquals(row.Owner, list)).ToList();
        var isStack = place.Owner.Item is null or Composition;
        if (index == (isStack ? 0 : rows.Count))
            return "In " + NameOf(place.Owner);

        return isStack ? "Above " + NameOf(rows[index]) : "Below " + NameOf(rows[index - 1]) + ", in " + NameOf(place.Owner);
    }

    [Theory]
    [InlineData("Image", typeof(Blur), "Above Image", "In Image")]
    [InlineData("Blur", typeof(Mosaic), "Above Blur", "Above Group 1")]
    [InlineData("Group 1", typeof(Blur), "In Group 1", "Above Group 1")]
    [InlineData("Group 1", typeof(Composition), "In Group 1", "Above Group 1")]
    [InlineData("Planet", typeof(Blur), "In Planet", "Above Planet")]
    [InlineData("Planet", typeof(Layer), "Above Planet", "Above Group 1")]
    [InlineData("Own Mosaic", typeof(Layer), "Above Planet", "Above Group 1")]
    [InlineData("Planet", typeof(Entity), "In Planet", "Above Planet, in a new scene")]
    [InlineData("Sphere", typeof(BubbleNoise), "In Sphere", "Above Planet")]
    [InlineData("Sphere", typeof(Blur), "In Planet", "Above Planet")]
    [InlineData("Lava", typeof(Blur), "In Lava", "In Planet")]
    [InlineData("Camera", typeof(LightEntity), "In Planet", "Above Planet, in a new scene")]
    [InlineData("Displace", typeof(BubbleNoise), "In Displace, Map", "Above Displace")]
    [InlineData("Displace, Map full", typeof(BubbleNoise), "Above Displace, Map full", "In Displace, Map full, Map")]
    [InlineData("Sift HSV, Match full", typeof(BubbleNoise), "In Sift HSV, Match full, Other", "Above Sift HSV, Match full")]
    [InlineData("Sift HSV, both full", typeof(BubbleNoise), "Above Sift HSV, both full", "In Sift HSV, both full, Match")]
    [InlineData("Lava, the Match", typeof(BubbleNoise), "In Sift HSV, Match full, Other", "Above Sift HSV, Match full")]
    [InlineData("Lava, the Map", typeof(BubbleNoise), "Above Displace, Map full", "Above Group 1")]
    [InlineData("Lava, the mask", typeof(BubbleNoise), "In Sphere", "Above Planet")]
    [InlineData("Group 2", typeof(BubbleNoise), "In Group 2", "Below Group 2, in Sphere")]
    [InlineData("Own Blur", typeof(Mosaic), "Below Own Blur, in Planet", "Above Planet")]
    [InlineData("Image", typeof(AlphaModifier), "No place", "No place")]
    [InlineData("Group 1", typeof(AlphaModifier), "In Group 1", "In Group 1")]
    [InlineData(Nothing, typeof(Blur), "In the root", "In the root")]
    public void For_ARowAndAType_GivesTheDefaultAndTheShiftPlace(string selected, Type type, string expected, string expectedWithShift)
    {
        var places = TreeAddPlaces.For(Row(selected), type);

        Assert.Equal(expected, TextOf(places.Default));
        Assert.Equal(expectedWithShift, TextOf(places.Other));
    }

    [Theory]
    [InlineData("Image", typeof(Image), typeof(LayersGroup), 1)]
    [InlineData("Group 1", typeof(Image), typeof(LayersGroup), 0)]
    [InlineData("Group 1", typeof(Layer), typeof(LayersGroup), 0)]
    [InlineData(Nothing, typeof(Layer), typeof(CompositionsGroup), 0)]
    [InlineData("Own Blur", typeof(Blur), typeof(FiltersGroup), 1)]
    [InlineData("Planet", typeof(Blur), typeof(FiltersGroup), 3)]
    [InlineData("Translate", typeof(ScaleModifier), typeof(ModifiersGroup), 1)]
    [InlineData("Sphere", typeof(ScaleModifier), typeof(ModifiersGroup), 2)]
    [InlineData("Sphere", typeof(TextEntity), typeof(EntitiesGroup), 1)]
    [InlineData("Planet", typeof(TextEntity), typeof(EntitiesGroup), 2)]
    [InlineData("Camera", typeof(Camera), typeof(CamerasGroup), 1)]
    [InlineData("Planet", typeof(Camera), typeof(CamerasGroup), 2)]
    [InlineData("Light", typeof(LightEntity), typeof(LightsGroup), 1)]
    [InlineData("Planet", typeof(LightEntity), typeof(LightsGroup), 2)]
    [InlineData("Lava", typeof(Image), typeof(TexturesGroup), 1)]
    [InlineData("Sphere", typeof(Image), typeof(TexturesGroup), 3)]
    [InlineData("Displace", typeof(Image), typeof(TextureInputsGroup), 0)]
    public void For_EachKindOfList_GivesTheIndexNextToTheRowOrInside(string selected, Type type, Type listKind, int index)
    {
        var place = TreeAddPlaces.For(Row(selected), type).Default!;

        Assert.IsType(listKind, place.Owner.Lists.Single(list => ReferenceEquals(list.Manager, place.Place.List)).Group);
        Assert.Equal(index, place.Place.Index);
    }

    [Fact]
    public void For_AFullInput_GivesTheIndexAfterItsTexture()
    {
        var row = Row("Displace, Map full");

        var place = TreeAddPlaces.For(row, typeof(Image)).Other!;

        Assert.Equal(new ListPlace(((Displace)row.Item!).MapSelector, 1), place.Place);
    }

    private static IReadOnlyList<Type> AllTypes() =>
    [
        typeof(Composition), typeof(Layer),
        typeof(Entity), typeof(FullscreenQuad), typeof(TextEntity), typeof(Camera), typeof(LightEntity),
        .. AddableTypes.ForInterface(typeof(ITextureSource)),
        .. AddableTypes.ForInterface(typeof(ITextureFilter)),
        .. AddableTypes.AllModifiers(),
    ];

    private static bool IsModifier(Type type) => AddableTypes.AllModifiers().Contains(type);

    private static bool IsTexture(Type type) => typeof(ITextureSource).IsAssignableFrom(type);

    private static bool CanTake(TreeList list, Type type) => list.Group switch
    {
        CompositionsGroup or LayersGroup => !IsModifier(type),
        FiltersGroup => typeof(ITextureFilter).IsAssignableFrom(type),
        EntitiesGroup => typeof(IModelEntity).IsAssignableFrom(type),
        CamerasGroup => type == typeof(Camera),
        LightsGroup => type == typeof(LightEntity),
        TexturesGroup => IsTexture(type),
        TextureInputsGroup => IsTexture(type) && list.OwnerItem is ITextureFilter,
        ModifiersGroup => IsModifier(type) && ListRules.CanHold(list.OwnerItem.GetType(), type),
        _ => throw new InvalidOperationException(list.Group.GetType().Name),
    };

    // The lists that the row and its parents show, and the list of the row. A modifier reads only the row.
    private static IEnumerable<TreeList> ListsAround(TreeNode row, Type type)
    {
        if (row.List is { } own)
            yield return own;

        for (var current = row; current is not null; current = IsModifier(type) ? null : current.Parent)
            foreach (var list in current.Lists)
                yield return list;
    }

    [Fact]
    public void For_EveryTypeOnEveryRow_UsesOnlyAListThatTakesTheType()
    {
        var types = AllTypes();
        var rows = TreeWalk.AllEntries(root.Children).Append(root).ToList();
        Assert.True(types.Count > 100, $"Only {types.Count} types were found.");
        var wrong = new List<string>();

        foreach (var row in rows)
            foreach (var type in types)
            {
                var allowed = ListsAround(row, type).Where(list => CanTake(list, type)).Select(list => list.Manager).Distinct().ToList();
                var places = TreeAddPlaces.For(row, type);
                if (!IsRight(places, allowed))
                    wrong.Add($"{type.Name} on {NameOf(row)}: {TextOf(places.Default)}, with Shift {TextOf(places.Other)}");
            }

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    private static bool IsRight(TreeAddPlaces places, IReadOnlyList<PrefabManager> allowed)
    {
        if (allowed.Count == 0)
            return places.Default is null && places.Other is null;

        if (places.Default is not { } first || places.Other is not { } other)
            return false;

        return IsIn(first, allowed) && IsIn(other, allowed) && (allowed.Count == 1) == (first == other);
    }

    private static bool IsIn(TreeAddPlace place, IReadOnlyList<PrefabManager> allowed) =>
        allowed.Contains(place.Place.List) && place.Place.Index >= 0 && place.Place.Index <= place.Place.List.ManagerData.Items.Count;

    [Theory]
    [InlineData("Planet", TreeCategory.Entity, "In Planet")]
    [InlineData("Sphere", TreeCategory.Entity, "In Planet")]
    [InlineData("Sphere", TreeCategory.Camera, "In Planet")]
    [InlineData("Lava", TreeCategory.Light, "In Planet")]
    [InlineData("Group 2", TreeCategory.Entity, "In Planet")]
    [InlineData("Image", TreeCategory.Entity, "No place")]
    [InlineData("Group 1", TreeCategory.Camera, "No place")]
    [InlineData(Nothing, TreeCategory.Light, "No place")]
    public void InNearestScene_ARow_GivesTheEndOfTheListOfTheScene(string selected, TreeCategory category, string expected)
    {
        var place = TreeAddPlaces.InNearestScene(Row(selected), category);

        Assert.Equal(expected, TextOf(place));
        if (place is not null)
            Assert.Equal(category, place.Owner.Lists.Single(list => ReferenceEquals(list.Manager, place.Place.List)).Category);
    }

    // Every modifier has an owner, so the Add panel can always say what to select.
    [Fact]
    public void OwnersOf_EveryModifier_GivesOneOrTwoKinds()
    {
        Assert.All(AddableTypes.AllModifiers(), type => Assert.InRange(TreeAddPlaces.OwnersOf(type).Count, 1, 2));
        Assert.Empty(TreeAddPlaces.OwnersOf(typeof(CMiX.Core.Texturing.Filters.Blur)));
    }
}
