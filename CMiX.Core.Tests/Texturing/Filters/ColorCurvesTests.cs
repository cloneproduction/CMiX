// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Texturing.Filters
{
    public class ColorCurvesTests
    {
        private static readonly Curve Changed = Curve.Flat(0.5f);

        private static ColorCurves Create(IServiceProvider provider) =>
            (ColorCurves)provider.GetRequiredService<ControlFactory>().Create(typeof(ColorCurves));

        [Fact]
        public void SelectedCurve_OfANewFilter_IsMaster()
        {
            var filter = Create(TestServiceProviderFactory.Create());

            Assert.Equal(ColorCurvesChannel.Master, filter.Channel);
            Assert.Same(filter.Master, filter.SelectedCurve);
        }

        [Theory]
        [InlineData(ColorCurvesChannel.Master)]
        [InlineData(ColorCurvesChannel.Red)]
        [InlineData(ColorCurvesChannel.Green)]
        [InlineData(ColorCurvesChannel.Blue)]
        [InlineData(ColorCurvesChannel.Alpha)]
        public void SelectedCurve_AfterAChangeOfChannel_IsTheCurveOfThatChannel(ColorCurvesChannel channel)
        {
            var filter = Create(TestServiceProviderFactory.Create());

            filter.Channel = channel;

            Assert.Same(filter.CurveOf(channel), filter.SelectedCurve);
            Assert.Equal(channel.ToString(), filter.SelectedCurve.Label);
        }

        [Fact]
        public void Channel_Change_NotifiesSelectedCurve()
        {
            var filter = Create(TestServiceProviderFactory.Create());
            var changed = new List<string>();
            ((INotifyPropertyChanged)filter).PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            filter.Channel = ColorCurvesChannel.Blue;

            Assert.Contains(nameof(ColorCurves.SelectedCurve), changed);
        }

        [Fact]
        public void Channel_Change_MakesNoUndoStepAndNoMessage()
        {
            var provider = TestServiceProviderFactory.Create();
            var filter = Create(provider);
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();
            var sender = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(sender);

            filter.Channel = ColorCurvesChannel.Red;

            Assert.Equal(0, undo.StepCount);
            Assert.Empty(sender.Outgoing);
        }

        [Fact]
        public void ResetAllCommand_AfterAChangeOfEveryCurve_ResetsTheFiveInOneUndoStep()
        {
            var provider = TestServiceProviderFactory.Create();
            var filter = Create(provider);
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            var curves = new[] { filter.Master, filter.Red, filter.Green, filter.Blue, filter.Alpha };
            foreach (var curve in curves)
                curve.Value = Changed;
            var undo = provider.GetRequiredService<UndoManager>();
            undo.Clear();

            filter.ResetAllCommand.Execute(null);

            Assert.Equal(1, undo.StepCount);
            Assert.All(curves, curve => Assert.Equal(Curve.Identity(), curve.Value));

            undo.Undo();

            Assert.All(curves, curve => Assert.Equal(Changed, curve.Value));
        }

        [Fact]
        public void ValueWalker_OfColorCurves_FindsEachCurveOnceAndNotSelectedCurve()
        {
            var filter = Create(TestServiceProviderFactory.Create());

            var paths = ValueWalker.Collect(filter).Keys.ToList();

            Assert.DoesNotContain(paths, path => path.Contains(nameof(ColorCurves.SelectedCurve)));
            foreach (var name in new[] { "Master", "Red", "Green", "Blue", "Alpha" })
                Assert.Single(paths, path => path == $"{nameof(ColorCurves)}.{name}");
        }
    }
}
