// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.ViewModels.Texturing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    public class RampViewModelTests
    {
        private static GenericValue<Ramp> CreateActiveRamp(IServiceProvider provider)
        {
            var value = provider.GetRequiredService<GenericValue<Ramp>>();
            value.Value = Ramp.Default();
            value.SetDefaults();
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            return value;
        }

        private static float[] Positions(Ramp ramp) => ramp.Stops.Select(stop => stop.Position).ToArray();

        private static float[] EditorPositions(RampViewModel ramp) => ramp.Editor.Stops.Select(stop => stop.Position).ToArray();

        [AvaloniaFact]
        public void Create_FromAValue_ShowsItsStopsInTheEditor()
        {
            var value = CreateActiveRamp(TestServiceProviderFactory.Create());
            value.Value = new Ramp(new[] { new RampStop(0f, "#FF000000"), new RampStop(0.3f, "#FFFF0000"), new RampStop(1f, "#FFFFFFFF") });

            using var ramp = new RampViewModel(value);

            Assert.Equal(new[] { 0f, 0.3f, 1f }, EditorPositions(ramp));
            Assert.Equal("#FFFF0000", ramp.Editor.Stops[1].Color);
        }

        [AvaloniaFact]
        public void Add_InTheEditor_WritesANewRampWithThreeStops()
        {
            var value = CreateActiveRamp(TestServiceProviderFactory.Create());
            using var ramp = new RampViewModel(value);

            ramp.Editor.Add(0.5f);

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Positions(value.Value));
            Assert.Equal(ramp.Editor.Stops[1].Color, value.Value.Stops[1].Color);
        }

        [AvaloniaFact]
        public void Select_InTheEditor_WritesNothing()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = CreateActiveRamp(provider);
            using var ramp = new RampViewModel(value);
            var before = value.Value;

            ramp.Editor.Select(0);

            Assert.Same(before, value.Value);
            Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
        }

        [AvaloniaFact]
        public void Write_OfTheValueFromOutside_RebuildsTheEditor()
        {
            var value = CreateActiveRamp(TestServiceProviderFactory.Create());
            using var ramp = new RampViewModel(value);
            var written = new Ramp(new[] { new RampStop(0f, "#FFFF0000"), new RampStop(0.75f, "#FF00FF00"), new RampStop(1f, "#FF0000FF") });

            value.Value = written;

            Assert.Equal(new[] { 0f, 0.75f, 1f }, EditorPositions(ramp));
            Assert.Equal("#FF00FF00", ramp.Editor.Stops[1].Color);
            Assert.Same(written, value.Value);
        }

        [AvaloniaFact]
        public void Undo_OfOneEdit_GivesTheOldRampBackInBoth()
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var value = CreateActiveRamp(provider);
            using var ramp = new RampViewModel(value);

            ramp.Editor.Add(0.5f);
            Assert.Equal(1, undoManager.StepCount);
            undoManager.Undo();

            Assert.Equal(Ramp.Default().Stops, value.Value.Stops);
            Assert.Equal(new[] { 0f, 1f }, EditorPositions(ramp));
        }

        [AvaloniaFact]
        public void Reset_AfterAnEdit_GivesTheDefaultInBoth()
        {
            var value = CreateActiveRamp(TestServiceProviderFactory.Create());
            using var ramp = new RampViewModel(value);
            ramp.Editor.Add(0.5f);

            ramp.ResetCommand.Execute(null);

            Assert.Equal(Ramp.Default().Stops, value.Value.Stops);
            Assert.Equal(new[] { 0f, 1f }, EditorPositions(ramp));
        }
    }
}
