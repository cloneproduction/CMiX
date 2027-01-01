// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Rendering;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests;

// ControlFactory.Create gives each value the default of its model, so Reset restores that default. ResetAll resets every part.
public class ResetTests
{
    private static ControlFactory CreateFactory() =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    private static void AssertResetRestores(GenericValue<float> value, float expected)
    {
        Assert.Equal(expected, value.Value);
        value.Value = 2f;
        Assert.Equal(2f, value.Value);
        value.Reset();
        Assert.Equal(expected, value.Value);
    }

    // The factory gives a new control a name and a new shader a preset name. Reset gives the empty name of the model.
    private static bool IsResetGap(string path) =>
        path.EndsWith(".Name", StringComparison.Ordinal) || path.EndsWith(".PresetName", StringComparison.Ordinal);

    // A value whose default the factory did not take goes back to zero on Reset and fails here.
    [Theory]
    [MemberData(nameof(ControlRoundTripTests.Types), MemberType = typeof(ControlRoundTripTests))]
    public void Reset_OfEveryChangedValue_GivesTheValueOfANewControl(Type type)
    {
        var fresh = ValueWalker.Collect(CreateFactory().Create(type));
        var changed = ValueWalker.Collect(CreateFactory().Create(type));
        var n = 0;
        foreach (var value in changed.Values)
            value.Change(n++);

        foreach (var value in changed.Values)
            value.Reset();

        var wrong = fresh
            .Where(entry => !IsResetGap(entry.Key))
            .Where(entry => !changed.ContainsKey(entry.Key) || !Equals(entry.Value.Value, changed[entry.Key].Value))
            .Select(entry => $"{entry.Key} is {(changed.TryGetValue(entry.Key, out var after) ? after.Value : "missing")} after the reset and {entry.Value.Value} on a new control.")
            .ToList();

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Reset_OfAValueOfACreatedControl_RestoresTheModelDefault()
    {
        var text = (TextEntity)CreateFactory().Create(typeof(TextEntity));

        AssertResetRestores(text.FontSize, 0.8f);
        AssertResetRestores(text.LineHeight, 1.5f);
        AssertResetRestores(text.Width, 9.0f);
    }

    [Fact]
    public void Reset_OfAValueOfALoadedControl_RestoresTheDefaultNotTheSavedValue()
    {
        var source = (TextEntity)CreateFactory().Create(typeof(TextEntity));
        var model = (TextEntityModel)source.ToModel();
        model.FontSize = model.FontSize with { Value = 3f };

        var loaded = (TextEntity)CreateFactory().Create(model);

        Assert.Equal(3f, loaded.FontSize.Value);
        loaded.FontSize.Reset();
        Assert.Equal(0.8f, loaded.FontSize.Value);
    }

    [Fact]
    public void Reset_OfAConstructorDefault_RestoresIt()
    {
        var blur = (Blur)CreateFactory().Create(typeof(Blur));

        Assert.Equal(0.0f, blur.Radius.Value);
        blur.Radius.Value = 0.9f;
        Assert.Equal(0.9f, blur.Radius.Value);
        blur.Radius.ResetCommand.Execute(null);
        Assert.Equal(0.0f, blur.Radius.Value);
    }

    [Fact]
    public void Reset_OfTheStepsOfAStepModulator_RestoresTheModelDefault()
    {
        var modulator = (StepModulator)CreateFactory().Create(typeof(StepModulator));
        var rampUp = StepPatternPresets.All.Single(preset => preset.Name == "Ramp up").Pattern;

        modulator.Steps.Value = StepPatternPresets.All.Single(preset => preset.Name == "Flat").Pattern;
        modulator.Steps.Reset();

        Assert.Equal(rampUp, modulator.Steps.Value);
    }

    [Fact]
    public void TransformSRTModifier_ScaleStartsAtOne_AndResetRestoresIt()
    {
        var modifier = (TransformSRTModifier)CreateFactory().Create(typeof(TransformSRTModifier));

        Assert.All([modifier.Scale.X, modifier.Scale.Y, modifier.Scale.Z, modifier.UniformScale],
            scale => Assert.Equal(1f, scale.Value));

        modifier.Scale.X.Value = 3f;
        modifier.Scale.X.ResetCommand.Execute(null);

        Assert.Equal(1f, modifier.Scale.X.Value);
        Assert.Equal(0f, modifier.Position.X.Value);
        Assert.Equal(0f, modifier.Rotation.X.Value);
    }

    [Fact]
    public void MasterBeat_StartsWithTheModelDefaults_AndResetRestoresThem()
    {
        var beat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();

        Assert.Equal(0, beat.Index.Value);
        Assert.Equal(7, beat.BeatIndex.Value);
        Assert.Equal(1000f, beat.Period.Value);
        Assert.Equal(1000f, beat.Periods[7]);

        beat.Index.Value = 2;
        beat.BeatIndex.Value = 9;
        beat.Period.Value = 500f;
        beat.Index.Reset();
        beat.BeatIndex.Reset();
        beat.Period.Reset();

        Assert.Equal(0, beat.Index.Value);
        Assert.Equal(7, beat.BeatIndex.Value);
        Assert.Equal(1000f, beat.Period.Value);
    }

    // The child is built by a nested Create while the layer loads. It must not take the loaded layer values as defaults.
    [Fact]
    public void Create_OfALayerWithAChild_KeepsTheDefaultsOfTheLayer()
    {
        var source = (Layer)CreateFactory().Create(typeof(Layer));
        source.Compositing.Opacity.Value = 0.5f;
        source.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var model = (LayerModel)source.ToModel();
        Assert.Single(model.ModelEntityManager.ManagerData.Items);

        var loaded = (Layer)CreateFactory().Create(model);

        Assert.Single(loaded.ModelEntityManager.ManagerData.Items);
        Assert.Equal(0.5f, loaded.Compositing.Opacity.Value);
        loaded.Compositing.Opacity.Reset();
        Assert.Equal(1.0f, loaded.Compositing.Opacity.Value);
    }

    // The first Composition resolves the Project, and the Project builds the output mappings with nested Creates.
    [Fact]
    public void Create_ANestedCreate_KeepsTheDefaultsOfTheOuterControl()
    {
        var composition = (Composition)CreateFactory().Create(typeof(Composition));

        composition.Compositing.Opacity.Value = 0.5f;
        composition.Compositing.BackgroundColor.Value = "#FFFFFFFF";
        composition.Compositing.Opacity.Reset();
        composition.Compositing.BackgroundColor.Reset();

        Assert.Equal(1.0f, composition.Compositing.Opacity.Value);
        Assert.Equal("#FF000000", composition.Compositing.BackgroundColor.Value);
    }

    [Fact]
    public void Create_ANestedCreate_KeepsTheDefaultOfItsOwnModel()
    {
        var provider = TestServiceProviderFactory.Create();
        provider.GetRequiredService<ControlFactory>().Create(typeof(Composition));
        var slot = provider.GetRequiredService<Project>().OutputMappingManager.Items[2];

        Assert.Equal(TexcoordSemantic.Texcoord2, slot.TexcoordSemantic.Value);
        slot.TexcoordSemantic.Reset();

        Assert.Equal(TexcoordSemantic.Texcoord0, slot.TexcoordSemantic.Value);
    }

    // A composite value and the value type of its parts.
    public static TheoryData<Type, Type> Composites => new TheoryData<Type, Type>
    {
        { typeof(Integer2), typeof(int) },
        { typeof(Vector2), typeof(float) },
        { typeof(Vector3), typeof(float) },
        { typeof(FloatRange), typeof(float) },
    };

    [Theory]
    [MemberData(nameof(Composites))]
    public void ResetAllCommand_OfACompositeValue_ResetsEveryPartToItsDefault(Type compositeType, Type valueType)
    {
        var provider = TestServiceProviderFactory.Create();
        dynamic composite = provider.GetRequiredService(compositeType);
        var parts = ChangeEveryPart((object)composite, valueType);

        ((System.Windows.Input.ICommand)composite.ResetAllCommand).Execute(null);

        for (var i = 0; i < parts.Count; i++)
            Assert.Equal(Convert.ChangeType(i + 1, valueType), (object)parts[i].Value);
    }

    [Theory]
    [MemberData(nameof(Composites))]
    public void ResetAllCommand_OfACompositeValue_IsOneStepAndOneMessage(Type compositeType, Type valueType)
    {
        var provider = TestServiceProviderFactory.Create();
        dynamic composite = provider.GetRequiredService(compositeType);
        var parts = ChangeEveryPart((object)composite, valueType);
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        ((System.Windows.Input.ICommand)composite.ResetAllCommand).Execute(null);

        Assert.Equal(1, undo.StepCount);
        var message = Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
        Assert.Equal(parts.Count, message.Messages.Count());

        provider.GetRequiredService<TransactionManager>().Undo();
        foreach (var part in parts)
            Assert.Equal(Convert.ChangeType(9, valueType), (object)part.Value);
    }

    [Theory]
    [MemberData(nameof(Composites))]
    public void ResetAllCommand_WhenEveryPartHasItsDefault_MakesNoStepAndNoMessage(Type compositeType, Type valueType)
    {
        var provider = TestServiceProviderFactory.Create();
        dynamic composite = provider.GetRequiredService(compositeType);
        foreach (var part in ChangeEveryPart((object)composite, valueType))
            part.Reset();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        ((System.Windows.Input.ICommand)composite.ResetAllCommand).Execute(null);

        Assert.Equal(0, undo.StepCount);
        Assert.Empty(sender.Outgoing);
    }

    // Gives each part the default 1, 2, 3 and the value 9.
    private static List<dynamic> ChangeEveryPart(object composite, Type valueType)
    {
        var parts = new List<dynamic>();
        foreach (var property in composite.GetType().GetProperties())
            if (property.PropertyType == typeof(GenericValue<>).MakeGenericType(valueType))
                parts.Add(property.GetValue(composite)!);

        Assert.True(parts.Count > 1);
        for (var i = 0; i < parts.Count; i++)
        {
            parts[i].Value = (dynamic)Convert.ChangeType(i + 1, valueType);
            parts[i].SetDefaults();
        }

        foreach (var part in parts)
            part.Value = (dynamic)Convert.ChangeType(9, valueType);
        return parts;
    }
}
