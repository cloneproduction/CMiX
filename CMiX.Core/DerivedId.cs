// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Security.Cryptography;
using System.Text;

namespace CMiX.Core
{
    // Gives a part the ID that comes from the ID of its owner and the name of the part.
    // It is the same in each peer and after each load, so no file saves it.
    public static class DerivedId
    {
        public static Guid Of(Guid owner, string name)
        {
            var bytes = owner.ToByteArray().Concat(Encoding.UTF8.GetBytes(name)).ToArray();
            return new Guid(SHA256.HashData(bytes)[..16]);
        }
    }
}
