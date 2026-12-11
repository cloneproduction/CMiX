using CMiX.Core.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.BaseControls
{
    // A GenericValue: its defaults and a write that sends nothing.
    public class GenericValueTests
    {
        [Fact]
        public void SetDefaults_OfAValue_CopiesItToOriginalValue()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = provider.GetRequiredService<GenericValue<int>>();

            value.Value = 5;
            value.SetDefaults();

            Assert.Equal(5, value.Value);
            Assert.Equal(5, value.OriginalValue);
        }

        [Fact]
        public void Labeled_OnAValue_SplitsTheCapitalsAndReturnsTheValue()
        {
            var value = TestServiceProviderFactory.Create().GetRequiredService<GenericValue<int>>();

            var labeled = value.Labeled("SizeBy");

            Assert.Same(value, labeled);
            Assert.Equal("Size By", value.Label);
        }

        [Fact]
        public void Labeled_WithAText_KeepsTheText()
        {
            var value = TestServiceProviderFactory.Create().GetRequiredService<GenericValue<int>>();

            value.Labeled("Seek Frame");

            Assert.Equal("Seek Frame", value.Label);
        }

        [Fact]
        public void Reset_AfterFromModel_GivesTheDefaultNotTheLoadedValue()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = provider.GetRequiredService<GenericValue<int>>();

            value.Value = 5;
            value.SetDefaults();
            value.FromModel(new GenericValueModel<int>(9));
            value.Reset();

            Assert.Equal(5, value.Value);
        }

        [Fact]
        public void SuppressSending_Write_SendsNothingAndLeavesNoUndoStep()
        {
            var sync = new FakeValueSync();
            var control = sync.CreateActive<double>();

            using (control.SuppressSending())
                control.Value = 5;

            Assert.Equal(5d, control.Value);
            Assert.Empty(sync.Calls);
        }

        [Fact]
        public void SuppressSending_WriteAfterScope_SendsAgain()
        {
            var sync = new FakeValueSync();
            var control = sync.CreateActive<double>();

            using (control.SuppressSending())
                control.Value = 5;
            control.Value = 6;

            Assert.Equal(new[] { "Changing", "Changed" }, sync.Calls);
        }

        [Fact]
        public void SuppressSending_WriteAfterInnerScopeEnds_StaysSuppressedUntilTheOuterScopeEnds()
        {
            var sync = new FakeValueSync();
            var control = sync.CreateActive<double>();

            using (control.SuppressSending())
            {
                using (control.SuppressSending())
                    control.Value = 1;
                control.Value = 2;
            }

            Assert.False(control.IsSendingSuppressed);
            Assert.Empty(sync.Calls);
        }

        [Fact]
        public void SuppressSending_OnAControlThatIsNotActive_DoesNotActivateIt()
        {
            var provider = TestServiceProviderFactory.Create();
            var control = provider.GetRequiredService<GenericValue<double>>();

            using (control.SuppressSending())
                control.Value = 3;

            Assert.False(control.IsActive);
        }
    }
}
