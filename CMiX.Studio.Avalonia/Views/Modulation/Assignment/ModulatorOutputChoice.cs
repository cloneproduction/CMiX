// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// One entry of the modulator assign menu.
public sealed class ModulatorOutputChoice
{
    // The context of the name of an output in the table of the texts.
    public const string OutputContext = "ModulatorOutput|";

    private const string ModulatorSuffix = " Modulator";

    private ModulatorOutputChoice(string label, bool isAssigned, ICommand? command, ModulatorOutputSelection? selection)
    {
        Label = label;
        IsAssigned = isAssigned;
        Command = command;
        Selection = selection;
    }

    public string Label { get; }
    public bool IsAssigned { get; }
    public ICommand? Command { get; }
    public ModulatorOutputSelection? Selection { get; }

    public static ModulatorOutputChoice For(ModulatorOutputSelection selection, IModulatorBindable? bindable)
    {
        var isAssigned = bindable is not null
            && Equals(selection.Modulator, bindable.BoundModulator)
            && selection.Output?.Name == bindable.BoundOutputName;
        var command = bindable is null ? null : new RelayCommand(() => bindable.SetModulatorCommand.Execute(selection));
        return new ModulatorOutputChoice(LabelOf(selection), isAssigned, command, selection);
    }

    public static ModulatorOutputChoice Unassign(IModulatorBindable? bindable) =>
        new(UiText.Of("Unassign"), false,
            new RelayCommand(() => bindable?.SetModulatorCommand.Execute(null), () => bindable?.BoundModulator is not null),
            null);

    // The menu shows its title itself (see PopupTitle in ButtonModulatorAssign.axaml).
    public static IReadOnlyList<ModulatorOutputChoice> Build(IEnumerable<ModulatorOutputSelection> selections, IModulatorBindable? bindable)
    {
        var choices = selections.Select(selection => For(selection, bindable)).ToList();
        choices.Add(Unassign(bindable));
        return choices;
    }

    // No bindable context means show every output.
    public static IReadOnlyList<ModulatorOutputChoice> ForBindable(IEnumerable<IControl> items, IModulatorBindable? bindable)
    {
        var selections = items.OfType<IModulator>().SelectMany(modulator => modulator.Outputs
            .Where(output => bindable?.CanBind(output) ?? true)
            .Select(output => new ModulatorOutputSelection(modulator, output)));
        return Build(selections, bindable);
    }

    private static string LabelOf(ModulatorOutputSelection selection) => LabelOf(selection.Modulator, selection.Output);

    // "Random Modulator" with the output "Value" gives "Random Value". The tooltip of the assign button uses it too.
    public static string LabelOf(IModulator? modulator, IModulatorOutput? output) => $"{NameOf(modulator)} {NameOf(output)}";

    private static string? NameOf(IModulator? modulator)
    {
        var name = modulator?.Name?.Value;
        if (modulator is null || name is null)
            return null;

        if (name == TypeDisplayName.DefaultNameOf(modulator.GetType()))
            return AddableTypes.ShownLabelOf(modulator.GetType());

        if (name.EndsWith(ModulatorSuffix, StringComparison.Ordinal))
            return name[..^ModulatorSuffix.Length];

        return ItemNames.Of(name, modulator);
    }

    // The project saves the name of the output, so only the label is translated. The user types the address of a Redis output.
    private static string? NameOf(IModulatorOutput? output)
    {
        if (output is null)
            return null;

        if (output is IAddressedOutput addressed && addressed.Address != output.Name)
            return addressed.Address;

        return UiText.Of(OutputContext + output.Name);
    }
}
