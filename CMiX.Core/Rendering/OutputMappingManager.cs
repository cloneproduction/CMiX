// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    // A fixed set of exactly 9 output mappings, one per TexcoordSemantic channel (Texcoord0-8).
    // In theory Texcoord9 should also work but does not for some reason, selecting it resulted in a SharpDX exception.
    // Unlike PrefabManager/CollectionManager the slot count never changes: nothing adds or removes
    // an item, so this class carries none of their add/remove messaging or undo plumbing. Each
    // slot's own fields (Name, Resolution, TexcoordSemantic) are GenericValue<T> and already
    // sync themselves over the network and through undo individually.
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

        // Fixed, like ManagerIDs.Project/CompositionManager/etc.: this manager and its 10 slots
        // are created directly at startup on both the .NET and vvvv sides rather than announced
        // through MessageAddItem, so the ID must stay the well-known constant regardless of what a
        // loaded (possibly older) project file says.
        public Guid ID { get; set; } = ManagerIDs.OutputMappingManager;
        public IReadOnlyList<OutputMapping> Items { get; }

        public OutputMapping GetByID(Guid id) => Items.FirstOrDefault(m => m.ID == id);

        // Which slot the project-level editor panel currently shows. Local-only navigation state,
        // not networked or undoable, matching ManagerData.SelectedIndex.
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
