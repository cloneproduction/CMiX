// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Materials;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tempo;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using CheckerBoard = CMiX.Core.Texturing.Sources.CheckerBoard;
using Composition = CMiX.Core.Compositing.Composition;
using Convolution = CMiX.Core.Texturing.Filters.Convolution;
using CurveModulator = CMiX.Core.Modulation.Modulators.CurveModulator;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using Mosaic = CMiX.Core.Texturing.Filters.Mosaic;
using Noise = CMiX.Core.Texturing.Sources.Noise;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The parts of the inspector that appear by situation, in the work of the operator. The items are in a layer of their own.
internal sealed class MeasuredSituations
{
    private readonly MeasuredScreen screen;
    private readonly MeasuredInspector inspector;
    private readonly MeasuredTreeAdd adder;
    private readonly Layer layer;
    private readonly Entity entity;
    private readonly LightEntity light;
    private readonly Camera camera;
    private readonly Convolution convolution;
    private readonly Mosaic filter;
    private readonly Mosaic modulated;
    private readonly LFOModulator modulator;

    public MeasuredSituations(MeasuredScreen screen, MeasuredInspector inspector)
    {
        this.screen = screen;
        this.inspector = inspector;
        adder = new MeasuredTreeAdd(screen);
        layer = (Layer)MeasuredKinds.Add(screen.Compositions[0].LayerManager, typeof(Layer));
        entity = (Entity)MeasuredKinds.Add(layer.ModelEntityManager, typeof(Entity));
        light = (LightEntity)MeasuredKinds.Add(layer.LightManager, typeof(LightEntity));
        camera = (Camera)MeasuredKinds.Add(layer.CameraManager, typeof(Camera));
        convolution = (Convolution)MeasuredKinds.Add(layer.TextureModifierManager, typeof(Convolution));
        convolution.CustomIsExpanded = true;
        filter = (Mosaic)MeasuredKinds.Add(layer.TextureModifierManager, typeof(Mosaic));
        modulated = (Mosaic)MeasuredKinds.Add(layer.TextureModifierManager, typeof(Mosaic));
        modulator = (LFOModulator)MeasuredKinds.Add(modulated.ModulatorManager, typeof(LFOModulator));
    }

    private PrefabManager Textures => entity.Texture.DiffuseTexture.TextureManager;

    private IModulatorBindable AssignedValue => modulated.Roundness;

    private Button AssignDot => inspector.PartOf<ButtonModulatorAssign>(AssignedValue).FindControl<Button>("assignButton")!;

    public IReadOnlyList<MeasuredSituation> All() =>
    [
        PickInAList("Light: pick the type Spot Light", light, light.Settings.Type, LightType.AmbientLight, LightType.SpotLight,
            () => ListOf(light.Settings.Type), () => inspector.ShowsPart("Angle", light.Settings.Angle)),
        ClickAPart("Camera: switch to orthographic", camera, () => camera.Settings.IsOrthographic.Value = false,
            () => inspector.PartOf("Orthographic", camera.Settings), () => inspector.ShowsPart("Orthographic Size", camera.Settings.OrthographicSize)),
        PickInAList("Entity: pick the geometry Text", entity, entity.Mesh.MeshTypeSelector, MeshType.Plane, MeshType.Text,
            () => (ComboBoxCaptioned)inspector.PartOf("Type", entity.Mesh), () => inspector.ShowsPart<Text3DSettings>(entity.Mesh.Text3DSettings)),
        ClickAPart("Entity: pick the pipeline Specular", entity, () => entity.Material.Pipeline.Value = PipelineType.Constant,
            () => EntryOf("Pipeline", entity.Material, PipelineType.Specular), () => inspector.ShowsPart("Specularity", entity.Material.Specularity)),
        ClickAPart("Layer: make it a mask", layer, () => layer.Mask.IsMask.Value = false,
            () => screen.Inspector.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "maskToggle"),
            () => inspector.ShowsPart("Mask Mode", layer)),
        OpenASection("Filter: open the Blend section", filter, () => filter.BlendIsExpanded = false, "Blend"),
        OpenTheBlendModes(),
        PickInAList("Convolution: pick the kernel Custom", convolution, convolution.Kernel, ConvolutionKernel.Sharpen, ConvolutionKernel.Custom,
            () => ListOf(convolution.Kernel), () => inspector.ShowsPart<VectorModulatable>(convolution.Row0)),
        OpenTheAssignMenu(),
        AssignTheModulator(),
        TakeTheModulatorAway(),
        AddAModulator(typeof(LFOModulator)),
        AddAModulator(typeof(CurveModulator)),
        ClickAPart("LFO: switch the timebase to Seconds", modulated, () => modulator.Timing.Timebase.Value = Timebase.Beats,
            () => EntryOf("Timebase", modulator, Timebase.Seconds), () => inspector.ShowsPart("Seconds", modulator.Timing.Seconds)),
        AddATexture(),
        PickAnotherTexture(),
    ];

    private MeasuredSituation ClickAPart(string name, IControl item, Action takeBack, Func<Control> part, Func<bool> shows) =>
        new() { Name = name, Item = item, TakeBack = takeBack, Aim = () => inspector.AimAt(part()), Act = inspector.Click, Shows = shows };

    private MeasuredSituation OpenASection(string name, IControl item, Action close, string header) =>
        ClickAPart(name, item, close, () => ChevronOf(SectionOf(header)), () => SectionOf(header).GetVisualDescendants().OfType<PanelCollapse>().First().Child!.IsEffectivelyVisible);

    // The list is open before the measured time. The open of a list is a situation of its own.
    private MeasuredSituation PickInAList<T>(string name, IControl item, GenericValue<T> value, T before, T picked, Func<ComboBoxCaptioned> list, Func<bool> shows) =>
        new()
        {
            Name = name,
            Item = item,
            TakeBack = () => value.Value = before,
            Aim = () =>
            {
                var box = OpenList(list());
                inspector.AimAt(box.ContainerFromItem(picked!)!);
            },
            Act = inspector.Click,
            Shows = shows,
        };

    private MeasuredSituation OpenTheBlendModes()
    {
        ComboBox Box() => BoxOf((ComboBoxCaptioned)inspector.PartOf("Blend Mode", filter));
        return ClickAPart("Filter: open the list of the blend modes", filter,
            () =>
            {
                if (ReferenceEquals(inspector.Editor.Content, filter))
                    Box().IsDropDownOpen = false;
                filter.BlendIsExpanded = true;
            },
            Box,
            () => Box().IsDropDownOpen && Box().GetRealizedContainers().Any(MeasuredInspector.IsShown));
    }

    private MeasuredSituation OpenTheAssignMenu() =>
        ClickAPart("Filter: open the menu that assigns a modulator", modulated,
            () =>
            {
                CloseTheAssignMenu();
                Unassign();
            },
            () => AssignDot, () => AssignDot.Flyout!.IsOpen && MenuEntries().Any(MeasuredInspector.IsShown));

    private MeasuredSituation AssignTheModulator() => new()
    {
        Name = "Filter: assign the modulator to a value",
        Item = modulated,
        TakeBack = () =>
        {
            CloseTheAssignMenu();
            Unassign();
        },
        Aim = () => AimInTheAssignMenu(choice => choice.Selection is not null),
        Act = inspector.Click,
        Shows = () => ReferenceEquals(AssignedValue.BoundModulator, modulator) && !Equals(ToolTip.GetTip(AssignDot), "Assign Modulator"),
    };

    private MeasuredSituation TakeTheModulatorAway() => new()
    {
        Name = "Filter: remove the modulator from a value",
        Item = modulated,
        TakeBack = () =>
        {
            CloseTheAssignMenu();
            AssignedValue.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.First(AssignedValue.CanBind)));
        },
        Aim = () => AimInTheAssignMenu(choice => choice.Selection is null),
        Act = inspector.Click,
        Shows = () => AssignedValue.BoundModulator is null && Equals(ToolTip.GetTip(AssignDot), "Assign Modulator") && !AssignDot.Flyout!.IsOpen,
    };

    private MeasuredSituation AddAModulator(Type type) => new()
    {
        Name = $"Filter: add the first modulator, {type.Name}",
        Item = filter,
        TakeBack = () => RemoveEvery(filter.ModulatorManager),
        Aim = () => adder.OpenModulatorPanel(filter.ModulatorManager, type),
        Act = adder.Click,
        Shows = () => HasTheViewOf(type, filter.ModulatorManager.ManagerData.Items),
    };

    private MeasuredSituation AddATexture() => new()
    {
        Name = "Entity: add the first texture, Noise",
        Item = entity,
        TakeBack = () => RemoveEvery(Textures),
        Aim = () => adder.OpenTexturePanel(Textures, typeof(Noise)),
        Act = adder.Click,
        Shows = () => HasTheViewOf(typeof(Noise), Textures.ManagerData.Items),
    };

    private MeasuredSituation PickAnotherTexture() =>
        ClickAPart("Entity: pick another texture in its list", entity,
            () =>
            {
                if (Textures.ManagerData.Items.Count != 2)
                {
                    RemoveEvery(Textures);
                    MeasuredKinds.Add(Textures, typeof(Noise));
                    MeasuredKinds.Add(Textures, typeof(CheckerBoard));
                }
                Textures.SelectAt(0);
            },
            () => inspector.Editor.GetVisualDescendants().OfType<ListBoxItem>().First(entry => ReferenceEquals(entry.DataContext, Textures.ManagerData.Items[1])),
            () => HasTheViewOf(typeof(CheckerBoard), Textures.ManagerData.Items));

    private static void RemoveEvery(PrefabManager list)
    {
        foreach (var item in list.ManagerData.Items.ToList())
            list.Edits.RemoveItem(item);
    }

    private bool HasTheViewOf(Type type, IEnumerable<IControl> items) =>
        items.Any(item => item.GetType() == type && inspector.Editor.GetVisualDescendants().OfType<Control>()
            .Any(view => view.GetType().Name == type.Name && ReferenceEquals(view.DataContext, item) && MeasuredInspector.IsShown(view)));

    private ComboBoxCaptioned ListOf(IControl value) => inspector.PartOf<ComboBoxCaptioned>(value);

    private static ComboBox BoxOf(ComboBoxCaptioned list) => list.GetVisualDescendants().OfType<ComboBox>().Single();

    private ComboBox OpenList(ComboBoxCaptioned list)
    {
        var box = BoxOf(list);
        inspector.AimAt(box);
        inspector.Click();
        Assert.True(box.IsDropDownOpen);
        return box;
    }

    private Control EntryOf(string caption, object dataContext, object item) =>
        inspector.PartOf(caption, dataContext).GetVisualDescendants().OfType<ListBox>().Single().ContainerFromItem(item)!;

    private ExpanderIndented SectionOf(string header) =>
        inspector.Editor.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => Equals(section.Header, header));

    private static Chevron ChevronOf(ExpanderIndented section) =>
        section.GetVisualDescendants().OfType<ToggleButton>().First(part => part.Name == "PART_toggle")
            .GetVisualDescendants().OfType<Chevron>().First(part => part.IsEffectivelyVisible);

    private IEnumerable<MenuItem> MenuEntries() => screen.Window.GetVisualDescendants().OfType<MenuItem>().Where(entry => entry.DataContext is ModulatorOutputChoice);

    private void AimInTheAssignMenu(Func<ModulatorOutputChoice, bool> isPicked)
    {
        inspector.AimAt(AssignDot);
        inspector.Click();
        Assert.True(AssignDot.Flyout!.IsOpen);
        inspector.AimAt(MenuEntries().First(entry => isPicked((ModulatorOutputChoice)entry.DataContext!)));
    }

    private void CloseTheAssignMenu()
    {
        if (ReferenceEquals(inspector.Editor.Content, modulated))
            AssignDot.Flyout!.Hide();
    }

    private void Unassign() => AssignedValue.SetModulatorCommand.Execute(null);
}
