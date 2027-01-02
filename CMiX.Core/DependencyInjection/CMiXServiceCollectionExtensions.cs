// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Engine.Lists;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Networking;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Presets;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Core.Tempo;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace CMiX.Core.DependencyInjection;

public static class CMiXServiceCollectionExtensions
{
    // Registers the services that every host needs: Studio, engine and Console.
    public static IServiceCollection AddCMiXCore(this IServiceCollection services)
    {
        services.AddSingleton<ChangeOrigins>();
        services.AddSingleton<UndoManager>();
        services.AddSingleton<TransactionManager>();
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton<Project>();
        services.AddSingleton<MasterBeat>();
        services.AddSingleton<OutputMappingManager>();
        services.AddSingleton<AssetManager>();
        services.AddSingleton<RedisAddressRegistry>();

        services.AddSingleton<ControlRegistry>();
        services.AddSingleton<ControlFactory>();
        services.AddSingleton<PrefabNames>();
        services.AddSingleton<FactoryPresets>();
        services.AddSingleton<PresetApplier>();
        services.AddSingleton<ControlMessenger>();
        services.AddSingleton<ControlRepository>();
        services.AddSingleton<VisibilityProcessor>();
        services.AddSingleton<PathDropRules>();
        services.AddSingleton<UpdateOrderProcessor>();
        services.AddSingleton<VisibleItemsProcessor>();
        services.AddSingleton<TextureListProcessor>();
        services.AddSingleton<RenderListProcessor>();
        services.AddSingleton<RenderStepWatcher>();
        services.AddSingleton<StackStepWriter>();
        services.AddSingleton<PreviewStepWriter>();
        services.AddSingleton<RenderStepProcessor>();
        services.AddSingleton<OutputRules>();
        services.AddSingleton<StackRules>();
        services.AddSingleton<AssetListProcessor>();
        services.AddSingleton<AssetRepository>();
        services.AddTransient<ManagerData>();
        services.AddTransient<CollectionManager>();
        services.AddTransient<ModulatorHost>();
        services.AddTransient<PartFactory>();
        services.AddSingleton<ListEditsFactory>(sp => (list, items) =>
            new ListEdits(list, items, sp.GetRequiredService<ItemListFactory>(), sp.GetRequiredService<ControlFactory>(),
                          sp.GetRequiredService<PrefabNames>(), sp.GetRequiredService<ChangeOrigins>()));
        services.AddSingleton<ItemListFactory>(sp => collection =>
            new CollectionSync(collection, sp.GetRequiredService<ControlMessenger>()));
        services.AddTransient<IValueSync, ValueSync>();
        services.AddSingleton<ValueSyncFactory>(sp => () => sp.GetRequiredService<IValueSync>());

        services.AddSingleton<ISyncTarget, ProjectSyncTarget>();
        services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => options => new RedisSyncStore(options));
        services.AddSingleton<SyncPeer>();
        services.AddSingleton<ILatestMessages, RedisLatestMessages>();
        services.AddSingleton<EngineMessages>();
        services.AddSingleton<EngineMessageReader>();
        services.AddSingleton<ModulatorPlayheadReader>();
        services.AddSingleton<ModulatorOutputReader>();

        // The scan is last, so it skips each type that has a registration above.
        services.Scan(selector => selector
                .FromAssemblies(typeof(IControl).Assembly, typeof(Project).Assembly)
                .AddClasses(classes => classes.AssignableTo<IControl>())
                .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                .AsSelf()
                .WithTransientLifetime()
            );

        return services;
    }
}
