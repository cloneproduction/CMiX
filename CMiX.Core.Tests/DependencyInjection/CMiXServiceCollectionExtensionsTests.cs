using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Store;
using CMiX.Core.Rendering;
using CMiX.Core.Tempo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.DependencyInjection
{
    public class CMiXServiceCollectionExtensionsTests
    {
        private static IServiceProvider Build() => new ServiceCollection().AddCMiXCore().BuildServiceProvider();

        [Fact]
        public void GetRequiredService_OfSyncPeer_GivesOneInstance()
        {
            var provider = Build();

            var first = provider.GetRequiredService<SyncPeer>();
            var second = provider.GetRequiredService<SyncPeer>();

            Assert.NotNull(first);
            Assert.Same(first, second);
        }

        [Fact]
        public void SyncPeer_IsNotAWriter_BeforeAnyStartCall()
        {
            var peer = Build().GetRequiredService<SyncPeer>();

            Assert.False(peer.IsWriter);
        }

        [Fact]
        public void GetRequiredService_OfISyncTarget_GivesTheProjectSyncTarget()
        {
            var target = Build().GetRequiredService<ISyncTarget>();

            Assert.IsType<ProjectSyncTarget>(target);
        }

        [Fact]
        public async Task GetRequiredService_OfTheStoreFactory_CreatesARedisSyncStore()
        {
            var factory = Build().GetRequiredService<Func<SyncOptions, ISyncStore>>();
            var store = factory(SyncOptions.Defaults);

            Assert.IsType<RedisSyncStore>(store);

            await store.DisposeAsync();
        }

        [Fact]
        public void AddCMiXCore_OfACollection_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            Assert.Same(services, services.AddCMiXCore());
        }

        [Fact]
        public void AddCMiXCore_OfEveryType_RegistersItOnce()
        {
            var typesRegisteredTwice = new ServiceCollection().AddCMiXCore()
                .GroupBy(descriptor => descriptor.ServiceType)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key.Name);

            Assert.Empty(typesRegisteredTwice);
        }

        [Fact]
        public void BuildServiceProvider_WithValidation_FindsEveryConstructorParameter()
        {
            var services = new ServiceCollection().AddCMiXCore();
            var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

            Assert.Null(Record.Exception(() => services.BuildServiceProvider(options)));
        }

        [Theory]
        [InlineData(typeof(Project))]
        [InlineData(typeof(MasterBeat))]
        [InlineData(typeof(OutputMappingManager))]
        [InlineData(typeof(AssetManager))]
        public void GetRequiredService_OfASingletonControl_GivesOneInstance(Type type)
        {
            var provider = Build();

            Assert.Same(provider.GetRequiredService(type), provider.GetRequiredService(type));
        }
    }
}
