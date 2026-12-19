// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization;
using CMiX.Foundation;

namespace CMiX.Core.Persistence;

public class ControlModelJsonConverter : JsonConverter<IControlModel>
{
    private const string TypeKey = "$type";

    // Maps the full name of each model type to the type.
    private static readonly Dictionary<string, Type> TypeMap =
        AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => { try { return a.GetTypes(); } catch { return []; } })
            .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IControlModel).IsAssignableFrom(t))
            .ToDictionary(t => t.FullName!, t => t);

    // $type is the full name of the model type. Add a line here when a model type gets a new name.
    internal static readonly Dictionary<string, string> LegacyTypeNames = new()
    {
        ["CMiX.Core.Modulation.GridModel"] = "CMiX.Core.Modulation.Modifiers.GridModifierModel",
        ["CMiX.Core.Modulation.CircularSpreadModel"] = "CMiX.Core.Modulation.Modifiers.CircularSpreadModifierModel",
        ["CMiX.Core.Modulation.LinearXYZModel"] = "CMiX.Core.Modulation.Modifiers.LinearModifierModel",
        ["CMiX.Core.Modulation.Modifiers.LinearXYZModifierModel"] = "CMiX.Core.Modulation.Modifiers.LinearModifierModel",
        ["CMiX.Core.Transformation.Modifiers.TransformSRTModel"] = "CMiX.Core.Modulation.Modifiers.TransformSRTModifierModel",
        ["CMiX.Core.Colors.Modifiers.ColorPaletteModel"] = "CMiX.Core.Modulation.Modifiers.ColorPaletteModifierModel",
        ["CMiX.Core.Transformation.BillboardModel"] = "CMiX.Core.Modulation.Modifiers.BillboardModifierModel",
        ["CMiX.Core.Text.Modifiers.SplitModel"] = "CMiX.Core.Modulation.Modifiers.SplitModifierModel",
        ["CMiX.Core.Modulation.Modulators.RedisAddressModulatorModel"] = "CMiX.Core.Modulation.Modulators.RedisFloatModulatorModel",
        ["CMiX.Core.Texturing.Filters.HSCBModel"] = "CMiX.Core.Texturing.Filters.ColorGradingModel",
        ["CMiX.Core.Texturing.Filters.HalftoneModel"] = "CMiX.Core.Texturing.Filters.MosaicModel",
        ["CMiX.Core.Texturing.Filters.PixelateModel"] = "CMiX.Core.Texturing.Filters.MosaicModel",
        ["CMiX.Core.Texturing.Filters.TriColorModel"] = "CMiX.Core.Texturing.Filters.GradientMapModel",
        ["CMiX.Core.Animations.RedisAddressModel"] = "CMiX.Core.Modulation.RedisAddressModel",
        ["CMiX.Core.Colors.Modifiers.ColorPaletteModifierModel"] = "CMiX.Core.Modulation.Modifiers.ColorPaletteModifierModel",
        ["CMiX.Core.Text.Modifiers.SplitModifierModel"] = "CMiX.Core.Modulation.Modifiers.SplitModifierModel",
        ["CMiX.Core.Transformation.BillboardModifierModel"] = "CMiX.Core.Modulation.Modifiers.BillboardModifierModel",
        ["CMiX.Core.Transformation.TransformSRTModifierModel"] = "CMiX.Core.Modulation.Modifiers.TransformSRTModifierModel",
        ["CMiX.Core.Animations.EasingModel"] = "CMiX.Core.Tempo.EasingModel",
        ["CMiX.Core.Animations.MasterBeatModel"] = "CMiX.Core.Tempo.MasterBeatModel",
        ["CMiX.Core.Animations.QuantizeModel"] = "CMiX.Core.Tempo.QuantizeModel",
        ["CMiX.Core.Compositing.ColorModel"] = "CMiX.Core.Colors.ColorModel",
        ["CMiX.Core.Compositing.EntityModel"] = "CMiX.Core.Entities.EntityModel",
        ["CMiX.Core.Compositing.TextEntityModel"] = "CMiX.Core.Entities.TextEntityModel",
        ["CMiX.Core.Compositing.FullscreenQuadModel"] = "CMiX.Core.Entities.FullscreenQuadModel",
        ["CMiX.Core.Modifiers.ModifierModeSelectorModel"] = "CMiX.Core.Modulation.Modifiers.ModifierModeSelectorModel",
        ["CMiX.Core.Modulation.Modulators.BeatLFOModulatorModel"] = "CMiX.Core.Modulation.Modulators.LFOModulatorModel",
        ["CMiX.Core.Modulation.Modulators.BeatRandomModulatorModel"] = "CMiX.Core.Modulation.Modulators.RandomModulatorModel",
        ["CMiX.Core.Modulation.Modulators.BeatStepModulatorModel"] = "CMiX.Core.Modulation.Modulators.StepModulatorModel",
        ["CMiX.Core.BaseControls.AssetSelectorModel"] = "CMiX.Core.Assets.AssetSelectorModel",
        ["CMiX.Core.BaseControls.ButtonModel"] = "CMiX.Foundation.BaseControls.ButtonModel",
        ["CMiX.Core.BaseControls.DirectionXYZModel"] = "CMiX.Foundation.BaseControls.DirectionXYZModel",
        ["CMiX.Core.BaseControls.FloatRangeModel"] = "CMiX.Foundation.BaseControls.FloatRangeModel",
        ["CMiX.Core.BaseControls.GenericValueModel`1"] = "CMiX.Foundation.BaseControls.GenericValueModel`1",
        ["CMiX.Core.BaseControls.Integer2Model"] = "CMiX.Foundation.BaseControls.Integer2Model",
        ["CMiX.Core.BaseControls.Vector2Model"] = "CMiX.Foundation.BaseControls.Vector2Model",
        ["CMiX.Core.BaseControls.Vector3Model"] = "CMiX.Foundation.BaseControls.Vector3Model",
    };

    public override IControlModel Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (!root.TryGetProperty(TypeKey, out var typeProp))
            throw new JsonException($"Missing {TypeKey} discriminator");

        var typeName = typeProp.GetString()!;
        if (LegacyTypeNames.TryGetValue(typeName, out var currentTypeName))
            typeName = currentTypeName;

        if (!TypeMap.TryGetValue(typeName, out var concreteType))
            throw new JsonException($"Unknown type: {typeName}");

        return (IControlModel)JsonSerializer.Deserialize(LegacyProperties.Upgrade(root), concreteType, options)!;
    }

    public override void Write(Utf8JsonWriter writer, IControlModel value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString(TypeKey, value.GetType().FullName);

        // Write all properties of the concrete type
        var json = JsonSerializer.Serialize(value, value.GetType(), options);
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
            prop.WriteTo(writer);

        writer.WriteEndObject();
    }
}
