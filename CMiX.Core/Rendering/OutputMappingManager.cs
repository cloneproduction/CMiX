// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Persistence;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering;

// Nine fixed output mappings, one per channel Texcoord0 to Texcoord8. A tenth channel gives a SharpDX exception.
public partial class OutputMappingManager : ObservableObject, IControl, IHasParts
{
    public const int SlotCount = 9; 

    public OutputMappingManager(ControlFactory controlFactory)
    {

        var items = new List<OutputMapping>(SlotCount);
        for (int i = 0; i < SlotCount; i++)
            items.Add((OutputMapping)controlFactory.Create(SlotModel(i)));
        Items = items;

        SelectedItem = Items[0];
    }

    // Gives every slot the values of a new project. The slot instances stay the same.
    public void Reset()
    {
        for (int i = 0; i < SlotCount; i++)
            Items[i].FromModel(SlotModel(i));
        SelectedItem = Items[0];
    }

    // The name of a new slot. The index starts at 0: index 0 gives Output 1.
    public static string DefaultNameOf(int index) => $"Output {index + 1}";

    // The model of a new slot.
    private static OutputMappingModel SlotModel(int i) => new()
    {
        Name = new(DefaultNameOf(i)),
        TexcoordSemantic = new((TexcoordSemantic)i)
    };

    public Guid ID { get; set; } = Guid.NewGuid();
    public IReadOnlyList<OutputMapping> Items { get; }

    IEnumerable<ControlPart> IHasParts.Parts => Items.Select((slot, i) => new ControlPart($"{nameof(Items)}.{i + 1}", slot));

    // The slot that the editor panel shows. It is local: no message, no undo step.
    [ObservableProperty]
    private OutputMapping selectedItem;

    public IControlModel ToModel() => new OutputMappingManagerModel
    {
        Items = Items.Select(m => (OutputMappingModel)m.ToModel()).ToList()
    };

    public void FromModel(IControlModel model)
    {
        var m = (OutputMappingManagerModel)model;
        for (int i = 0; i < Items.Count && i < m.Items.Count; i++)
            Items[i].FromModel(m.Items[i]);
    }
}
