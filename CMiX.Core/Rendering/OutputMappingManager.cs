// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    // Nine fixed output mappings, one per channel Texcoord0 to Texcoord8. Texcoord9 gives a SharpDX exception.
    public partial class OutputMappingManager : ObservableObject, IControl
    {
        public const int SlotCount = 9; 

        public OutputMappingManager(ControlFactory controlFactory)
        {
            ID = ManagerIDs.OutputMappingManager;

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
        private static OutputMappingModel SlotModel(int i) => WithFixedIds(new OutputMappingModel
        {
            Name = new($"Output {i + 1}"),
            TexcoordSemantic = new((TexcoordSemantic)i)
        }, i);

        // Returns the model with the fixed ids of slot i.
        private static OutputMappingModel WithFixedIds(OutputMappingModel model, int i)
        {
            var ids = ManagerIDs.OutputMappingSlotFields[i];
            return model with
            {
                ID = ManagerIDs.OutputMappingSlots[i],
                Name = model.Name with { ID = ids.Name },
                Resolution = new Integer2Model
                {
                    ID = ids.Resolution,
                    X = model.Resolution.X with { ID = ids.ResolutionX },
                    Y = model.Resolution.Y with { ID = ids.ResolutionY }
                },
                TexcoordSemantic = model.TexcoordSemantic with { ID = ids.TexcoordSemantic }
            };
        }

        // The id stays fixed. Both sides create this manager at startup.
        public Guid ID { get; set; } = ManagerIDs.OutputMappingManager;
        public IReadOnlyList<OutputMapping> Items { get; }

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
            // The ID of the manager stays fixed. A saved file does not change it.
            var m = (OutputMappingManagerModel)model;
            for (int i = 0; i < Items.Count && i < m.Items.Count; i++)
                Items[i].FromModel(WithFixedIds(m.Items[i], i));
        }
    }
}
