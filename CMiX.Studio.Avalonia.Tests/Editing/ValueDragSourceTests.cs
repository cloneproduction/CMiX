using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Editing
{
    // App.Initialize sets the handler. The tests do not reset it, because other tests use it.
    public class ValueDragSourceTests
    {
        [AvaloniaFact]
        public void BeginDrag_OfAValue_OpensTheDragOfThatValue()
        {
            var provider = TestServiceProviderFactory.Create();
            var value = new GenericValue<float>(provider.GetRequiredService<IValueSync>(), provider.GetRequiredService<ControlRegistry>());

            var handle = ValueDragSource.BeginDrag(value);

            Assert.NotNull(handle);
            handle!.Dispose();
        }

        [AvaloniaFact]
        public void BeginDrag_WithoutAValue_OpensNothing()
        {
            Assert.Null(ValueDragSource.BeginDrag(null));
            Assert.Null(ValueDragSource.BeginDrag(new object()));
        }
    }
}
