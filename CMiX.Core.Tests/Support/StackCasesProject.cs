// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Shaders;

namespace CMiX.Core.Tests.Support;

// Fills a new project with the cases of the engine patch and their twins (docs/DEVELOPMENT.md, The render list as text).
// Each case is a root group. Its twin Tn is a root group above it, in today's shapes, with the blend Difference.
internal static class StackCasesProject
{
    public const string StackCasesFile = "stack-cases.cmix";
    public const string RootFilterFile = "root-filter-case.cmix";
    public const string RootFilterHiddenFile = "root-filter-hidden-case.cmix";
    public const string EchoFile = "echo-case.cmix";
    public const string TwoRootFiltersFile = "two-root-filters-case.cmix";
    public const string OutputRampFile = "output-ramp-case.cmix";

    private const string Red = "#FFFF0000";
    private const string Blue = "#FF0000FF";
    private const string Clear = "#00000000";

    // Each file of the cases, and the method that fills a new project with it.
    public static IReadOnlyDictionary<string, Action<Project>> Files { get; } = new Dictionary<string, Action<Project>>
    {
        [StackCasesFile] = FillStackCases,
        [RootFilterFile] = FillRootFilter,
        [RootFilterHiddenFile] = FillRootFilterHidden,
        [EchoFile] = FillEcho,
        [TwoRootFiltersFile] = FillTwoRootFilters,
        [OutputRampFile] = FillOutputRamp,
    };

    // C0d: a TexCoord ramp on output 1. The owner switches the group to output 2 and looks for a seam.
    public static void FillOutputRamp(Project project)
    {
        Add<TexCoord>(AddQuadScene(AddRootGroup(project.CompositionManager, "C0d", 1), "C0d Scene"));
    }

    // C4c: two root filters with an item between them. The Blur acts on the Rectangle and on the Mosaic of the CheckerBoard.
    public static void FillTwoRootFilters(Project project)
    {
        var root = project.CompositionManager;
        var twin = AddTwin(root, "T4c");
        Add<Blur>(twin.TextureModifierManager);
        AddRedRectangle(AddQuadScene(twin, "T4c Rectangle"));
        AddFilteredCheckerBoardScene(twin, "T4c CheckerBoard");

        Add<Blur>(root).Name.Value = "C4c Blur";
        var rectangle = AddRedRectangle(root);
        rectangle.Name.Value = "C4c Rectangle";
        rectangle.SelectedOutput.Value = 1;
        Add<Mosaic>(root).Name.Value = "C4c Mosaic";
        var checkerBoard = Add<CheckerBoard>(root);
        checkerBoard.Name.Value = "C4c CheckerBoard";
        checkerBoard.SelectedOutput.Value = 1;
    }

    // 6.2: one Echo per output. A shared engine object shows the trail of the other colour.
    public static void FillEcho(Project project)
    {
        var root = project.CompositionManager;
        AddEchoGroup(root, "E1", 1, Red, 1.0f);
        AddEchoGroup(root, "E2", 2, Blue, 3.0f);
    }

    private static void AddEchoGroup(PrefabManager root, string name, int output, string color, float seconds)
    {
        AddEchoOfAMovingRectangle(AddRootGroup(root, name, output), color, seconds);
    }

    // Adds an Echo and a Rectangle whose width an LFO moves, so the Echo leaves a trail.
    private static void AddEchoOfAMovingRectangle(Composition group, string color, float seconds)
    {
        Add<Echo>(group.LayerManager);
        var rectangle = AddRedRectangle(group.LayerManager);
        rectangle.ColorB.Value = color;

        var lfo = Add<LFOModulator>(rectangle.ModulatorManager);
        lfo.Timing.Timebase.Value = Timebase.Seconds;
        lfo.Timing.Seconds.Value = seconds;
        rectangle.Size.X.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));
    }

    // The cases C0a to C10, without C4 and C4b.
    public static void FillStackCases(Project project)
    {
        var root = project.CompositionManager;
        AddBaseline(root);
        AddOutputsAndBlend(root);
        AddTodaysParts(root);
        AddFilterBetweenTwoItems(root);
        AddFilterAtTheTop(root);
        AddTextureInAStack(root);
        var nested = AddNestedGroup(root);
        AddOwnFilters(root);
        AddMask(root, "C7", "T7", MaskMode.AllBelow);
        AddMask(root, "C7b", "T7b", MaskMode.OneBelow);
        AddHideAndSoloInANestedGroup(root);
        AddTextureInTwoGroups(root);
        AddEntityWearsAComposable(root, nested);
        AddWornAndOnTheWall(root);
    }

    // C4: a root filter over two outputs.
    public static void FillRootFilter(Project project)
    {
        var root = project.CompositionManager;
        Add<Mosaic>(AddRootFilterTwinA(root).TextureModifierManager);
        Add<Mosaic>(AddRootFilterTwinB(root).TextureModifierManager);
        AddRootFilterCase(root);
    }

    // C4b: C4 with the root filter hidden. The twins have no filter.
    public static void FillRootFilterHidden(Project project)
    {
        var root = project.CompositionManager;
        AddRootFilterTwinA(root);
        AddRootFilterTwinB(root);
        AddRootFilterCase(root).Hidden.Value = true;
    }

    private static void AddBaseline(PrefabManager root)
    {
        var group = AddRootGroup(root, "C0a", 1);
        Add<Blur>(group.TextureModifierManager);
        AddRedRectangle(AddQuadScene(group, "C0a Scene A"));
        Add<CheckerBoard>(AddQuadScene(group, "C0a Scene B"));
    }

    private static void AddOutputsAndBlend(PrefabManager root)
    {
        AddRedRectangle(AddQuadScene(AddRootGroup(root, "C0b P", 1), "C0b P Scene"));
        Add<CheckerBoard>(AddQuadScene(AddRootGroup(root, "C0b Q", 2), "C0b Q Scene"));

        var front = AddRootGroup(root, "C0b R", 1);
        SetBlend(front, BlendMode.Add, 0.5f);
        AddSolidColor(AddQuadScene(front, "C0b R Scene"), Red);

        AddSolidColor(AddQuadScene(AddRootGroup(root, "C0b S", 1), "C0b S Scene"), Blue);
    }

    private static void AddTodaysParts(PrefabManager root)
    {
        var group = AddRootGroup(root, "C0c", 1);
        Add<AlphaModifier>(group.ModifierManager).Alpha.Value = 0.5f;

        var mask = AddScene(group.LayerManager, "C0c Mask");
        mask.Mask.IsMask.Value = true;
        mask.Mask.MaskMode.Value = MaskMode.AllBelow;
        Add<Rectangle>(AddQuadTextures(mask));

        var filtered = AddScene(group.LayerManager, "C0c Mosaic");
        Add<Mosaic>(filtered.TextureModifierManager);
        Add<CheckerBoard>(AddQuadTextures(filtered));

        var worn = AddScene(group.LayerManager, "C0c Entity");
        var entity = Add<Entity>(worn.ModelEntityManager);
        Add<Blur>(Add<CheckerBoard>(entity.Texture.DiffuseTexture.TextureManager).TextureModifierManager);
    }

    // C1 and its twin T1.
    public static void AddFilterBetweenTwoItems(PrefabManager root)
    {
        var twin = AddTwin(root, "T1");
        AddRedRectangle(AddQuadScene(twin, "T1 Rectangle"));
        AddFilteredCheckerBoardScene(twin, "T1 CheckerBoard");

        var group = AddRootGroup(root, "C1", 1);
        AddRedRectangle(group.LayerManager);
        Add<Mosaic>(group.LayerManager);
        Add<CheckerBoard>(group.LayerManager);
    }

    private static void AddFilterAtTheTop(PrefabManager root)
    {
        var twin = AddTwin(root, "T1b");
        Add<Mosaic>(twin.TextureModifierManager);
        AddRedRectangle(AddQuadScene(twin, "T1b Rectangle"));
        Add<CheckerBoard>(AddQuadScene(twin, "T1b CheckerBoard"));

        var group = AddRootGroup(root, "C1b", 1);
        Add<Mosaic>(group.LayerManager);
        AddRedRectangle(group.LayerManager);
        Add<CheckerBoard>(group.LayerManager);
    }

    private static void AddTextureInAStack(PrefabManager root)
    {
        var twin = AddTwin(root, "T2");
        var front = AddScene(twin.LayerManager, "T2 Rectangle");
        SetBlend(front, BlendMode.Add, 0.5f);
        AddRedRectangle(AddQuadTextures(front));
        AddSolidColor(AddQuadScene(twin, "T2 SolidColor"), Blue);

        var group = AddRootGroup(root, "C2", 1);
        SetBlend(AddRedRectangle(group.LayerManager), BlendMode.Add, 0.5f);
        AddSolidColor(group.LayerManager, Blue);
    }

    // Gives Group B of C3.
    private static Composition AddNestedGroup(PrefabManager root)
    {
        var twin = AddTwin(root, "T3");
        AddRedRectangle(AddQuadScene(twin, "T3 Rectangle"));
        var blurred = AddScene(twin.LayerManager, "T3 CheckerBoard");
        Add<Blur>(blurred.TextureModifierManager);
        Add<CheckerBoard>(AddQuadTextures(blurred));

        var outer = AddRootGroup(root, "C3 A", 1);
        AddRedRectangle(outer.LayerManager);
        var inner = AddGroup(outer.LayerManager, "C3 B");
        Add<Blur>(inner.LayerManager);
        Add<CheckerBoard>(inner.LayerManager);
        return inner;
    }

    // C5: a cube wears Group B of C3. The cube beside it wears a CheckerBoard with Blur in its own filters, the compare.
    private static void AddEntityWearsAComposable(PrefabManager root, Composition nested)
    {
        var scene = AddScene(AddRootGroup(root, "C5", 1).LayerManager, "C5 Scene");
        AddCube(scene, "C5 Cube A", -1.0f).Edits.AddExistingItem(nested);
        Add<Blur>(Add<CheckerBoard>(AddCube(scene, "C5 Cube B", 1.0f)).TextureModifierManager);
    }

    // C10: Scene S has a cube that wears Group W. Group W is on the wall too, with an Echo of a moving Rectangle.
    private static void AddWornAndOnTheWall(PrefabManager root)
    {
        var group = AddRootGroup(root, "C10", 1);
        var scene = AddScene(group.LayerManager, "C10 S");
        var worn = AddGroup(group.LayerManager, "C10 W");
        AddEchoOfAMovingRectangle(worn, Red, 1.0f);
        AddCube(scene, "C10 Cube", 0.0f).Edits.AddExistingItem(worn);
    }

    // Adds a box entity to the scene, moved on X. Gives its texture list.
    private static PrefabManager AddCube(Layer scene, string name, float x)
    {
        var cube = Add<Entity>(scene.ModelEntityManager);
        cube.Name.Value = name;
        cube.Mesh.MeshTypeSelector.Value = MeshType.Box;
        cube.TransformSRT.Position.X.Value = x;
        return cube.Texture.DiffuseTexture.TextureManager;
    }

    private static void AddOwnFilters(PrefabManager root)
    {
        var twin = AddTwin(root, "T6");
        Add<Mosaic>(Add<CheckerBoard>(AddQuadScene(twin, "T6 CheckerBoard")).TextureModifierManager);
        AddBlurredRectangleScene(twin, "T6 Rectangle");

        var group = AddRootGroup(root, "C6", 1);
        Add<Mosaic>(Add<CheckerBoard>(group.LayerManager).TextureModifierManager);
        AddBlurredRectangleScene(group, "C6 Scene");
    }

    private static void AddMask(PrefabManager root, string caseName, string twinName, MaskMode mode)
    {
        var twin = AddTwin(root, twinName);
        var mask = AddScene(twin.LayerManager, twinName + " Mask");
        SetMask(mask, mode);
        AddRedRectangle(AddQuadTextures(mask));
        AddFilteredCheckerBoardScene(twin, twinName + " CheckerBoard");

        var group = AddRootGroup(root, caseName, 1);
        SetMask(AddRedRectangle(group.LayerManager), mode);
        Add<Mosaic>(group.LayerManager);
        Add<CheckerBoard>(group.LayerManager);
    }

    private static void AddHideAndSoloInANestedGroup(PrefabManager root)
    {
        AddRedRectangle(AddQuadScene(AddTwin(root, "T8"), "T8 Rectangle"));

        var outer = AddRootGroup(root, "C8 A", 1);
        var inner = AddGroup(outer.LayerManager, "C8 B");
        var soloed = AddScene(inner.LayerManager, "C8 X");
        AddRedRectangle(AddQuadTextures(soloed));
        Add<Mosaic>(inner.LayerManager);
        Add<CheckerBoard>(AddQuadScene(inner, "C8 Y"));
        var hidden = AddScene(outer.LayerManager, "C8 Z");
        AddSolidColor(AddQuadTextures(hidden), Blue);

        soloed.Solo.Value = true;
        hidden.Hidden.Value = true;
    }

    // The twin and the two groups of the case use the same Gradient item.
    private static void AddTextureInTwoGroups(PrefabManager root)
    {
        var twin = AddTwin(root, "T9");
        var front = AddScene(twin.LayerManager, "T9 Add");
        var back = AddScene(twin.LayerManager, "T9 Gradient");

        var first = AddRootGroup(root, "C9 A", 1);
        first.Compositing.BlendMode.Value = BlendMode.Add;
        var gradient = Add<Gradient>(first.LayerManager);
        AddRootGroup(root, "C9 B", 1).LayerManager.Edits.AddExistingItem(gradient);

        front.Compositing.BlendMode.Value = BlendMode.Add;
        AddQuadTextures(front).Edits.AddExistingItem(gradient);
        AddQuadTextures(back).Edits.AddExistingItem(gradient);
    }

    private static Composition AddRootFilterTwinA(PrefabManager root)
    {
        var twin = AddTwin(root, "T4a", 1);
        Add<CheckerBoard>(AddQuadScene(twin, "T4a CheckerBoard"));
        return twin;
    }

    private static Composition AddRootFilterTwinB(PrefabManager root)
    {
        var twin = AddTwin(root, "T4b", 2);
        AddRedRectangle(AddQuadScene(twin, "T4b Rectangle"));
        return twin;
    }

    // Adds the root filter, the CheckerBoard on output 1 and the red Rectangle on output 2. Gives the filter.
    private static Mosaic AddRootFilterCase(PrefabManager root)
    {
        var filter = Add<Mosaic>(root);
        filter.Name.Value = "C4 Mosaic";
        var checkerBoard = Add<CheckerBoard>(root);
        checkerBoard.Name.Value = "C4 CheckerBoard";
        checkerBoard.SelectedOutput.Value = 1;
        var rectangle = AddRedRectangle(root);
        rectangle.Name.Value = "C4 Rectangle";
        rectangle.SelectedOutput.Value = 2;
        return filter;
    }

    private static void AddFilteredCheckerBoardScene(Composition group, string name)
    {
        var scene = AddScene(group.LayerManager, name);
        Add<Mosaic>(scene.TextureModifierManager);
        Add<CheckerBoard>(AddQuadTextures(scene));
    }

    private static void AddBlurredRectangleScene(Composition group, string name)
    {
        var scene = AddScene(group.LayerManager, name);
        Add<Blur>(scene.TextureModifierManager);
        AddRedRectangle(AddQuadTextures(scene));
    }

    private static Composition AddRootGroup(PrefabManager root, string name, int output)
    {
        var group = AddGroup(root, name);
        group.SelectedOutput.Value = output;
        return group;
    }

    private static Composition AddTwin(PrefabManager root, string name) => AddTwin(root, name, 1);

    private static Composition AddTwin(PrefabManager root, string name, int output)
    {
        var twin = AddRootGroup(root, name, output);
        twin.Compositing.BlendMode.Value = BlendMode.Difference;
        return twin;
    }

    private static Composition AddGroup(PrefabManager list, string name)
    {
        var group = Add<Composition>(list);
        group.Name.Value = name;
        return group;
    }

    private static Layer AddScene(PrefabManager list, string name)
    {
        var scene = Add<Layer>(list);
        scene.Name.Value = name;
        return scene;
    }

    // Adds a scene with a fullscreen quad to the group. Gives the texture list of the quad.
    private static PrefabManager AddQuadScene(Composition group, string name) =>
        AddQuadTextures(AddScene(group.LayerManager, name));

    // Adds a fullscreen quad to the scene. Gives its texture list.
    private static PrefabManager AddQuadTextures(Layer scene) =>
        Add<FullscreenQuad>(scene.ModelEntityManager).Texture.DiffuseTexture.TextureManager;

    // A red shape with no background and a sharp edge, so the items below show around it.
    private static Rectangle AddRedRectangle(PrefabManager list)
    {
        var rectangle = Add<Rectangle>(list);
        rectangle.ColorA.Value = Clear;
        rectangle.ColorB.Value = Red;
        rectangle.Softness.Value = 0.0f;
        return rectangle;
    }

    private static void AddSolidColor(PrefabManager list, string color) => Add<SolidColor>(list).Color.Value = color;

    private static void SetBlend(IComposable item, BlendMode mode, float opacity)
    {
        item.Compositing.BlendMode.Value = mode;
        item.Compositing.Opacity.Value = opacity;
    }

    // The red rectangle has no background, so its alpha is the mask.
    private static void SetMask(IComposable item, MaskMode mode)
    {
        item.Mask.IsMask.Value = true;
        item.Mask.MaskMode.Value = mode;
        item.Mask.MaskChannel.Value = MaskChannel.Alpha;
    }

    private static T Add<T>(PrefabManager list) where T : IControl
    {
        T added = default;
        list.Edits.AddItem(typeof(T), item => added = (T)item);
        return added;
    }
}
