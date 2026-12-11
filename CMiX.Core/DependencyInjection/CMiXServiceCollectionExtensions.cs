// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Store;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Processors;
using CMiX.Core.Rendering;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace CMiX.Core.DependencyInjection
{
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
            services.AddSingleton<FactoryPresets>();
            services.AddSingleton<ControlMessenger>();
            services.AddSingleton<ControlRepository>();
            services.AddSingleton<VisibilityProcessor>();
            services.AddSingleton<SoloRules>();
            services.AddSingleton<PathDropRules>();
            services.AddSingleton<UpdateOrderProcessor>();
            services.AddSingleton<VisibleItemsProcessor>();
            services.AddSingleton<TextureListProcessor>();
            services.AddSingleton<RenderListProcessor>();
            services.AddSingleton<AssetListProcessor>();
            services.AddSingleton<AssetRepository>();
            services.AddSingleton<ListMessageApplier>();
            services.AddTransient<ManagerData>();
            services.AddTransient<CollectionManager>();
            services.AddTransient<ModulatorHost>();
            services.AddTransient<PartFactory>();
            services.AddSingleton<ItemListFactory>(sp => collection =>
                new CollectionSync(collection, sp.GetRequiredService<ControlMessenger>()));
            services.AddTransient<IValueSync, ValueSync>();
            services.AddSingleton<ValueSyncFactory>(sp => () => sp.GetRequiredService<IValueSync>());

            services.AddSingleton<ISyncTarget, ProjectSyncTarget>();
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => options => new RedisSyncStore(options));
            services.AddSingleton<SyncPeer>();

            // The scan is last, so it skips each type that has a registration above.
            services.Scan(selector => selector
                    .FromAssemblyOf<IControl>()
                    .AddClasses(classes => classes.AssignableTo<IControl>())
                    .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                    .AsSelf()
                    .WithTransientLifetime()
                );

            return services;
        }
    }
}
