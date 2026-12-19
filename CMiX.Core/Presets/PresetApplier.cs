// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Texturing;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Presets;

// Applies a preset to a live shader and gives a shader its preset name.
public sealed class PresetApplier
{
    private readonly TransactionManager _transactions;
    private readonly UndoManager _undoManager;

    public PresetApplier(TransactionManager transactions, UndoManager undoManager)
    {
        _transactions = transactions;
        _undoManager = undoManager;
    }

    // Changes the live shader to the preset as one undo step. The shader keeps its instance, its IDs, its name, its modulators and its textures.
    public void ApplyPreset(TextureShaderBase item, Preset preset)
    {
        var model = ControlCloner.CloneForLive(preset.Model, item.ToModel());
        using (_transactions.Begin())
        {
            // The name goes after the values, so a peer compares the preset with the new values.
            item.ApplyFrom(model);
            item.PresetName.Value = preset.Name;
        }
    }

    // Gives the shader a preset name with no undo step: its values are the values of the preset already.
    public void SetPresetName(TextureShaderBase item, string name)
    {
        using (_undoManager.Suspend())
            item.PresetName.Value = name;
    }
}
