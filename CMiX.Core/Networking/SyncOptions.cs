// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Credentials;

namespace CMiX.Core.Networking
{
    // Connection and identity settings for one peer.
    public record SyncOptions(string Ip, int Port, int Database, string User, string Password, string KeyPrefix, string PeerName, string Role)
    {
        public static readonly SyncOptions Defaults = new("127.0.0.1", 6379, 0, "default", "", "cmix:default", "", "");

        // Fills the empty values with the defaults. An empty peer name becomes the machine name. Password and Role stay.
        public SyncOptions WithFallbacks() => new(
            string.IsNullOrEmpty(Ip) ? Defaults.Ip : Ip,
            Port <= 0 ? Defaults.Port : Port,
            Database,
            string.IsNullOrEmpty(User) ? Defaults.User : User,
            Password ?? Defaults.Password,
            string.IsNullOrEmpty(KeyPrefix) ? Defaults.KeyPrefix : KeyPrefix,
            string.IsNullOrEmpty(PeerName) ? Environment.MachineName : PeerName,
            Role ?? Defaults.Role);

        // Takes the user and the password from the named credential. Without one, the given values stay.
        public ResolvedSyncOptions WithCredential(string credentialName, ICredentialStore store, string givenSource)
        {
            if (string.IsNullOrEmpty(credentialName))
                return new ResolvedSyncOptions(this, $"from {givenSource}");

            if (store.TryRead(credentialName, out var user, out var password))
                return new ResolvedSyncOptions((this with { User = user, Password = password }).WithFallbacks(), $"from credential {credentialName}");

            return new ResolvedSyncOptions(this, $"from {givenSource}, credential {credentialName} not found");
        }

        // The vvvv patch calls this as a node. Keep the parameter list stable.
        public static SyncOptions Create(string ip, int port, int database, string user, string password, string keyPrefix, string peerName)
            => new SyncOptions(ip, port, database, user, password, keyPrefix, peerName, "engine").WithFallbacks();
    }
}
