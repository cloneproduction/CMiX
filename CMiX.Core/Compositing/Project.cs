// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Undo;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public class Project : Item, IHasParts
    {
        public Project(PrefabManager compositionManager,
                       MasterBeat masterBeat,
                       OutputMappingManager outputMappingManager,
                       RedisAddressRegistry redisAddressRegistry,
                       ControlRepository controlRepository,
                       GenericValue<string> name,
                       GenericValue<bool> hidden,
                       GenericValue<bool> solo)
        {
            TakeValues(name, hidden, solo);
            CompositionManager = compositionManager;
            MasterBeat = masterBeat;
            OutputMappingManager = outputMappingManager;
            RedisAddressRegistry = redisAddressRegistry;

            ID = ManagerIDs.Project;

            // The Studio and the engine each make a project at startup, so both must compute the same IDs.
            ItemIds.Assign(this);

            compositionManager.Activate();
            controlRepository.AddRoot(this);
        }

        public PrefabManager CompositionManager { get; set; }
        public MasterBeat MasterBeat { get; set; }
        public OutputMappingManager OutputMappingManager { get; set; }
        public RedisAddressRegistry RedisAddressRegistry { get; set; }

        public override IControlModel ToModel() => new ProjectModel
        {
            ID = ID,
            Name = (GenericValueModel<string>)Name.ToModel(),
            Hidden = (GenericValueModel<bool>)Hidden.ToModel(),
            Solo = (GenericValueModel<bool>)Solo.ToModel(),
            CompositionManager = (PrefabManagerModel)CompositionManager.ToModel(),
            MasterBeat = (MasterBeatModel)MasterBeat.ToModel(),
            OutputMappingManager = (OutputMappingManagerModel)OutputMappingManager.ToModel(),
            RedisAddressManager = (PrefabManagerModel)RedisAddressRegistry.AddressManager.ToModel()
        };

        public override void FromModel(IControlModel model)
        {
            var m = (ProjectModel)model;
            Name.FromModel(m.Name);
            Hidden.FromModel(m.Hidden);
            Solo.FromModel(m.Solo);
            MasterBeat.FromModel(m.MasterBeat);
            OutputMappingManager.FromModel(m.OutputMappingManager);

            // A Redis modulator selects an address, so the addresses come before the compositions.
            LoadAddresses(m.RedisAddressManager);
            CompositionManager.LoadFrom(m.CompositionManager);
        }

        // Gives the output mappings, the Redis addresses, the name, the hidden state and the solo the values of a new project. The master
        // beat keeps its tempo.
        public void Reset()
        {
            OutputMappingManager.Reset();
            RedisAddressRegistry.AddressManager.ClearItems();
            Name.Value = null;
            Hidden.Value = false;
            Solo.Value = false;
        }

        private void LoadAddresses(PrefabManagerModel model)
        {
            if (model != null)
                RedisAddressRegistry.AddressManager.LoadFrom(model);
        }

        IEnumerable<ControlPart> IHasParts.Parts =>
            new[] { new ControlPart(nameof(ProjectModel.RedisAddressManager), RedisAddressRegistry.AddressManager) };

        // True while a snapshot is applied: a file that opens or a project that a peer sends. A view can tell loaded items from new ones.
        public bool IsLoading { get; private set; }

        // FromModel only adds items, so clear first to make this a real replacement.
        public void ApplySnapshot(ProjectModel model)
        {
            IsLoading = true;
            try
            {
                CompositionManager.ClearItems();
                RedisAddressRegistry.AddressManager.ClearItems();
                FromModel(model);
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
