// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using StackExchange.Redis;
using Xunit;

namespace CMiX.Core.Tests.Support
{
    // Connects once to the local server. When there is none, every test that needs it is skipped.
    public sealed class RedisFixture : IAsyncLifetime
    {
        public bool Available { get; private set; }
        public ConnectionMultiplexer Multiplexer { get; private set; }

        public async Task InitializeAsync()
        {
            var configuration = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                ConnectTimeout = 1000,
                ConnectRetry = 1,
                SyncTimeout = 1000
            };
            configuration.EndPoints.Add("127.0.0.1", 6379);

            try
            {
                var multiplexer = await ConnectionMultiplexer.ConnectAsync(configuration);
                await multiplexer.GetDatabase().PingAsync();
                Multiplexer = multiplexer;
                Available = true;
            }
            catch (Exception)
            {
                Available = false;
            }
        }

        public async Task DeleteKeysAsync(string prefix)
        {
            if (!Available)
                return;

            var database = Multiplexer.GetDatabase();
            var server = Multiplexer.GetServer(Multiplexer.GetEndPoints()[0]);

            await foreach (var key in server.KeysAsync(0, prefix + "*"))
                await database.KeyDeleteAsync(key);
        }

        public async Task<int> CountKeysAsync(string prefix)
        {
            if (!Available)
                return 0;

            var server = Multiplexer.GetServer(Multiplexer.GetEndPoints()[0]);
            var count = 0;

            await foreach (var key in server.KeysAsync(0, prefix + "*"))
                count++;

            return count;
        }

        public async Task DisposeAsync()
        {
            if (Multiplexer == null)
                return;

            await Multiplexer.CloseAsync();
            Multiplexer.Dispose();
        }
    }
}
