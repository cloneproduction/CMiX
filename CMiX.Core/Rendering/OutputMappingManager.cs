// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    // Nine fixed output mappings, one per channel Texcoord0 to Texcoord8. Texcoord9 gives a SharpDX exception.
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

        // The model of a new slot.
        private static OutputMappingModel SlotModel(int i) => new()
        {
            Name = new($"Output {i + 1}"),
            TexcoordSemantic = new((TexcoordSemantic)i)
        };

        public Guid ID { get; set; } = Guid.NewGuid();
        public IReadOnlyList<OutputMapping> Items { get; }

        IEnumerable<ControlPart> IHasParts.Parts => Items.Select((slot, i) => new ControlPart($"{nameof(Items)}.{i + 1}", slot));

        public OutputMapping GetByID(Guid id) => Items.FirstOrDefault(m => m.ID == id);

        // The slot that the editor panel shows. It is local: no message, no undo step.
        [ObservableProperty]
        private OutputMapping selectedItem;

        public IControlModel ToModel() => new OutputMappingManagerModel
        {
            ID = ID,
            Items = Items.Select(m => (OutputMappingModel)m.ToModel()).ToList()
        };

        public void FromModel(IControlModel model)
        {
            var m = (OutputMappingManagerModel)model;
            ID = m.ID;
            for (int i = 0; i < Items.Count && i < m.Items.Count; i++)
                Items[i].FromModel(m.Items[i]);
        }
    }
}
