// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Assignment;

// The entries of the modulator assign menu, built on a real filter value and real modulators, and the assign popup of a real
// filter view: its entries, its assigned entry, and what a click does.
public class ModulatorOutputChoiceTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // A Blur filter with a Random modulator (one output) and an FFT modulator (four outputs).
    private static (Blur Blur, IModulator Random, IModulator Fft) CreateBlurWithModulators()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(RandomModulator));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));

        var items = blur.ModulatorManager.ManagerData.Items;
        return (blur, items.OfType<RandomModulator>().Single(), items.OfType<FFTModulator>().Single());
    }

    private static List<ModulatorOutputSelection> Selections(params IModulator[] modulators) =>
        modulators.SelectMany(m => m.Outputs.Select(o => new ModulatorOutputSelection(m, o))).ToList();

    private static ModulatorOutputChoice Entry(IReadOnlyList<ModulatorOutputChoice> entries, IModulator modulator, string outputName) =>
        entries.Single(r => r.Selection is not null && r.Selection.Modulator == modulator && r.Selection.Output.Name == outputName);

    private static void Bind(IModulatorBindable bindable, IModulator modulator, string outputName) =>
        bindable.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.Single(o => o.Name == outputName)));

    [AvaloniaFact]
    public void Build_TwoModulators_ListsOneEntryPerOutputAndUnassignLast()
    {
        var (blur, random, fft) = CreateBlurWithModulators();
        var selections = Selections(random, fft);

        var entries = ModulatorOutputChoice.Build(selections, blur.Radius);

        Assert.Equal(
            new[] { "Random Value", "FFT Bass", "FFT LowerMid", "FFT HigherMid", "FFT High", "Unassign" },
            entries.Select(r => r.Label).ToArray());
        Assert.Equal<ModulatorOutputSelection?>(selections, entries.Take(selections.Count).Select(r => r.Selection));
        Assert.Null(entries[^1].Selection);
    }

    [AvaloniaFact]
    public void ForBindable_ABindableThatRefusesAnOutput_LeavesItOut()
    {
        var (blur, _, _) = CreateBlurWithModulators();
        blur.ModulatorManager.Edits.AddItem(typeof(RedisBoolModulator));
        var refused = blur.ModulatorManager.ManagerData.Items.OfType<RedisBoolModulator>().Single();

        var entries = ModulatorOutputChoice.ForBindable(blur.ModulatorManager.ManagerData.Items, blur.Radius);

        Assert.Equal(
            new[] { "Random Value", "FFT Bass", "FFT LowerMid", "FFT HigherMid", "FFT High", "Unassign" },
            entries.Select(r => r.Label).ToArray());
        Assert.DoesNotContain(entries, r => r.Selection is not null && r.Selection.Modulator == refused);
    }

    [AvaloniaFact]
    public void ForBindable_NoBindable_GivesEveryOutput()
    {
        var (blur, random, fft) = CreateBlurWithModulators();
        blur.ModulatorManager.Edits.AddItem(typeof(RedisBoolModulator));
        var redisBool = blur.ModulatorManager.ManagerData.Items.OfType<RedisBoolModulator>().Single();

        var entries = ModulatorOutputChoice.ForBindable(blur.ModulatorManager.ManagerData.Items, null);

        Assert.Equal<ModulatorOutputSelection?>(
            Selections(random, fft, redisBool),
            entries.Take(entries.Count - 1).Select(r => r.Selection));
    }

    [AvaloniaFact]
    public void Build_AnAddressedOutput_ShowsItsAddressInTheLabel()
    {
        var (blur, _, _) = CreateBlurWithModulators();
        blur.ModulatorManager.Edits.AddItem(typeof(RedisFloatModulator));
        var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisFloatModulator>().Single();
        modulator.Registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
        var address = (RedisAddress)modulator.Registry.AddressManager.SelectedItem;
        address.Value = "cmix:speed";
        modulator.SelectedAddress = address;

        var entries = ModulatorOutputChoice.Build(Selections(modulator), blur.Radius);

        Assert.EndsWith(" cmix:speed", entries[0].Label);
    }

    [AvaloniaFact]
    public void ABoolAddressedOutput_BoundToPlaying_ShowsItsAddressAndIsAssigned()
    {
        var provider = TestServiceProviderFactory.Create();
        var player = (VideoPlayer)provider.GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));
        player.ModulatorManager.Edits.AddItem(typeof(RedisBoolModulator));
        var modulator = player.ModulatorManager.ManagerData.Items.OfType<RedisBoolModulator>().Single();
        modulator.Registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
        var address = (RedisAddress)modulator.Registry.AddressManager.SelectedItem;
        address.Value = "cmix:play";
        modulator.SelectedAddress = address;
        Bind(player.Playing, modulator, "Value");

        var entries = ModulatorOutputChoice.Build(Selections(modulator), player.Playing);

        Assert.EndsWith(" cmix:play", entries[0].Label);
        Assert.True(entries[0].IsAssigned);
    }

    [AvaloniaFact]
    public void AnIntAddressedOutput_BoundToSamples_ShowsItsAddressAndIsAssigned()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(RedisIntModulator));
        var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisIntModulator>().Single();
        modulator.Registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
        var address = (RedisAddress)modulator.Registry.AddressManager.SelectedItem;
        address.Value = "cmix:samples";
        modulator.SelectedAddress = address;
        Bind(blur.Samples, modulator, "Value");

        var entries = ModulatorOutputChoice.Build(Selections(modulator), blur.Samples);

        Assert.EndsWith(" cmix:samples", entries[0].Label);
        Assert.True(entries[0].IsAssigned);
    }

    [AvaloniaFact]
    public void AnAddressedOutput_WithoutASelection_ShowsValueInTheLabel()
    {
        var (blur, _, _) = CreateBlurWithModulators();
        blur.ModulatorManager.Edits.AddItem(typeof(RedisFloatModulator));
        var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisFloatModulator>().Single();

        var entries = ModulatorOutputChoice.Build(Selections(modulator), blur.Radius);

        Assert.EndsWith(" Value", entries[0].Label);
    }

    private static string[] LabelsOf(IModulator modulator) =>
        modulator.Outputs.Select(output => ModulatorOutputChoice.LabelOf(modulator, output)).ToArray();

    [AvaloniaFact]
    public void LabelOf_DefaultNamesInChineseThenInEnglish_HasTheWordsOfTheLanguage()
    {
        var (_, random, fft) = CreateBlurWithModulators();

        LanguageScope.ChangeTwoTimes(
            () =>
            {
                Assert.Equal(["随机 数值"], LabelsOf(random));
                Assert.Equal(["FFT 低频", "FFT 中低频", "FFT 中高频", "FFT 高频"], LabelsOf(fft));
            },
            () =>
            {
                Assert.Equal(["Random Value"], LabelsOf(random));
                Assert.Equal(["FFT Bass", "FFT LowerMid", "FFT HigherMid", "FFT High"], LabelsOf(fft));
            });
    }

    [AvaloniaTheory]
    [InlineData("Random Modulator.001", "Random Modulator.001 Value", "随机调制器.001 数值")]
    [InlineData("Blur", "Blur Value", "Blur 数值")]
    [InlineData("Random", "Random Value", "Random 数值")]
    [InlineData("Wind Modulator", "Wind Value", "Wind 数值")]
    public void LabelOf_ACopyOrATypedName_TranslatesOnlyTheDefaultName(string name, string english, string chinese)
    {
        var (_, random, _) = CreateBlurWithModulators();
        random.Name.Value = name;

        Assert.Equal([english], LabelsOf(random));
        LanguageScope.RunInChinese(() => Assert.Equal([chinese], LabelsOf(random)));
    }

    // The label of a type in English is its default name with no word Modulator.
    [AvaloniaFact]
    public void LabelOf_EveryTypeInEnglish_IsTheNameOfTheProjectAndTheSavedNameOfTheOutput()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var modulators = typeof(IModulator).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IModulator).IsAssignableFrom(type))
            .Select(type => (IModulator)factory.Create(type))
            .ToList();
        Assert.True(modulators.Count > 5, $"Only {modulators.Count} types were found. The search is broken.");

        Assert.All(modulators, modulator =>
        {
            var defaultName = TypeDisplayName.DefaultNameOf(modulator.GetType());
            var name = defaultName.Replace(" Modulator", string.Empty);
            modulator.Name.Value = defaultName;
            Assert.Equal(modulator.Outputs.Select(output => $"{name} {output.Name}"), LabelsOf(modulator));
        });
    }

    [AvaloniaFact]
    public void LabelOf_ARedisModulatorInChinese_KeepsTheAddress()
    {
        var (blur, _, _) = CreateBlurWithModulators();
        blur.ModulatorManager.Edits.AddItem(typeof(RedisFloatModulator));
        var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisFloatModulator>().Single();

        LanguageScope.RunInChinese(() => Assert.Equal(["Redis 浮点 数值"], LabelsOf(modulator)));

        modulator.Registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
        var address = (RedisAddress)modulator.Registry.AddressManager.SelectedItem;
        address.Value = "Bass";
        modulator.SelectedAddress = address;

        LanguageScope.RunInChinese(() => Assert.Equal(["Redis 浮点 Bass"], LabelsOf(modulator)));
    }

    [AvaloniaFact]
    public void Command_OfAnOutputEntryInChinese_BindsTheSavedNameOfTheOutput()
    {
        var (blur, random, fft) = CreateBlurWithModulators();

        LanguageScope.RunInChinese(() =>
        {
            var entries = ModulatorOutputChoice.Build(Selections(random, fft), blur.Radius);
            entries.Single(entry => entry.Label == "FFT 低频").Command!.Execute(null);
        });

        Assert.Same(fft, blur.Radius.BoundModulator);
        Assert.Equal("Bass", blur.Radius.BoundOutputName);
    }

    [AvaloniaFact]
    public void IsAssigned_ABoundOutput_IsTrueOnlyForThatOutput()
    {
        var (blur, random, fft) = CreateBlurWithModulators();
        Bind(blur.Radius, fft, "Bass");

        var entries = ModulatorOutputChoice.Build(Selections(random, fft), blur.Radius);

        Assert.True(Entry(entries, fft, "Bass").IsAssigned);
        Assert.Single(entries, r => r.IsAssigned);
    }

    [AvaloniaFact]
    public void Command_OfAnOutputEntry_BindsTheModulatorOutput()
    {
        var (blur, random, fft) = CreateBlurWithModulators();
        var entries = ModulatorOutputChoice.Build(Selections(random, fft), blur.Radius);
        var command = Entry(entries, fft, "Bass").Command!;

        Assert.True(command.CanExecute(null));
        command.Execute(null);

        Assert.Same(fft, blur.Radius.BoundModulator);
        Assert.Equal("Bass", blur.Radius.BoundOutputName);
    }

    [AvaloniaFact]
    public void Unassign_InChineseThenInEnglish_HasTheLabelOfTheLanguage()
    {
        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("取消指定", ModulatorOutputChoice.Unassign(null).Label),
            () => Assert.Equal("Unassign", ModulatorOutputChoice.Unassign(null).Label));
    }

    [AvaloniaFact]
    public void Unassign_CannotExecuteWhenNothingIsBound_AndClearsTheBinding()
    {
        var (blur, random, fft) = CreateBlurWithModulators();
        var unassign = ModulatorOutputChoice.Build(Selections(random, fft), blur.Radius)[^1];

        Assert.Equal("Unassign", unassign.Label);
        Assert.False(unassign.IsAssigned);
        Assert.False(unassign.Command!.CanExecute(null));

        Bind(blur.Radius, random, "Value");
        Assert.True(unassign.Command.CanExecute(null));

        unassign.Command.Execute(null);

        Assert.Null(blur.Radius.BoundModulator);
        Assert.Null(blur.Radius.BoundOutputName);
        Assert.False(unassign.Command.CanExecute(null));
    }

    [AvaloniaFact]
    public void Build_NoBindable_AssignsNoEntryAndGivesNoCommand()
    {
        var (_, random, fft) = CreateBlurWithModulators();

        var entries = ModulatorOutputChoice.Build(Selections(random, fft), null);

        Assert.DoesNotContain(entries, r => r.IsAssigned);
        Assert.All(entries.Where(r => r.Selection is not null), r => Assert.Null(r.Command));
        Assert.False(entries[^1].Command!.CanExecute(null));
        entries[^1].Command!.Execute(null);
    }

    private (Blur Blur, FFTModulator Fft, Window Window, ButtonModulatorAssign Button) Show()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(RandomModulator));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));

        var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 800 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Amount);
        return (blur, blur.ModulatorManager.ManagerData.Items.OfType<FFTModulator>().Single(), window, button);
    }

    private static FlyoutBase FlyoutOf(ButtonModulatorAssign button) => button.FindControl<Button>("assignButton")!.Flyout!;

    private static List<MenuItem> Open(Window window, ButtonModulatorAssign button)
    {
        FlyoutOf(button).ShowAt(button.FindControl<Button>("assignButton")!);
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single().GetVisualDescendants().OfType<MenuItem>().ToList();
    }

    private static MenuItem Entry(List<MenuItem> entries, string header) => entries.Single(r => Equals(r.Header, header));

    [AvaloniaFact]
    public void AssignPopup_ListsTheOutputsAndUnassign_InAPopupFrameWithTheTitle()
    {
        var (_, _, window, button) = Show();

        var entries = Open(window, button);

        Assert.Equal(
            ["Random Value", "FFT Bass", "FFT LowerMid", "FFT HigherMid", "FFT High", "Unassign"],
            entries.Select(r => r.Header).ToArray());
        Assert.All(entries, entry => Assert.NotNull(entry.FindAncestorOfType<PopupFrame>()));
        Assert.Equal("Assign Modulator", PopupTitle.GetText(entries[0].FindAncestorOfType<PopupFrame>()!));
    }

    [AvaloniaFact]
    public void Open_ThePopupWithNothingBound_HasNoCheckedEntryAndADisabledUnassign()
    {
        var (_, _, window, button) = Show();

        var entries = Open(window, button);

        Assert.DoesNotContain(entries, r => r.Classes.Contains(":checked"));
        Assert.False(Entry(entries, "Unassign").IsEffectivelyEnabled);
        Assert.True(Entry(entries, "FFT Bass").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Click_AnOutputInThePopup_BindsItAndClosesThePopup()
    {
        var (blur, fft, window, button) = Show();
        var entries = Open(window, button);

        PointerInput.Click(window, Entry(entries, "FFT Bass"), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.Same(fft, blur.Amount.BoundModulator);
        Assert.Equal("Bass", blur.Amount.BoundOutputName);
        Assert.False(FlyoutOf(button).IsOpen);
    }

    [AvaloniaFact]
    public void Open_ThePopupAgain_MarksTheAssignedEntryAndUnassignClearsIt()
    {
        var (blur, _, window, button) = Show();
        PointerInput.Click(window, Entry(Open(window, button), "FFT Bass"), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        var entries = Open(window, button);

        Assert.True(Entry(entries, "FFT Bass").Classes.Contains(":checked"));
        Assert.False(Entry(entries, "Random Value").Classes.Contains(":checked"));
        Assert.True(Entry(entries, "Unassign").IsEffectivelyEnabled);

        PointerInput.Click(window, Entry(entries, "Unassign"), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.Null(blur.Amount.BoundModulator);
        Assert.False(FlyoutOf(button).IsOpen);
    }

    [AvaloniaFact]
    public void AssignPopup_Open_UsesThePlaceOfPopupAnchoring()
    {
        var (_, _, window, button) = Show();

        Open(window, button);

        Assert.Equal(PlacementMode.Custom, ((PopupFlyoutBase)FlyoutOf(button)).Placement);
    }

    [AvaloniaFact]
    public void Open_ThePopupAfterAnAdd_ShowsTheNewModulator()
    {
        var (blur, _, window, button) = Show();
        var before = Open(window, button).Count;
        FlyoutOf(button).Hide();
        Dispatcher.UIThread.RunJobs();

        blur.ModulatorManager.Edits.AddItem(typeof(RandomModulator));
        var entries = Open(window, button);

        Assert.Equal(before + 1, entries.Count);
    }
}
