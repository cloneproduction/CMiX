// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Themes;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets.Mesh
{
    // Mesh view: the Type box shows the icon and the name of the mesh type, in the box and in the list.
    public class MeshViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_Type_ShowsTheIconAndTheNameInTheBoxAndInTheList()
        {
            StudioIcons.Register();
            var provider = TestServiceProviderFactory.Create();
            var source = (CMiX.Core.Mesh)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Mesh));
            var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var type = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(c => c.Caption == "Type");
            var combo = type.GetVisualDescendants().OfType<ComboBox>().Single();
            var shown = combo.GetVisualDescendants().OfType<ContentIconName>().Single();
            Assert.Equal(Icons.KeyOfValue(source.MeshTypeSelector.Value), shown.IconKey);
            Assert.Equal(source.MeshTypeSelector.Value.ToString(), shown.Text);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single(part => part.Name == "PART_Popup");
            var entries = popup.Child!.GetVisualDescendants().OfType<ContentIconName>().ToList();
            Assert.Equal(Enum.GetValues<MeshType>().Select(value => Icons.KeyOfValue(value)), entries.Select(entry => entry.IconKey));
            Assert.Equal(Enum.GetValues<MeshType>().Select(value => value.ToString()), entries.Select(entry => entry.Text));
            combo.IsDropDownOpen = false;
        }
    }
}
