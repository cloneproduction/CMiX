// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Presets
{
    // The preset selector of a filter card: the name, the list, the apply as one undo step, the asterisk of a modified preset, the selected entry, the save and the remove.
    public class SelectorPresetTests : IDisposable
    {
        private readonly TestWindows windows = new();

        // The user presets of the test. Nothing is written under the folder of the user.
        private readonly TempFolder presetsRoot = TempFolder.Create("presets");

        public void Dispose()
        {
            windows.Dispose();
            presetsRoot.Dispose();
        }

        // The filter list of a layer, with one filter of the type, shown in a window with the context of the Studio.
        private sealed record Screen(PrefabManager Manager, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier View, Window Window, IServiceProvider Provider)
        {
            public PresetFiles Files => Provider.GetRequiredService<PresetFiles>();

            public Mosaic Mosaic => (Mosaic)Manager.ManagerData.Items[0];

            public SelectorPreset Selector => View.GetVisualDescendants().OfType<SelectorPreset>().Single();

            public string ShownName => Selector.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "presetName").Text!;
        }

        private IServiceProvider CreateProvider() =>
            TestServiceProviderFactory.Create(services =>
                services.AddSingleton(_ => new PresetFiles(presetsRoot.Path)));

        // The filter list of a new layer, with one filter of the type.
        private static PrefabManager AddFilter(IServiceProvider provider, Type filterType)
        {
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var composition = (Composition)compositions.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            var manager = ((Layer)composition.LayerManager.SelectedItem).TextureModifierManager;
            manager.AddItem(filterType);
            return manager;
        }

        private Window ShowInWindow(Control content, IServiceProvider provider)
        {
            var window = windows.Add(new Window { Content = content, Width = 400, Height = 800 });
            CMiX.Studio.Avalonia.Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private Screen Show(Type filterType)
        {
            var provider = CreateProvider();
            var manager = AddFilter(provider, filterType);

            var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add", AddContent = new Button { Content = "the panel" } };
            var window = ShowInWindow(view, provider);
            return new Screen(manager, view, window, provider);
        }

        // Opens the dropdown and clicks the entry of the preset with the name.
        private static void Pick(Screen screen, string name)
        {
            var entry = OpenEntryOf(screen, name);
            // The list is sorted by name, so the entry can be below the visible entries.
            entry.BringIntoView();
            Dispatcher.UIThread.RunJobs();
            PopupMouse.ClickEntry(entry);
            TestServiceProviderFactory.Pump();
        }

        // Opens the dropdown, clicks the name field and types the name. The click selects the text, so the name replaces it.
        private static void TypeNewName(Screen screen, string name)
        {
            var selector = screen.Selector;
            selector.Toggle.Open();
            screen.Window.Settle();
            PopupMouse.ClickEntry(selector.NewName);
            Assert.True(selector.NewName.IsFocused);
            Assert.Equal(selector.NewName.Text, selector.NewName.SelectedText);
            TopLevel.GetTopLevel(selector.NewName)!.KeyTextInput(name);
            TestServiceProviderFactory.Pump();
        }

        private static void PressEnter(Screen screen)
        {
            TopLevel.GetTopLevel(screen.Selector.NewName)!.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            TestServiceProviderFactory.Pump();
        }

        private static void ClickAdd(Screen screen)
        {
            PopupMouse.ClickEntry(screen.Selector.AddPreset);
            TestServiceProviderFactory.Pump();
        }

        // The list is open, the field has the focus and its whole text is selected.
        private static void AssertRefusedAndSelected(Screen screen, string text)
        {
            var field = screen.Selector.NewName;
            Assert.True(screen.Selector.Toggle.IsChecked);
            Assert.True(field.IsFocused);
            Assert.Equal(text, field.Text);
            Assert.Equal(text, field.SelectedText);
            Assert.True(screen.Selector.NameWarningLine.IsVisible);
        }

        // Opens the dropdown and gives the entry of the preset with the name.
        private static ContentControl OpenEntryOf(Screen screen, string name)
        {
            var selector = screen.Selector;
            selector.Toggle.Open();
            screen.Window.Settle();
            var item = selector.List.Groups!.SelectMany(group => group.Items).Single(entry => entry.Text == name);
            return (ContentControl)selector.List.EntryOf(item)!;
        }

        private static ButtonIcon? MinusOf(Control entry) => entry.GetVisualDescendants().OfType<ButtonIcon>().SingleOrDefault();

        // Moves the pointer over the entry, so its minus shows, and clicks the minus. The mouse is the one of the top level of the popup.
        private static void ClickMinus(Screen screen, string name)
        {
            var entry = OpenEntryOf(screen, name);
            var host = TopLevel.GetTopLevel(entry)!;
            host.MouseMove(entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), host)!.Value);
            screen.Window.Settle();
            var minus = MinusOf(entry)!;
            Assert.True(minus.IsEffectivelyVisible);

            PopupMouse.ClickEntry(minus);
            screen.Window.Settle();
        }

        private string FileOf(string name) => Path.Combine(presetsRoot.Path, nameof(MosaicModel), name + ".json");

        // Opens the menu of the first filter card with a right click and clicks the Save preset entry.
        private static void RunSavePresetEntry(Screen screen)
        {
            var card = screen.View.GetVisualDescendants().OfType<CMiX.UI.Controls.Collection.Card>().First();
            card.RaiseEvent(new ContextRequestedEventArgs { Source = card });
            Dispatcher.UIThread.RunJobs();
            var entry = card.ContextMenu!.Items.OfType<MenuItem>().Single(menuEntry => Equals(menuEntry.Header, "Save Preset"));
            Assert.True(entry.IsVisible);
            entry.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            TestServiceProviderFactory.Pump();
        }

        // The values of a filter have modulator dots, so the preset keeps an empty cell and ends at the line of the values.
        [AvaloniaFact]
        public void Selector_InAFilterCard_KeepsAnEmptyTrailingCell()
        {
            var screen = Show(typeof(Mosaic));

            var slots = screen.Selector.GetVisualDescendants().OfType<ContentControlSlots>().Single();

            Assert.Null(slots.TrailingContent);
            Assert.True(slots.GetVisualDescendants().OfType<Panel>().Single(cell => cell.Name == "cellTrailing").IsVisible);
        }

        // No ListCardModifier is above the selector: the list comes from PresetList.Manager on an outer control.
        [AvaloniaFact]
        public void Selector_WhenItsPresetListManagerIsSet_ShowsThePresetOfItsShader()
        {
            var provider = CreateProvider();
            var manager = AddFilter(provider, typeof(Mosaic));
            var selector = new SelectorPreset { DataContext = manager.ManagerData.Items[0] };
            var host = new Border { Child = selector };
            ShowInWindow(host, provider);
            Assert.False(selector.IsVisible);

            PresetList.SetManager(host, manager);
            Dispatcher.UIThread.RunJobs();

            Assert.True(selector.IsVisible);
            Assert.Equal("Tiles", selector.ShaderPreset!.PresetName);
        }

        [AvaloniaFact]
        public void Selector_OnANewMosaic_ShowsTilesAndOneGroupWithNoHeader()
        {
            var screen = Show(typeof(Mosaic));

            Assert.True(screen.Selector.IsVisible);
            Assert.Equal("Tiles", screen.ShownName);
            var group = Assert.Single(screen.Selector.ShaderPreset!.Groups);
            Assert.False(group.HasHeader);
            Assert.Equal(17, group.Items.Count);
            var names = group.Items.Select(item => item.Text).ToList();
            Assert.Equal(names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase), names);
            Assert.False(screen.Selector.ShaderPreset.IsModified);
        }

        [AvaloniaFact]
        public void Selector_OnATransformTexture_ShowsTheOneDefaultPreset()
        {
            var screen = Show(typeof(TransformTexture));

            var group = Assert.Single(screen.Selector.ShaderPreset!.Groups);
            Assert.Equal("Default", Assert.Single(group.Items).Text);
            Assert.True(screen.Selector.IsVisible);
        }

        public static IEnumerable<object[]> FilterTypes() =>
            typeof(Mosaic).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(TextureFilterBase).IsAssignableFrom(type))
                .Select(type => new object[] { type });

        [AvaloniaTheory]
        [MemberData(nameof(FilterTypes))]
        public void TrySavePreset_OnEachFilterType_GivesACurrentPresetThatIsNotModified(Type filterType)
        {
            var screen = Show(filterType);
            Assert.True(screen.Selector.IsVisible);

            Assert.True(screen.Selector.ShaderPreset!.TrySavePreset("Mine"));

            Assert.Equal("Mine", screen.Selector.ShaderPreset.CurrentPreset!.Name);
            Assert.False(screen.Selector.ShaderPreset.IsModified);
        }

        [AvaloniaFact]
        public void Pick_OfDots_ChangesTheFilterInPlaceAndShowsItsName()
        {
            var screen = Show(typeof(Mosaic));
            var before = screen.Manager.ManagerData.Items[0];
            var shaderPreset = screen.Selector.ShaderPreset;
            var steps = screen.Manager.UndoManager.StepCount;

            Pick(screen, "Dots");

            var applied = Assert.IsType<Mosaic>(screen.Manager.ManagerData.Items[0]);
            Assert.Same(before, applied);
            Assert.Equal("Dots", applied.PresetName);
            Assert.Equal(steps + 1, screen.Manager.UndoManager.StepCount);
            Assert.Same(applied, screen.Selector.DataContext);
            Assert.Same(shaderPreset, screen.Selector.ShaderPreset);
            Assert.Equal("Dots", screen.ShownName);
            Assert.False(screen.Selector.ShaderPreset!.IsModified);
        }

        [AvaloniaFact]
        public void Receive_OfAPresetNameOfAPeer_ShowsTheName()
        {
            var screen = Show(typeof(Mosaic));
            var filter = screen.Manager.ManagerData.Items[0];

            screen.Manager.Receive(new CMiX.Core.Networking.Messages.MessageSetPresetName(screen.Manager.ManagerData.ID, filter.ID, "Dots"));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Dots", screen.Selector.ShaderPreset!.PresetName);
        }

        [AvaloniaFact]
        public void Undo_AfterAPick_ShowsThePresetNameBefore()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");

            screen.Manager.UndoManager.Undo();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Tiles", screen.Mosaic.PresetName);
            Assert.Equal("Tiles", screen.Selector.ShaderPreset!.PresetName);
            Assert.Equal("Tiles", screen.ShownName);
            Assert.False(screen.Selector.ShaderPreset.IsModified);
        }

        [AvaloniaFact]
        public void Undo_OfAPreset_SendsOneMessage()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var messenger = screen.Provider.GetRequiredService<ControlMessenger>();
            var main = screen.Provider.GetRequiredService<Main>();
            messenger.IsPeerGateClosed = false;
            var recorder = new RecordingMessageSender();
            messenger.Register(recorder);

            main.UndoCommand.Execute(null);

            Assert.Equal("Tiles", screen.Mosaic.PresetName);
            Assert.IsType<MessageTransaction>(Assert.Single(recorder.Outgoing));

            main.RedoCommand.Execute(null);

            Assert.Equal("Dots", screen.Mosaic.PresetName);
            Assert.Equal(2, recorder.Outgoing.Count);
        }

        [AvaloniaFact]
        public void Pick_Twice_IsTwoUndoSteps()
        {
            var screen = Show(typeof(Mosaic));
            var steps = screen.Manager.UndoManager.StepCount;

            Pick(screen, "Dots");
            Pick(screen, "Tiles");

            Assert.Equal("Tiles", screen.Mosaic.PresetName);
            Assert.Equal(steps + 2, screen.Manager.UndoManager.StepCount);
            Assert.Equal("Tiles", screen.ShownName);
        }

        [AvaloniaFact]
        public void IsModified_AfterAPinChange_IsTrue()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var mosaic = screen.Mosaic;

            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();

            Assert.True(screen.Selector.ShaderPreset!.IsModified);
            Assert.Equal("Dots*", screen.ShownName);
        }

        [AvaloniaFact]
        public void IsModified_AfterAnUndo_IsFalse()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var mosaic = screen.Mosaic;
            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();

            screen.Manager.UndoManager.Undo();
            Dispatcher.UIThread.RunJobs();

            Assert.Same(mosaic, screen.Manager.ManagerData.Items[0]);
            Assert.False(screen.Selector.ShaderPreset!.IsModified);
            Assert.Equal("Dots", screen.ShownName);
        }

        [AvaloniaFact]
        public void ClickAdd_WithAName_WritesTheFileClosesTheListAndShowsTheName()
        {
            var screen = Show(typeof(Mosaic));

            TypeNewName(screen, "Mine");
            ClickAdd(screen);

            Assert.Contains(screen.Files.Read(typeof(MosaicModel)), preset => preset.Name == "Mine");
            Assert.True(File.Exists(FileOf("Mine")));
            Assert.Equal("Mine", screen.Mosaic.PresetName);
            Assert.Equal("Mine", screen.ShownName);
            Assert.False(screen.Selector.ShaderPreset!.IsModified);
            Assert.False(screen.Selector.Toggle.IsChecked);
            Assert.Contains(Assert.Single(screen.Selector.ShaderPreset.Groups).Items, item => item.Text == "Mine");
        }

        [AvaloniaFact]
        public void Enter_WithAName_WritesTheFileClosesTheListAndShowsTheName()
        {
            var screen = Show(typeof(Mosaic));

            TypeNewName(screen, "Mine");
            PressEnter(screen);

            Assert.True(File.Exists(FileOf("Mine")));
            Assert.Equal("Mine", screen.ShownName);
            Assert.False(screen.Selector.Toggle.IsChecked);
        }

        [AvaloniaTheory]
        [InlineData("Dots")]
        [InlineData("dots")]
        public void ClickAdd_WithAFactoryName_WritesNothingShowsTheWarningAndKeepsTheListOpen(string name)
        {
            var screen = Show(typeof(Mosaic));

            TypeNewName(screen, name);
            ClickAdd(screen);

            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.False(Directory.Exists(Path.Combine(presetsRoot.Path, nameof(MosaicModel))));
            Assert.Equal($"The preset \"{name}\" exists.", screen.Selector.ShaderPreset!.NameWarning);
            AssertRefusedAndSelected(screen, name);
            Assert.Equal("Tiles", screen.ShownName);
        }

        [AvaloniaTheory]
        [InlineData("Mine")]
        [InlineData("MINE")]
        public void Enter_WithAUserName_WritesNothingShowsTheWarningAndKeepsTheListOpen(string name)
        {
            var screen = Show(typeof(Mosaic));
            screen.Selector.ShaderPreset!.TrySavePreset("Mine");
            Pick(screen, "Dots");
            var written = File.GetLastWriteTimeUtc(FileOf("Mine"));

            TypeNewName(screen, name);
            PressEnter(screen);

            Assert.Equal(new[] { "Mine" }, screen.Files.Read(typeof(MosaicModel)).Select(preset => preset.Name));
            Assert.Equal(written, File.GetLastWriteTimeUtc(FileOf("Mine")));
            Assert.Equal($"The preset \"{name}\" exists.", screen.Selector.ShaderPreset!.NameWarning);
            AssertRefusedAndSelected(screen, name);
            Assert.Equal("Dots", screen.ShownName);
        }

        [AvaloniaFact]
        public void ClickAdd_WithASlash_ShowsTheWarningOfTheCharacter()
        {
            var screen = Show(typeof(Mosaic));

            TypeNewName(screen, "a/b");
            ClickAdd(screen);

            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.Equal("A preset name can not hold \"/\".", screen.Selector.ShaderPreset!.NameWarning);
            AssertRefusedAndSelected(screen, "a/b");
        }

        [AvaloniaFact]
        public void ClickAdd_WithANameTooLongForAFile_ShowsTheWarningAndKeepsTheListOpen()
        {
            var screen = Show(typeof(Mosaic));
            var name = new string('a', 300);

            TypeNewName(screen, name);
            ClickAdd(screen);

            Assert.Equal("The preset can not be saved.", screen.Selector.ShaderPreset!.NameWarning);
            AssertRefusedAndSelected(screen, name);
            Assert.Equal("Tiles", screen.ShownName);
        }

        [AvaloniaFact]
        public void RemovePreset_OfAFileThatIsInUse_ShowsTheWarningAndKeepsThePreset()
        {
            var screen = Show(typeof(Mosaic));
            var shaderPreset = screen.Selector.ShaderPreset!;
            shaderPreset.TrySavePreset("Mine");
            using var inUse = File.Open(FileOf("Mine"), FileMode.Open, FileAccess.Read, FileShare.None);

            shaderPreset.RemovePresetCommand.Execute(shaderPreset.CurrentPreset);

            Assert.Equal("The preset can not be removed.", shaderPreset.NameWarning);
            Assert.Contains(Assert.Single(shaderPreset.Groups).Items, item => item.Text == "Mine");
            Assert.Equal("Mine", shaderPreset.CurrentPreset!.Name);
        }

        [AvaloniaFact]
        public void KeyInTheField_AfterAWarning_ClearsTheWarning()
        {
            var screen = Show(typeof(Mosaic));
            TypeNewName(screen, "Dots");
            PressEnter(screen);
            Assert.NotNull(screen.Selector.ShaderPreset!.NameWarning);

            TopLevel.GetTopLevel(screen.Selector.NewName)!.KeyTextInput("X");
            TestServiceProviderFactory.Pump();

            Assert.Equal("X", screen.Selector.NewName.Text);
            Assert.Null(screen.Selector.ShaderPreset.NameWarning);
            Assert.False(screen.Selector.NameWarningLine.IsVisible);
        }

        [AvaloniaFact]
        public void NewName_SpacesOnly_DisablesTheAdd()
        {
            var screen = Show(typeof(Mosaic));
            TypeNewName(screen, "Mine");
            Assert.True(screen.Selector.AddPreset.IsEnabled);

            TypeNewName(screen, "   ");

            Assert.False(screen.Selector.ShaderPreset!.CanSave);
            Assert.False(screen.Selector.AddPreset.IsEnabled);
            PressEnter(screen);
            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.Null(screen.Selector.ShaderPreset.NameWarning);
        }

        [AvaloniaFact]
        public void NewName_AtEachOpen_HoldsNewPreset()
        {
            var screen = Show(typeof(Mosaic));
            TypeNewName(screen, "Mine");
            screen.Selector.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            screen.Selector.Toggle.Open();
            screen.Window.Settle();

            Assert.Equal("New Preset", screen.Selector.NewName.Text);
            Assert.Equal("New Preset", screen.Selector.ShaderPreset!.NewPresetName);
        }

        [AvaloniaFact]
        public void RightPress_InTheField_OpensNoMenu()
        {
            var screen = Show(typeof(Mosaic));
            TypeNewName(screen, "Mine");
            var box = screen.Selector.NewName;
            var host = TopLevel.GetTopLevel(box)!;
            var point = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), host)!.Value;

            host.MouseDown(point, MouseButton.Right);
            host.MouseUp(point, MouseButton.Right);
            TestServiceProviderFactory.Pump();

            Assert.Null(box.ContextFlyout);
            Assert.Null(box.ContextMenu);
            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.Equal("Tiles", screen.ShownName);
            var menus = box.GetVisualAncestors().Concat(screen.Selector.GetVisualAncestors())
                .OfType<Control>().Select(control => control.ContextMenu).Where(menu => menu is not null);
            Assert.DoesNotContain(menus, menu => menu!.IsOpen);
        }

        // A key in the field goes into the field. It runs no key binding of the window, as in the main window, and the list does not take it.
        [AvaloniaFact]
        public void TypedA_InTheField_GoesIntoTheFieldAndRunsNoShortcut()
        {
            var screen = Show(typeof(Mosaic));
            var shortcuts = 0;
            screen.Window.KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.A), Command = new CommunityToolkit.Mvvm.Input.RelayCommand(() => shortcuts++) });
            CMiX.Studio.Avalonia.Views.Keyboard.KeyBindingTextGuard.Install(screen.Window);
            TypeNewName(screen, "Mine");
            var highlighted = screen.Selector.List.HighlightedIndex;
            var host = TopLevel.GetTopLevel(screen.Selector.NewName)!;

            host.KeyPress(Key.A, RawInputModifiers.None, PhysicalKey.A, "a");
            host.KeyTextInput("A");
            host.KeyRelease(Key.A, RawInputModifiers.None, PhysicalKey.A, "a");
            TestServiceProviderFactory.Pump();

            Assert.Equal("MineA", screen.Selector.NewName.Text);
            Assert.True(screen.Selector.NewName.IsFocused);
            Assert.Equal(0, shortcuts);
            Assert.Equal(highlighted, screen.Selector.List.HighlightedIndex);
            Assert.True(screen.Selector.Toggle.IsChecked);
            Assert.DoesNotContain(screen.Window.GetVisualDescendants().OfType<Control>(), control => control.ContextMenu?.IsOpen == true);
        }

        [AvaloniaFact]
        public void Tab_FromTheList_PutsTheFocusInTheFieldAndSelectsItsText()
        {
            var screen = Show(typeof(Mosaic));
            screen.Selector.Toggle.Open();
            screen.Window.Settle();
            TestServiceProviderFactory.Pump();
            Assert.True(screen.Selector.List.IsFocused);

            TopLevel.GetTopLevel(screen.Selector.List)!.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            TestServiceProviderFactory.Pump();

            Assert.True(screen.Selector.NewName.IsFocused);
            Assert.Equal("New Preset", screen.Selector.NewName.SelectedText);
        }

        [AvaloniaFact]
        public void List_OnTheCurrentPreset_MarksItsEntrySelected()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");

            var entry = OpenEntryOf(screen, "Dots");

            Assert.Contains("selected", entry.Classes);
            Assert.DoesNotContain("selected", OpenEntryOf(screen, "Tiles").Classes);
        }

        [AvaloniaFact]
        public void List_OnAModifiedPreset_StillMarksItsEntrySelected()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var mosaic = screen.Mosaic;
            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Dots*", screen.ShownName);

            var entry = OpenEntryOf(screen, "Dots");

            Assert.Contains("selected", entry.Classes);
        }

        [AvaloniaFact]
        public void Entries_OfAUserAndAFactoryPreset_OnlyTheUserEntryHoldsTheMinus()
        {
            var screen = Show(typeof(Mosaic));
            screen.Selector.ShaderPreset!.TrySavePreset("Mine");
            Dispatcher.UIThread.RunJobs();

            var minus = MinusOf(OpenEntryOf(screen, "Mine"));

            Assert.NotNull(minus);
            Assert.Equal("Sub", minus!.IconKey);
            Assert.Null(MinusOf(OpenEntryOf(screen, "Dots")));
        }

        [AvaloniaFact]
        public void ClickMinus_OfAUserPresetThatIsNotCurrent_RemovesTheFileAndTheEntryAndKeepsTheListOpen()
        {
            var screen = Show(typeof(Mosaic));
            screen.Selector.ShaderPreset!.TrySavePreset("Mine");
            Pick(screen, "Dots");
            Assert.True(File.Exists(FileOf("Mine")));

            ClickMinus(screen, "Mine");

            Assert.False(File.Exists(FileOf("Mine")));
            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.DoesNotContain(screen.Selector.List.VisibleTexts, text => text == "Mine");
            Assert.True(screen.Selector.Toggle.IsChecked);
            Assert.Equal("Dots", screen.ShownName);
        }

        [AvaloniaFact]
        public void ClickMinus_OfTheCurrentUserPreset_RemovesTheFileAndShowsNoPreset()
        {
            var screen = Show(typeof(Mosaic));
            screen.Selector.ShaderPreset!.TrySavePreset("Mine");
            Dispatcher.UIThread.RunJobs();

            ClickMinus(screen, "Mine");

            Assert.Empty(screen.Files.Read(typeof(MosaicModel)));
            Assert.False(File.Exists(FileOf("Mine")));
            Assert.Null(screen.Mosaic.PresetName);
            Assert.Equal("No preset", screen.ShownName);
            Assert.Null(screen.Selector.ShaderPreset.CurrentPreset);
            Assert.DoesNotContain(Assert.Single(screen.Selector.ShaderPreset.Groups).Items, item => item.Text == "Mine");
            Assert.True(screen.Selector.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void SaveAndRemove_OnOneCard_ShowAtOnceInTheOpenListOfAnotherCard()
        {
            var screen = Show(typeof(Mosaic));
            screen.Manager.AddItem(typeof(Mosaic));
            Dispatcher.UIThread.RunJobs();
            var selectors = screen.View.GetVisualDescendants().OfType<SelectorPreset>().ToList();
            var first = selectors[0].ShaderPreset!;
            selectors[1].Toggle.Open();
            screen.Window.Settle();

            first.TrySavePreset("Mine");
            Assert.Contains(Assert.Single(selectors[1].List.Groups!).Items, item => item.Text == "Mine");

            first.RemovePresetCommand.Execute(first.CurrentPreset);
            Assert.DoesNotContain(Assert.Single(selectors[1].List.Groups!).Items, item => item.Text == "Mine");
        }

        // The change of a peer records no undo step here.
        [AvaloniaFact]
        public void Open_AfterAChangeOfAPeer_ShowsTheAsterisk()
        {
            var screen = Show(typeof(Mosaic));
            var mosaic = screen.Mosaic;
            using (screen.Provider.GetRequiredService<CMiX.Core.Undo.ChangeOrigins>().Enter(CMiX.Core.Undo.ChangeOrigin.Peer))
                mosaic.Roundness.Value = 0.5f;

            screen.Selector.Toggle.Open();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Tiles*", screen.ShownName);
        }

        [AvaloniaFact]
        public void TrySavePreset_WhenAnotherCardFails_DoesNotHideTheError()
        {
            var screen = Show(typeof(Mosaic));
            screen.Provider.GetRequiredService<PresetRepository>().Changed += () => throw new IOException("a card fails");

            Assert.Throws<IOException>(() => screen.Selector.ShaderPreset!.TrySavePreset("Mine"));

            Assert.Null(screen.Selector.ShaderPreset!.NameWarning);
        }

        [AvaloniaFact]
        public void RemovePreset_OfTheCurrentPresetInAnotherCase_ShowsNoPreset()
        {
            var screen = Show(typeof(Mosaic));
            var shaderPreset = screen.Selector.ShaderPreset!;
            shaderPreset.TrySavePreset("Mine");
            var mosaic = screen.Mosaic;
            screen.Manager.SetPresetName(mosaic, "mine");

            shaderPreset.RemovePresetCommand.Execute(shaderPreset.CurrentPreset);

            Assert.Null(mosaic.PresetName);
        }

        [AvaloniaFact]
        public void TrySavePreset_WithTheNameOfAFileThatCanNotBeRead_KeepsTheFileAndShowsTheWarning()
        {
            presetsRoot.File(Path.Combine(nameof(MosaicModel), "Warm.json"), "{");
            var screen = Show(typeof(Mosaic));

            Assert.False(screen.Selector.ShaderPreset!.TrySavePreset("warm"));

            Assert.Equal("The preset \"warm\" exists.", screen.Selector.ShaderPreset.NameWarning);
            Assert.Equal("{", File.ReadAllText(FileOf("Warm")));
        }

        [AvaloniaTheory]
        [InlineData("nul")]
        [InlineData("CON")]
        [InlineData("com1.warm")]
        public void TrySavePreset_WithANameOfWindows_ShowsTheWarning(string name)
        {
            var screen = Show(typeof(Mosaic));

            Assert.False(screen.Selector.ShaderPreset!.TrySavePreset(name));

            Assert.Equal($"Windows does not allow the name \"{name}\".", screen.Selector.ShaderPreset.NameWarning);
            Assert.Equal("Tiles", screen.ShownName);
        }

        [AvaloniaTheory]
        [InlineData("Null")]
        [InlineData("Contrast")]
        public void TrySavePreset_WithANameThatStartsLikeAWindowsName_Saves(string name)
        {
            var screen = Show(typeof(Mosaic));

            Assert.True(screen.Selector.ShaderPreset!.TrySavePreset(name));
            Assert.True(File.Exists(FileOf(name)));
        }

        [AvaloniaFact]
        public void Save_AfterTheSelectorIsRemoved_ChangesNothingInItsShaderPreset()
        {
            var screen = Show(typeof(Mosaic));
            var shaderPreset = screen.Selector.ShaderPreset!;
            var groups = shaderPreset.Groups;
            var changes = 0;
            shaderPreset.PropertyChanged += (_, _) => changes++;
            screen.Window.Content = null;
            Dispatcher.UIThread.RunJobs();

            screen.Provider.GetRequiredService<PresetRepository>().TrySave(screen.Manager.ManagerData.Items[0].ToModel(), "Mine");

            Assert.Same(groups, shaderPreset.Groups);
            Assert.Equal(0, changes);
        }

        [AvaloniaFact]
        public void Groups_WithAUserFileOfAFactoryName_HoldTheFactoryPresetOnlyAndItHasNoMinus()
        {
            var mosaic = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Mosaic));
            new PresetFiles(presetsRoot.Path).Write(mosaic.ToModel(), "Dots");
            var screen = Show(typeof(Mosaic));

            var item = Assert.Single(Assert.Single(screen.Selector.ShaderPreset!.Groups).Items, item => item.Text == "Dots");

            Assert.False(screen.Selector.ShaderPreset.CanRemove((Preset)item.Value!));
            Assert.Null(MinusOf(OpenEntryOf(screen, "Dots")));
            Assert.True(File.Exists(FileOf("Dots")));
        }

        [AvaloniaFact]
        public void IsModified_AfterANewPresetOfTheSameNameOnAnotherCard_ComparesWithTheNewPreset()
        {
            var screen = Show(typeof(Mosaic));
            screen.Manager.AddItem(typeof(Mosaic));
            Dispatcher.UIThread.RunJobs();
            var selectors = screen.View.GetVisualDescendants().OfType<SelectorPreset>().ToList();
            var first = selectors[0].ShaderPreset!;
            var second = selectors[1].ShaderPreset!;
            var firstMosaic = screen.Mosaic;
            var secondMosaic = (Mosaic)screen.Manager.ManagerData.Items[1];
            first.TrySavePreset("Warm");
            second.RemovePresetCommand.Execute(first.CurrentPreset);
            secondMosaic.Roundness.Value = 0.5f;
            Assert.True(second.TrySavePreset("Warm"));

            screen.Manager.UndoManager.RecordAsOneStep(firstMosaic, () => firstMosaic.Roundness.Value = 0f);
            Dispatcher.UIThread.RunJobs();
            Assert.True(first.IsModified);

            screen.Manager.UndoManager.RecordAsOneStep(firstMosaic, () => firstMosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();
            Assert.False(first.IsModified);
        }

        [AvaloniaFact]
        public void CanRemove_OnAFactoryPreset_IsFalse()
        {
            var screen = Show(typeof(Mosaic));

            Pick(screen, "Dots");
            screen.Selector.Toggle.Open();
            Dispatcher.UIThread.RunJobs();

            var shaderPreset = screen.Selector.ShaderPreset!;
            Assert.False(shaderPreset.CanRemove(shaderPreset.CurrentPreset!));
        }

        [AvaloniaFact]
        public void SavePresetEntry_OnATransformTextureCard_OpensTheSelectorAndPutsTheFocusInTheField()
        {
            var screen = Show(typeof(TransformTexture));

            RunSavePresetEntry(screen);

            Assert.True(screen.Selector.IsVisible);
            Assert.True(screen.Selector.Toggle.IsChecked);
            Assert.True(screen.Selector.NewName.IsFocused);
            Assert.Equal("New Preset", screen.Selector.NewName.SelectedText);
        }

        [AvaloniaFact]
        public void SavePresetEntry_ThenAName_WritesTheFileAndKeepsTheSelectorVisible()
        {
            var screen = Show(typeof(TransformTexture));

            RunSavePresetEntry(screen);
            TopLevel.GetTopLevel(screen.Selector.NewName)!.KeyTextInput("Mine");
            TestServiceProviderFactory.Pump();
            PressEnter(screen);

            Assert.Equal(new[] { "Mine" }, screen.Files.Read(typeof(TransformTextureModel)).Select(preset => preset.Name));
            Assert.False(screen.Selector.Toggle.IsChecked);
            Assert.True(screen.Selector.IsVisible);
        }

        [AvaloniaFact]
        public void SavePresetEntry_ThenAClose_WritesNoFileAndKeepsTheSelectorVisible()
        {
            var screen = Show(typeof(TransformTexture));

            RunSavePresetEntry(screen);
            screen.Selector.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(screen.Files.Read(typeof(TransformTextureModel)));
            Assert.True(screen.Selector.IsVisible);
        }

        [AvaloniaFact]
        public void Selector_OnANewMosaic_HasTheLookOfAComboBoxCaptioned()
        {
            var screen = Show(typeof(Mosaic));
            var combo = new ComboBoxCaptioned { Caption = "Mode", ItemsSource = new[] { "Tiles" }, SelectedItem = "Tiles" };
            windows.Add(new Window { Content = combo, Width = 400, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();

            var toggle = screen.Selector.Toggle;
            Assert.Single(toggle.GetVisualDescendants().OfType<Chevron>());
            Assert.Equal("Preset", toggle.FindAncestorOfType<ContentCaptioned>()!.Caption);
            Assert.Equal(combo.GetVisualDescendants().OfType<ComboBox>().Single().Bounds.Height, toggle.Bounds.Height);
        }

        // Turns the wheel over the box of the selector. Up is a positive delta.
        private static void WheelOverBox(Screen screen, double delta, RawInputModifiers modifiers)
        {
            screen.Window.Settle();
            PointerInput.Wheel(screen.Window, PointerInput.CenterOf(screen.Window, screen.Selector.Toggle), new Vector(0, delta), modifiers);
            TestServiceProviderFactory.Pump();
        }

        private static List<string> NamesOf(Screen screen) =>
            screen.Selector.ShaderPreset!.Groups.SelectMany(group => group.Items).Select(item => item.Text).ToList();

        [AvaloniaFact]
        public void Wheel_CtrlDownThenUp_AppliesTheNextPresetAndThenTheOneBefore()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var names = NamesOf(screen);
            var steps = screen.Manager.UndoManager.StepCount;

            WheelOverBox(screen, -1, RawInputModifiers.Control);
            Assert.Equal(names[names.IndexOf("Dots") + 1], screen.ShownName);
            Assert.Equal(screen.ShownName, screen.Mosaic.PresetName);

            WheelOverBox(screen, 1, RawInputModifiers.Control);
            Assert.Equal("Dots", screen.ShownName);
            Assert.Equal(steps + 2, screen.Manager.UndoManager.StepCount);
            Assert.False(screen.Selector.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Wheel_Plain_KeepsThePreset()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");

            WheelOverBox(screen, -1, RawInputModifiers.None);

            Assert.Equal("Dots", screen.ShownName);
        }

        [AvaloniaFact]
        public void Wheel_CtrlUpAtTheFirstPreset_KeepsTheChangedValues()
        {
            var screen = Show(typeof(Mosaic));
            var first = NamesOf(screen)[0];
            Pick(screen, first);
            var mosaic = screen.Mosaic;
            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.37f);
            Dispatcher.UIThread.RunJobs();

            WheelOverBox(screen, 1, RawInputModifiers.Control);

            Assert.Equal(first + "*", screen.ShownName);
            Assert.Equal(0.37f, mosaic.Roundness.Value);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWhileTheListIsOpen_KeepsThePreset()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            screen.Selector.Toggle.Open();

            WheelOverBox(screen, -1, RawInputModifiers.Control);

            Assert.Equal("Dots", screen.ShownName);
        }

        [AvaloniaFact]
        public void Wheel_CtrlWithNoPreset_AppliesTheFirstPreset()
        {
            var screen = Show(typeof(Mosaic));
            TypeNewName(screen, "Mine");
            ClickAdd(screen);
            ClickMinus(screen, "Mine");
            screen.Selector.Toggle.IsChecked = false;

            WheelOverBox(screen, -1, RawInputModifiers.Control);

            Assert.Equal(NamesOf(screen)[0], screen.ShownName);
        }
    }
}
