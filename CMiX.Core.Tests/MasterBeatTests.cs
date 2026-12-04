// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class MasterBeatTests
    {
        [Fact]
        public void FromModel_OtherIds_KeepsTheFixedIds()
        {
            var beat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();
            var model = new MasterBeatModel { Period = new GenericValueModel<float>(500f) };

            beat.FromModel(model);

            Assert.Equal(500f, beat.Period.Value);
            Assert.Equal(ManagerIDs.MasterBeat, beat.ID);
            Assert.Equal(ManagerIDs.Index, beat.Index.ID);
            Assert.Equal(ManagerIDs.Period, beat.Period.ID);
            Assert.Equal(ManagerIDs.BeatIndex, beat.BeatIndex.ID);
            Assert.Equal(ManagerIDs.Pause, beat.Pause.ID);
            Assert.Equal(ManagerIDs.Resync, beat.Resync.ID);
        }
    }
}
