// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// Every texture input of a filter view is the shared SelectorTexture. A new filter is found by reflection.
public class SelectorTextureTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static IEnumerable<Type> FilterTypes() =>
        typeof(TextureFilterBase).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(TextureFilterBase).IsAssignableFrom(type))
            .OrderBy(type => type.Name, StringComparer.Ordinal);

    private Control ShowFilterView(TextureFilterBase filter)
    {
        var view = (Control)Activator.CreateInstance(typeof(PanelFilter).Assembly.GetType("CMiX.Studio.Avalonia.Views." + filter.GetType().Name)!)!;
        view.DataContext = filter;
        windows.Add(new Window { Content = view, Width = 500, Height = 2000 }).Show();
        Dispatcher.UIThread.RunJobs();
        foreach (var expander in view.GetVisualDescendants().OfType<ExpanderIndented>().ToList())
            expander.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    [AvaloniaFact]
    public void Scan_EveryFilterViewWithASelector_UsesSelectorTexture()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var scanned = 0;

        foreach (var type in FilterTypes())
        {
            var filter = (TextureFilterBase)factory.Create(type);
            var selectors = filter.TextureSelectors.ToList();
            if (selectors.Count == 0)
                continue;

            var view = ShowFilterView(filter);
            var shown = view.GetVisualDescendants().OfType<SelectorTexture>().Select(selector => selector.DataContext).ToList();

            Assert.True(selectors.Count == shown.Count, $"{type.Name} shows {shown.Count} SelectorTexture for {selectors.Count} selectors.");
            Assert.All(selectors, selector => Assert.Contains(selector, shown));
            Assert.All(view.GetVisualDescendants().OfType<SelectorPrefab>(),
                prefab => Assert.True(prefab.FindAncestorOfType<SelectorTexture>() is not null, $"{type.Name} holds a SelectorPrefab outside a SelectorTexture."));
            scanned++;
        }

        Assert.True(scanned >= 11, $"The scan found only {scanned} filters with a selector. The scan is broken.");
    }

    [AvaloniaFact]
    public void Scan_EveryFilterViewWithASelector_ShowsTheRoleOfTheRowOfTheTree()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var scanned = 0;

        foreach (var type in FilterTypes())
        {
            var filter = (TextureFilterBase)factory.Create(type);
            if (!filter.TextureSelectors.Any())
                continue;

            foreach (var shown in ShowFilterView(filter).GetVisualDescendants().OfType<SelectorTexture>())
            {
                var role = TextureRoles.OfSelector(filter, (PrefabManager)shown.DataContext!);
                Assert.True(role == shown.Role, $"{type.Name} shows the role {shown.Role}. The tree shows {role}.");
                Assert.True(role != TextureRoles.Texture, $"{type.Name} has no role in TextureRoles.");
            }

            scanned++;
        }

        Assert.True(scanned >= 11, $"The scan found only {scanned} filters with a selector. The scan is broken.");
    }

    [AvaloniaFact]
    public void Scan_EverySelectorTextureInTheAxaml_SetsItsRoleAndHasNoCaption()
    {
        var count = 0;
        var wrong = new List<string>();

        foreach (var file in SourceTree.AxamlFiles())
        {
            foreach (var selector in XDocument.Load(file).Descendants().Where(element => element.Name.LocalName == nameof(SelectorTexture)))
            {
                count++;
                if (string.IsNullOrEmpty((string?)selector.Attribute(nameof(SelectorTexture.Role))))
                    wrong.Add($"No Role in {SourceTree.Relative(file)}: {selector}");
                if (selector.Ancestors().Any(element => element.Name.LocalName == nameof(ContentCaptioned)))
                    wrong.Add($"In a ContentCaptioned in {SourceTree.Relative(file)}: {selector}");
            }
        }

        // The filters have twelve texture selectors and the mesh has two.
        Assert.True(count >= 14, $"The scan found only {count} selectors. The scan is broken.");
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    private SelectorTexture ShowEmbossSelector()
    {
        var emboss = (Emboss)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Emboss));
        return ShowFilterView(emboss).GetVisualDescendants().OfType<SelectorTexture>().Single();
    }

    private static ToggleButtonPopup AddButton(SelectorTexture selector) =>
        selector.GetVisualDescendants().OfType<ToggleButtonPopup>().Single();

    [AvaloniaFact]
    public void Show_WithTheRoleHeightMap_TheAddButtonAndItsPopupSayAddHeightMap()
    {
        var button = AddButton(ShowEmbossSelector());

        Assert.Equal("Add Height Map", button.Content);
        Assert.Equal("Add Height Map", PopupTitle.GetText(button));
    }

    [AvaloniaFact]
    public void Show_WithNoRole_TheAddButtonSaysAddTexture()
    {
        var selector = ShowEmbossSelector();

        selector.Role = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Add Texture", AddButton(selector).Content);
    }

    // A selector in a window of 250 with a selected texture of that name.
    private SelectorTexture ShowSelectorWithATextureNamed(string name)
    {
        var emboss = (Emboss)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Emboss));
        emboss.HeightMapSelector.Edits.AddItem(typeof(BubbleNoise));
        ((IPrefab)emboss.HeightMapSelector.SelectedItem!).Name.Value = name;
        var selector = new SelectorTexture { Role = "Height Map", DataContext = emboss.HeightMapSelector };
        windows.Add(new Window { Content = selector, Width = 250, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        return selector;
    }

    private static T Part<T>(SelectorTexture selector, string name) where T : Control =>
        selector.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static double RightIn(Visual part, Visual root) => part.TranslatePoint(new Point(part.Bounds.Width, 0), root)!.Value.X;

    [AvaloniaFact]
    public void Show_ATextureWithALongName_TrimsTheNameInItsBoxAndKeepsTheRemoveButtonInTheRow()
    {
        var selector = ShowSelectorWithATextureNamed("A very long name of a texture that never fits in the row of a selector");

        var box = Part<TextBoxEditable>(selector, "nameBox");
        var text = Part<TextBlockHighlighted>(selector, "textDisplay");
        var remove = Part<Button>(selector, "deleteItemButton");

        var measured = $"The text ends at {RightIn(text, selector)}, the box at {RightIn(box, selector)}, the button at {RightIn(remove, selector)} in a selector of {selector.Bounds.Width}.";
        Assert.True(text.TextLayout.TextLines[0].HasCollapsed, "The name is not trimmed. " + measured);
        Assert.True(RightIn(text, selector) <= RightIn(box, selector), measured);
        Assert.True(RightIn(remove, selector) <= selector.Bounds.Width, measured);
    }

    [AvaloniaFact]
    public void Show_ATextureWithAShortName_ShowsTheWholeName()
    {
        var selector = ShowSelectorWithATextureNamed("Clouds");

        Assert.False(Part<TextBlockHighlighted>(selector, "textDisplay").TextLayout.TextLines[0].HasCollapsed);
    }

    [AvaloniaFact]
    public void Edit_ALongName_ShowsTheWholeNameInTheInput()
    {
        const string name = "A very long name of a texture that never fits in the row of a selector";
        var selector = ShowSelectorWithATextureNamed(name);

        Part<TextBoxEditable>(selector, "nameBox").IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        var input = Part<TextBox>(selector, "inputValue");
        Assert.True(input.IsVisible);
        Assert.Equal(name, input.Text);
    }

    [AvaloniaFact]
    public void Show_InTheEmbossView_IsAsWideAsTheContentOfTheView()
    {
        var selector = ShowEmbossSelector();

        var content = selector.FindAncestorOfType<StackPanelSections>()!;

        Assert.True(content.Bounds.Width > 0);
        Assert.Equal(content.Bounds.Width, selector.Bounds.Width, 0.5);

        // The row ends at the empty modulator cell, as the fields of the other rows do.
        var row = selector.GetVisualDescendants().OfType<SelectorPrefab>().Single();
        Assert.Equal(0, row.TranslatePoint(default, content)!.Value.X, 0.5);
        Assert.Equal(content.Bounds.Width - (double)Application.Current!.FindResource("ControlHeightMD")!, row.Bounds.Width, 0.5);
    }

    [AvaloniaFact]
    public void Show_InASectionWithNoModulatorDot_ReachesTheEdgeOfTheSection()
    {
        var setAlpha = (SetAlpha)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SetAlpha));
        setAlpha.AlphaFromIsExpanded = true;
        var selector = ShowFilterView(setAlpha).GetVisualDescendants().OfType<SelectorTexture>().Single();

        var content = selector.FindAncestorOfType<StackPanelSections>()!;
        var row = selector.GetVisualDescendants().OfType<SelectorPrefab>().Single();

        Assert.True(content.Bounds.Width > 0);
        Assert.Equal(content.Bounds.Width, row.Bounds.Width, 0.5);
    }

    [AvaloniaFact]
    public void AddCaption_LanguageChangedTwoTimes_IsDrawnInTheLanguageAtOnce()
    {
        var selector = ShowEmbossSelector();
        var button = AddButton(selector);

        for (var i = 0; i < 2; i++)
        {
            LanguageScope.Run(new() { ["Add Height Map"] = "添加高度图" }, () =>
            {
                Assert.Equal("添加高度图", button.Content);
                Assert.Equal("添加高度图", PopupTitle.GetText(button));
                Assert.Equal("Add Height Map", selector.AddCaption);
            });
            Assert.Equal("Add Height Map", button.Content);
            Assert.Equal("Add Height Map", PopupTitle.GetText(button));
        }
    }
}
