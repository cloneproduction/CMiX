using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A value editor shows a Reset menu only when it can reset. The menu must always work.
    public class ResetMenuTests
    {
        // Editors that must not have a reset: (view, caption).
        private static readonly HashSet<(string View, string Caption)> NoReset = new()
        {
            ("Composition", "Output Mapping"),      // picks an item, not a value
            ("ColorCurves", "X"),                   // the X of the active point of the curve editor, not a value
            ("ColorCurves", "Y"),                   // the Y of the active point of the curve editor, not a value
            ("CurveModulator", "X"),                // the X of the active point of the curve editor, not a value
            ("CurveModulator", "Y"),                // the Y of the active point of the curve editor, not a value
            ("StepModulator", "1"),                 // the value of the active bar of the step editor, not a value
        };

        // Models that share the name of a view without being what the view shows. The Texture view shows one
        // texture source. The Texture model holds a diffuse and a mask texture. The view would show itself
        // again and again for it.
        private static readonly HashSet<string> NotShownByTheViewOfTheSameName = new() { "Texture" };

        // Views that show a part of another control and are not named after a Core type.
        private static readonly Dictionary<string, string> PartViews = new()
        {
            ["Controls.SettingsMeshSphere"] = "Mesh", ["Controls.SettingsMeshCone"] = "Mesh", ["Controls.SettingsMeshCylinder"] = "Mesh", ["Controls.SettingsMeshTorus"] = "Mesh", ["Controls.SettingsMeshPlane"] = "Mesh",
            ["Controls.SettingsLightPoint"] = "LightSettings", ["Controls.SettingsLightSpot"] = "LightSettings", ["Controls.SettingsLightDirectional"] = "LightSettings",
            ["Text3DSettings"] = "Text3DSettings",
        };

        private static string Caption(Control c) =>
            (c as ICaptioned)?.Caption ?? (c as ContentControl)?.Content?.ToString() ?? "";

        private static bool HasResetItem(Control c) =>
            c.ContextMenu?.Items.OfType<MenuItem>().Any(i => Equals(i.Header, "Reset")) == true;

        // A part of the template of another control is not an editor of the view: the Reset menu of that control resets its whole value.
        private static bool IsAnEditorOfTheView(Control c) => c.TemplatedParent == null;

        private static Window Host(Control content)
        {
            var window = new Window { Content = content, Width = 600, Height = 900 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        // A collapsed expander does not build its content. A nested expander shows up only after its parent opens.
        private static void ExpandAll(Control view)
        {
            for (var pass = 0; pass < 5; pass++)
            {
                var closed = view.GetVisualDescendants().OfType<Expander>().Where(e => !e.IsExpanded).ToList();
                if (closed.Count == 0) return;

                foreach (var expander in closed)
                    expander.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();
            }
        }

        // Hosts the view of every control that has a model, and runs the check on each view.
        private static int ForEachView(Action<string, Control> check)
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var coreAssembly = typeof(ControlFactory).Assembly;
            var viewsAssembly = typeof(ViewsAssemblyMarker).Assembly;

            var pairs = coreAssembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IControl).IsAssignableFrom(t))
                .Where(t => t.Assembly.GetType(t.FullName + "Model") != null)
                .Where(t => !NotShownByTheViewOfTheSameName.Contains(t.Name))
                .Select(t => (View: t.Name, Type: t))
                .ToList();
            foreach (var (view, core) in PartViews)
                pairs.Add((view, coreAssembly.GetTypes().First(t => t.Name == core && t.IsClass)));

            var viewsChecked = 0;

            foreach (var (viewName, type) in pairs)
            {
                var viewType = viewsAssembly.GetType($"CMiX.Studio.Avalonia.Views.{viewName}");
                if (viewType == null || viewType.GetConstructor(Type.EmptyTypes) == null) continue;

                var control = type == typeof(MasterBeat)
                    ? provider.GetRequiredService<MasterBeat>()
                    : factory.Create(type);

                var view = (Control)Activator.CreateInstance(viewType)!;
                view.DataContext = control;
                var window = Host(view);
                viewsChecked++;
                ExpandAll(view);
                check(viewName, view);
                window.Close();
            }

            return viewsChecked;
        }

        [AvaloniaFact]
        public void EveryEditorInEveryView_HasAWorkingResetMenu_ExceptTheListedOnes()
        {
            var dead = new List<string>();
            var missing = new List<string>();

            var viewsChecked = ForEachView((viewName, view) =>
            {
                foreach (var editor in view.GetVisualDescendants().OfType<Control>().Where(c => c is SliderCMiX || c is DragValue || c is ToggleButtonCaptioned || c is ToggleButtonCMiX || c is ButtonMomentary || c is ComboBoxCaptioned || c is ListBoxCaptioned || c is EditorRamp).Where(IsAnEditorOfTheView))
                {
                    editor.ApplyTemplate();     // a hidden editor builds its menu only when its template applies
                    if (!HasResetItem(editor) && !NoReset.Contains((viewName, Caption(editor))))
                        missing.Add($"{viewName}: '{Caption(editor)}' has no Reset menu");
                }

                foreach (var owner in view.GetVisualDescendants().OfType<Control>().Where(c => c.ContextMenu != null).ToList())
                {
                    var menu = owner.ContextMenu!;
                    menu.Open(owner);
                    Dispatcher.UIThread.RunJobs();
                    foreach (var item in menu.Items.OfType<MenuItem>().Where(i => Equals(i.Header, "Reset")))
                    {
                        if (item.Command == null)
                            dead.Add($"{viewName}: '{Caption(owner)}' ({owner.GetType().Name}) has a Reset menu without a command");
                    }
                    menu.Close();
                }
            });

            Assert.True(viewsChecked > 50, $"Only {viewsChecked} views were checked.");
            Assert.True(dead.Count == 0, string.Join(Environment.NewLine, dead));
            Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
        }

        // An integer box needs Value="{Binding Value}" next to its DataContext. Without it, the box and the model do not meet.
    }
}
