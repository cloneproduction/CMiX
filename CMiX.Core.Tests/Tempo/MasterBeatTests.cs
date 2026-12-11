// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Tempo
{
    public class MasterBeatTests
    {
        private readonly FakeTimeProvider time = new();
        private readonly RecordingMessageSender sender = new();
        private readonly MasterBeat masterBeat;
        private readonly UndoManager undoManager;

        public MasterBeatTests()
        {
            var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(time));
            masterBeat = provider.GetRequiredService<MasterBeat>();
            undoManager = provider.GetRequiredService<UndoManager>();
            provider.GetRequiredService<ControlMessenger>().Register(sender);
        }

        [Fact]
        public void Multiply_OfTheMasterBeat_IsOneStepAndOneMessage()
        {
            masterBeat.Multiply();

            Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
            Assert.Equal(3, sender.Sent.Count);
            Assert.Equal(1, undoManager.StepCount);
        }

        [Fact]
        public void Multiply_TwiceInsideTheWindow_IsOneStepAndTwoMessages()
        {
            var period = masterBeat.Period.Value;

            masterBeat.Multiply();
            masterBeat.Multiply();

            Assert.Equal(2, sender.Outgoing.Count);
            Assert.Equal(1, undoManager.StepCount);
            undoManager.Undo();
            Assert.Equal(period, masterBeat.Period.Value);
        }

        [Fact]
        public void Multiply_TwiceOutsideTheWindow_IsTwoSteps()
        {
            masterBeat.Multiply();
            time.Now += time.TimestampFrequency / 2;
            masterBeat.Multiply();

            Assert.Equal(2, undoManager.StepCount);
        }
    }
}
