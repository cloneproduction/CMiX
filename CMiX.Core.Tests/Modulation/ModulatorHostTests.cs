// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation;

public class ModulatorHostTests
{
    [Fact]
    public void Add_OfTheSameBindableTwice_HoldsItOnce()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        using var host = provider.GetRequiredService<ModulatorHost>();

        host.Add(blur.Radius);
        host.Add([blur.Radius]);

        Assert.Single(host.Bindables);
        Assert.Single(host.Floats);
    }

    [Fact]
    public void Add_OfAFloatAnIntegerAndABoolean_PutsEachInItsList()
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();
        var blur = (Blur)factory.Create(typeof(Blur));
        var visibility = (VisibilityModifier)factory.Create(typeof(VisibilityModifier));
        using var host = provider.GetRequiredService<ModulatorHost>();

        host.Add(blur.Radius, blur.Samples, visibility.Visible);

        Assert.Same(blur.Radius, Assert.Single(host.Floats));
        Assert.Same(blur.Samples, Assert.Single(host.Integers));
        Assert.Same(visibility.Visible, Assert.Single(host.Booleans));
    }

    [Fact]
    public void AddOutsidePins_OfAFloat_BindsItAndKeepsItOutOfFloats()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        using var host = provider.GetRequiredService<ModulatorHost>();

        host.AddOutsidePins([blur.Blend.Opacity]);
        host.Add(blur.Blend.Opacity);

        Assert.Same(blur.Blend.Opacity, Assert.Single(host.Bindables));
        Assert.Empty(host.Floats);
        Assert.NotNull(blur.Blend.Opacity.ModulatorLookup);
    }

    private sealed record BoundScene(Blur Blur, LFOModulator LFO, List<ModulatableValue<float>> Values, TransactionManager Transactions, UndoManager Undo, RecordingMessageSender Sender);

    // A Blur with an LFO that drives three values. The undo stack and the sender are empty.
    private static BoundScene ThreeBoundValues()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)blur.ModulatorManager.SelectedItem;
        var values = blur.Modulators.Floats.Take(3).ToList();
        foreach (var value in values)
            value.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs[0]));

        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        return new BoundScene(blur, lfo, values, provider.GetRequiredService<TransactionManager>(), undo, sender);
    }

    [Fact]
    public void RemoveItem_OfABoundModulator_IsOneStepAndOneMessage()
    {
        var scene = ThreeBoundValues();

        scene.Blur.ModulatorManager.Edits.RemoveItem(scene.LFO);

        Assert.Equal(1, scene.Undo.StepCount);
        Assert.IsType<MessageTransaction>(Assert.Single(scene.Sender.Outgoing));
        Assert.Equal(3, scene.Values.Count);
        Assert.All(scene.Values, value => Assert.Null(value.ModulatorID));
    }

    [Fact]
    public void Undo_OfARemovedModulator_BindsTheValuesAgain()
    {
        var scene = ThreeBoundValues();
        scene.Blur.ModulatorManager.Edits.RemoveItem(scene.LFO);
        scene.Sender.Outgoing.Clear();

        scene.Transactions.Undo();

        Assert.Equal(3, scene.Values.Count);
        Assert.All(scene.Values, value => Assert.Same(scene.LFO, value.BoundModulator));
        Assert.All(scene.Values, value => Assert.Equal(scene.LFO.Outputs[0].Name, value.BoundOutputName));
        Assert.Single(scene.Sender.Outgoing);

        scene.Transactions.Redo();

        Assert.All(scene.Values, value => Assert.Null(value.ModulatorID));
        Assert.Equal(2, scene.Sender.Outgoing.Count);
    }

    // Every filter, modifier and texture source.
    public static IEnumerable<object[]> ModulatableTypes() =>
        typeof(IModulatable).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IModulatable).IsAssignableFrom(t))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => new object[] { t });

    private static IControl Create(Type type) =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    private static int CountByType(ModulatorHost host) => host.Floats.Count + host.Integers.Count + host.Booleans.Count;

    // The values that a shader adds outside its pins: the Transform2D values, the Opacity of a filter and the four
    // transforms of TransformColorChannel.
    private static List<IModulatorBindable> OutsidePinsOf(IControl control)
    {
        var values = new List<IModulatorBindable>();
        if (control is TextureShaderBase shader)
            values.AddRange(shader.Transform2D.Bindables);
        if (control is TextureFilterBase filter)
            values.Add(filter.Blend.Opacity);
        if (control is TransformColorChannel channel)
            values.AddRange(new[] { channel.Transform0, channel.Transform1, channel.Transform2, channel.Transform3 }.SelectMany(transform => transform.Bindables));
        return values;
    }

    [Theory]
    [MemberData(nameof(ModulatableTypes))]
    public void Bindables_OfEveryModulatable_AreEachInAListByType(Type type)
    {
        var control = Create(type);
        var host = ((IModulatable)control).Modulators;

        Assert.Equal(host.Bindables.Count, CountByType(host) + OutsidePinsOf(control).Count);
    }

    [Theory]
    [MemberData(nameof(ModulatableTypes))]
    public void FromModel_ASecondTime_AddsNoValue(Type type)
    {
        var control = Create(type);
        var host = ((IModulatable)control).Modulators;
        var count = host.Bindables.Count;

        control.FromModel(control.ToModel());

        Assert.Equal(count, host.Bindables.Count);
        Assert.Equal(count, CountByType(host) + OutsidePinsOf(control).Count);
    }

    // The values that a modulator can move, with the parts of the vectors.
    private static IEnumerable<IModulatorBindable> ValuesOf(object owner)
    {
        foreach (var property in owner.GetType().GetProperties())
        {
            var value = property.GetValue(owner);
            switch (value)
            {
                case IModulatorBindable bindable: yield return bindable; break;
                case ModulatableVector2 or ModulatableVector3 or ModulatableVector4 or ModulatableInteger3:
                    foreach (var part in ValuesOf(value))
                        yield return part;
                    break;
            }
        }
    }

    [Theory]
    [MemberData(nameof(ModulatableTypes))]
    public void Bindables_OfEveryModulatable_HoldEveryValue(Type type)
    {
        var control = Create(type);

        var missing = ValuesOf(control).Except(((IModulatable)control).Modulators.Bindables).ToList();

        Assert.Empty(missing);
    }

    // The parts by name, not from Bindables of the vector. A value that is not a vector has none.
    private static IModulatorBindable[] PartsOf(object value)
    {
        switch (value)
        {
            case ModulatableVector2 vector: return [vector.X, vector.Y];
            case ModulatableVector3 vector: return [vector.X, vector.Y, vector.Z];
            case ModulatableVector4 vector: return [vector.X, vector.Y, vector.Z, vector.W];
            case ModulatableInteger3 vector: return [vector.X, vector.Y, vector.Z];
            default: return [];
        }
    }

    [Theory]
    [MemberData(nameof(ModulatableTypes))]
    public void Bindables_OfEveryModulatable_HoldThePartsOfEachVectorInOrder(Type type)
    {
        var control = Create(type);
        var bindables = ((IModulatable)control).Modulators.Bindables;

        foreach (var property in type.GetProperties())
        {
            var parts = PartsOf(property.GetValue(control));
            var listed = bindables.SkipWhile(value => value != parts.FirstOrDefault()).Take(parts.Length);

            Assert.True(parts.SequenceEqual(listed), $"{type.Name}.{property.Name}: a part is missing or not in the order X, Y, Z, W.");
        }
    }

    // The engine patch uses these names.
    [Theory]
    [InlineData(typeof(IModulatable), "Modulators", typeof(ModulatorHost))]
    [InlineData(typeof(ModulatorHost), "Floats", typeof(IReadOnlyList<ModulatableValue<float>>))]
    [InlineData(typeof(ModulatorHost), "Integers", typeof(IReadOnlyList<ModulatableValue<int>>))]
    [InlineData(typeof(ModulatorHost), "Booleans", typeof(IReadOnlyList<ModulatableValue<bool>>))]
    public void Property_OfThePatch_KeepsItsNameAndItsType(Type owner, string name, Type expected)
    {
        Assert.Equal(expected, owner.GetProperty(name)?.PropertyType);
    }
}
