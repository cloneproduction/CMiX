// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Areas;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Text;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Paths;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Panels;
using CMiX.UI.Popups.Input;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.Popups.Placement;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Wheel;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // Renders each positioned control with Skia at each place and compares the pixels at its four corners with a Button at the same place.
    // The coverage of a pixel is the share of the control in it. Two renders on two backgrounds give it, whatever the color of the control.
    public class CornerPixelTests
    {
        private const double Wide = 120;
        private const double FillerWidth = 60;
        private const double Inset = 8;
        private const int Block = 3;
        private const double Tolerance = 0.1;
        // At a square joint Avalonia leaves about 19% background in the outer pixel. Two pixels above this share are both covered.
        private const double Covered = 0.8;
        // Anti-aliasing moves a channel by up to 6. A fill over the arc of a line moves it by about 50.
        private const int ColorTolerance = 16;
        private static readonly Color BackgroundOne = Color.FromRgb(255, 0, 255);
        private static readonly Color BackgroundTwo = Color.FromRgb(0, 255, 0);
        private static readonly string[] Items = ["A", "B", "C"];

        // ColumnMiddle is only a reference: a Button there has no round corner.
        private enum Place { All, ColumnFirst, ColumnLast, RowFirst, RowLast, ColumnMiddle }

        private enum Corner { TopLeft, TopRight, BottomRight, BottomLeft }

        private sealed record PlaceCheck(Place Target, Place Reference);

        private sealed record Case(string Name, Func<Control> Create, Action<Window, Control> Prepare, PlaceCheck[] Places);

        // The coverage of each pixel of a corner block, and its color on BackgroundOne.
        private sealed record Measured(Size Size, Dictionary<Corner, double[]> Blocks, Dictionary<Corner, Color[]> Colors);

        private sealed class ColorValue
        {
            public string Value { get; set; } = "#FFFF8000";
        }

        // The corners that fail today, with the reason. A listed corner that passes fails the test.
        private static readonly (string Control, Place Place, string Corners, string Reason)[] Allowed =
        {
        };

        private static readonly PlaceCheck[] EveryPlace = Enum.GetValues<Place>().Where(place => place != Place.ColumnMiddle).Select(place => new PlaceCheck(place, place)).ToArray();

        private static readonly Case[] Cases =
        [
            AtRest("Button", () => new Button { Width = Wide }),
            AtRest("ButtonCaptioned", () => new ButtonCaptioned { Width = Wide }),
            AtRest("ButtonMomentary", () => new ButtonMomentary { Width = Wide }),
            AtRest("ButtonIcon Raised", () => Raised(new ButtonIcon { IconKey = "Add" })),
            AtRest("ToggleButtonPopup", () => new ToggleButtonPopup { Content = "Add", Width = Wide, PopupContent = new TextBlock { Text = "A" } }),
            Opened("ToggleButtonPopup open", () => new ToggleButtonPopup { Content = "Add", Width = Wide, PopupContent = new TextBlock { Text = "A" } }),
            AtRest("BorderPositioned", () => new BorderPositioned { Width = Wide, Height = 24, Background = Brushes.Gray, BorderBrush = Brushes.White }),
            AtRest("ToggleButton", () => new ToggleButton { Width = Wide }),
            AtRest("ToggleButtonIconBoxed", () => new ToggleButton { Width = Wide, Theme = Theme("ToggleButtonIconBoxed"), Content = new AppIcon { IconKey = "Swap" } }),
            AtRest("ToggleButtonPause", () => new ToggleButton { Width = Wide, Theme = Theme("ToggleButtonPause") }),
            AtRest("ToggleButtonPopupSurface", () => new ToggleButton { Width = Wide, Theme = Theme("ToggleButtonPopupSurface"), Content = "Add" }),
            Opened("ToggleButtonPopupSurface open", () => new ToggleButton { Width = Wide, Theme = Theme("ToggleButtonPopupSurface"), Content = "Add", Classes = { TogglePopup.DropdownClass } }),
            AtRest("ToggleButtonColor", () => new ToggleButton { Width = Wide, Height = 24, Theme = Theme("ToggleButtonColor"), Background = Brushes.Orange }),
            AtRest("RadioButton", () => new RadioButton { Width = Wide, Content = "A" }),
            AtRest("TextBox", () => new TextBox { Width = Wide }),
            AtRest("TextBoxKeyGesture", () => new TextBoxKeyGesture { Width = Wide, Gesture = new KeyGesture(Key.S, KeyModifiers.Control) }),
            AtRest("TextBoxIP", () => new TextBoxIP { Width = Wide, Caption = string.Empty }),
            AtRest("DragValue", () => new DragValue { Width = Wide }),
            AtRest("DragValueInlineCaption", () => new DragValue { Width = Wide, Theme = Theme("DragValueInlineCaption") }),
            Hovered("DragValue pointerover", () => new DragValue { Width = Wide }),
            new("DragValue sub button pointerover", () => new DragValue { Width = Wide }, (window, control) => MovePointerOntoPart(window, control, "SubButton"), EveryPlace),
            new("DragValue add button pressed", () => new DragValue { Width = Wide }, (window, control) => PressPart(window, control, "AddButton"), EveryPlace),
            AtRest("RangeValue", () => new RangeValue { Width = Wide }),
            AtRest("SliderCMiX 0", () => new SliderCMiX { Width = Wide, Minimum = 0, Maximum = 1, Value = 0 }),
            AtRest("SliderCMiX 0.5", () => new SliderCMiX { Width = Wide, Minimum = 0, Maximum = 1, Value = 0.5 }),
            AtRest("SliderCMiX 0.99", () => new SliderCMiX { Width = Wide, Minimum = 0, Maximum = 1, Value = 0.99 }),
            AtRest("ComboBox", () => new ComboBox { Width = Wide, ItemsSource = Items, SelectedIndex = 0 }),
            Opened("ComboBox open", () => new ComboBox { Width = Wide, ItemsSource = Items, SelectedIndex = 0 }),
            AtRest("ComboBoxCMiX", () => new ComboBoxCMiX { Width = Wide, ItemsSource = Items, SelectedIndex = 0 }),
            AtRest("ComboBoxCaptioned", () => new ComboBoxCaptioned { Width = Wide, ItemsSource = Items, SelectedItem = "A" }),
            AtRest("ComboBoxIcon", () => new ComboBox { Theme = Theme("ComboBoxIcon"), ItemsSource = Items, SelectedIndex = 0 }),
            Opened("ComboBoxIcon open", () => new ComboBox { Theme = Theme("ComboBoxIcon"), ItemsSource = Items, SelectedIndex = 0 }),
            AtRest("ComboBoxWithButton", () => new ComboBox { Theme = Theme("ComboBoxWithButton"), ItemsSource = Items, SelectedIndex = 0 }),
            AtRest("ComboBoxPath", () => new ComboBoxPath { Width = Wide, Caption = string.Empty }),
            AtRest("ListBoxCaptioned", () => new ListBoxCaptioned { Width = Wide, ItemsSource = Items, SelectedItem = "A" }),
            AtRest("SelectorColor", () => new SelectorColor { Width = Wide, DataContext = new ColorValue() }),
            AtRest("SelectorAxis3", () => new SelectorAxis3 { Width = Wide, Caption = string.Empty }),
            AtRest("TogglesTextStyle", () => new TogglesTextStyle { Width = Wide, Caption = string.Empty }),
        ];

        public static TheoryData<string> CaseNames()
        {
            var names = new TheoryData<string>();
            foreach (var test in Cases)
                names.Add(test.Name);
            return names;
        }

        private static Case AtRest(string name, Func<Control> create) => new(name, create, (_, _) => { }, EveryPlace);

        private static Case Hovered(string name, Func<Control> create) => new(name, create, MovePointerOnto, EveryPlace);

        // An open dropdown keeps the top corners of its place and loses the bottom ones. The table has no Button place for an open dropdown in a row.
        private static Case Opened(string name, Func<Control> create) =>
            new(name, create, Open,
                [new PlaceCheck(Place.All, Place.ColumnFirst), new PlaceCheck(Place.ColumnFirst, Place.ColumnFirst), new PlaceCheck(Place.ColumnLast, Place.ColumnMiddle)]);

        private static void Open(Window window, Control control)
        {
            if (control is ComboBox combo)
            {
                combo.IsDropDownOpen = true;
                return;
            }

            var toggle = control as ToggleButton ?? control.GetVisualDescendants().OfType<ToggleButton>().First();
            toggle.IsChecked = true;
        }

        private static ControlTheme Theme(string key) => (ControlTheme)Application.Current!.FindResource(key)!;

        private static ButtonIcon Raised(ButtonIcon button)
        {
            ButtonLook.SetSurface(button, ButtonSurface.Raised);
            return button;
        }

        private static void MovePointerOnto(Window window, Control control)
        {
            var origin = control.TranslatePoint(new Point(0, 0), window)!.Value;
            window.MouseMove(new Point(origin.X + control.Bounds.Width / 2, origin.Y + control.Bounds.Height / 2));
            Dispatcher.UIThread.RunJobs();
            Assert.True(control.IsPointerOver, "The headless pointer did not reach the control.");
        }

        private static Point CentreOfPart(Window window, Control control, string name)
        {
            var part = control.GetVisualDescendants().OfType<Control>().First(child => child.Name == name);
            return part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), window)!.Value;
        }

        private static void MovePointerOntoPart(Window window, Control control, string name)
        {
            window.MouseMove(CentreOfPart(window, control, name));
            Dispatcher.UIThread.RunJobs();
        }

        private static void PressPart(Window window, Control control, string name)
        {
            var centre = CentreOfPart(window, control, name);
            window.MouseMove(centre);
            window.MouseDown(centre, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static Button ColumnFiller() => new Button();

        private static Button RowFiller() => new Button { Width = FillerWidth };

        private static Control Arrange(Place place, Control target) => place switch
        {
            Place.ColumnFirst => new StackPanelPositioned { Children = { target, ColumnFiller() } },
            Place.ColumnLast => new StackPanelPositioned { Children = { ColumnFiller(), target } },
            Place.ColumnMiddle => new StackPanelPositioned { Children = { ColumnFiller(), target, ColumnFiller() } },
            Place.RowFirst => Row(target, RowFiller()),
            Place.RowLast => Row(RowFiller(), target),
            _ => target,
        };

        // The first control docks at the left, the last one fills the rest.
        private static DockPanelPositioned Row(Control first, Control last)
        {
            DockPanel.SetDock(first, Dock.Left);
            return new DockPanelPositioned { Children = { first, last } };
        }

        private static Measured Measure(Control target, Place place, Action<Window, Control> prepare)
        {
            var root = Arrange(place, target);
            return Measure(root, () => target, () => NeighboursOf(root, target), prepare);
        }

        // The target and its neighbours are found after the first layout, so a part of a view can be the target.
        private static Measured Measure(Control root, Func<Control> findTarget, Func<IEnumerable<Control>> findNeighbours, Action<Window, Control> prepare)
        {
            Canvas.SetLeft(root, Inset);
            Canvas.SetTop(root, Inset);
            var window = new Window { Width = 320, Height = 160, Content = new Canvas { Children = { root } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var target = findTarget();
            prepare(window, target);
            Dispatcher.UIThread.RunJobs();

            var measured = MeasureIn(window, target, findNeighbours());
            window.Close();
            return measured;
        }

        // The corners of a control in a shown top level: a window, or the root of a popup.
        private static Measured MeasureIn(TopLevel top, Control target, IEnumerable<Control> neighbours)
        {
            var bounds = PixelBoundsOf(target, top);
            var neighbourBounds = neighbours.Select(neighbour => PixelBoundsOf(neighbour, top)).ToList();
            var one = Capture(top, BackgroundOne);
            var two = Capture(top, BackgroundTwo);

            var field = FieldOf(one, two, bounds, neighbourBounds);
            var blocks = Enum.GetValues<Corner>().ToDictionary(corner => corner, corner => CornerBlock(one, two, field, corner));
            var colors = Enum.GetValues<Corner>().ToDictionary(corner => corner, corner => ColorBlock(one, field, corner));
            return new Measured(new Size(field.Width, field.Height), blocks, colors);
        }

        private static PixelRect PixelBoundsOf(Control control, TopLevel top)
        {
            var origin = control.TranslatePoint(new Point(0, 0), top)!.Value;
            return new PixelRect((int)Math.Round(origin.X), (int)Math.Round(origin.Y), (int)Math.Round(control.Bounds.Width), (int)Math.Round(control.Bounds.Height));
        }

        private static IEnumerable<Control> NeighboursOf(Control root, Control target)
        {
            if (root is not Panel panel)
                return [];
            return panel.Children.Where(child => child != target);
        }

        // The field is the part of the control that paints. A caption column without a caption paints nothing.
        // A neighbour overlaps the control by one line, so a pixel inside the bounds of a neighbour is not part of the field.
        // The middle row and the middle column of the field reach its edges, also when the corners are round.
        private static PixelRect FieldOf(Frame one, Frame two, PixelRect bounds, List<PixelRect> neighbours)
        {
            bool Paints(int x, int y) => !neighbours.Any(neighbour => neighbour.Contains(new PixelPoint(x, y))) && Coverage(one, two, x, y) >= 0.5;

            var middleY = bounds.Y + bounds.Height / 2;
            var row = Enumerable.Range(bounds.X, bounds.Width).Where(x => Paints(x, middleY)).ToList();
            if (row.Count == 0)
                return bounds;

            var middleX = (row.First() + row.Last()) / 2;
            var column = Enumerable.Range(bounds.Y, bounds.Height).Where(y => Paints(middleX, y)).ToList();
            return new PixelRect(row.First(), column.First(), row.Last() - row.First() + 1, column.Last() - column.First() + 1);
        }

        private static Measured MeasureButton(Size size, Place place) =>
            Measure(new Button { Width = size.Width, Height = size.Height }, place, (_, _) => { });

        private sealed record Frame(byte[] Pixels, int RowBytes);

        private static Frame Capture(TopLevel top, Color background)
        {
            top.Background = new SolidColorBrush(background);
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            var frame = top.CaptureRenderedFrame() ?? throw new InvalidOperationException("No rendered frame: the test needs the real renderer.");
            using var locked = frame.Lock();
            var pixels = new byte[locked.RowBytes * locked.Size.Height];
            Marshal.Copy(locked.Address, pixels, 0, pixels.Length);
            return new Frame(pixels, locked.RowBytes);
        }

        // The block starts at the corner pixel and goes into the control, row by row.
        private static double[] CornerBlock(Frame one, Frame two, PixelRect bounds, Corner corner)
        {
            var right = corner is Corner.TopRight or Corner.BottomRight;
            var bottom = corner is Corner.BottomRight or Corner.BottomLeft;
            var block = new double[Block * Block];
            for (var row = 0; row < Block; row++)
            {
                for (var column = 0; column < Block; column++)
                {
                    var x = right ? bounds.Right - 1 - column : bounds.X + column;
                    var y = bottom ? bounds.Bottom - 1 - row : bounds.Y + row;
                    block[row * Block + column] = Coverage(one, two, x, y);
                }
            }

            return block;
        }

        // The colors of the same pixels as CornerBlock, on BackgroundOne. The frame is BGRA.
        private static Color[] ColorBlock(Frame one, PixelRect bounds, Corner corner)
        {
            var right = corner is Corner.TopRight or Corner.BottomRight;
            var bottom = corner is Corner.BottomRight or Corner.BottomLeft;
            var block = new Color[Block * Block];
            for (var row = 0; row < Block; row++)
            {
                for (var column = 0; column < Block; column++)
                {
                    var x = right ? bounds.Right - 1 - column : bounds.X + column;
                    var y = bottom ? bounds.Bottom - 1 - row : bounds.Y + row;
                    var offset = y * one.RowBytes + x * 4;
                    block[row * Block + column] = Color.FromRgb(one.Pixels[offset + 2], one.Pixels[offset + 1], one.Pixels[offset]);
                }
            }

            return block;
        }

        // A pixel that shows the background changes with it. A pixel that the control covers does not.
        private static double Coverage(Frame one, Frame two, int x, int y)
        {
            var offset = y * one.RowBytes + x * 4;
            var change = 0;
            for (var channel = 0; channel < 3; channel++)
                change += Math.Abs(one.Pixels[offset + channel] - two.Pixels[offset + channel]);
            return 1 - change / (3.0 * 255);
        }

        private static bool Matches(double[] measured, double[] expected) =>
            measured.Zip(expected).All(pair => IsSamePixel(pair.First, pair.Second));

        // Only for a reference with the brushes of the control: a fill over the round line keeps the coverage and changes the color.
        private static bool MatchesInColor(Measured measured, Measured expected, Corner corner) =>
            Matches(measured.Blocks[corner], expected.Blocks[corner])
            && measured.Colors[corner].Zip(expected.Colors[corner]).All(pair => IsSameColor(pair.First, pair.Second));

        private static bool IsSameColor(Color measured, Color expected) =>
            Math.Abs(measured.R - expected.R) <= ColorTolerance
            && Math.Abs(measured.G - expected.G) <= ColorTolerance
            && Math.Abs(measured.B - expected.B) <= ColorTolerance;

        private static string Line(string name, Measured measured, Measured expected, Corner corner) =>
            $"{name} {corner}: measured {Short(measured.Blocks[corner])} {Hex(measured.Colors[corner])} expected {Short(expected.Blocks[corner])} {Hex(expected.Colors[corner])}";

        private static string Hex(Color[] block) =>
            string.Join("/", block.Chunk(Block).Select(row => string.Join(" ", row.Select(color => $"{color.R:X2}{color.G:X2}{color.B:X2}"))));

        private static bool IsSamePixel(double measured, double expected)
        {
            if (measured >= Covered && expected >= Covered)
                return true;
            return Math.Abs(measured - expected) <= Tolerance;
        }

        private static string Short(double[] block) =>
            string.Join("/", block.Chunk(Block).Select(row => string.Join(" ", row.Select(value => ((int)Math.Round(value * 100)).ToString()))));

        private static bool IsAllowed(string control, Place place, Corner corner) =>
            Allowed.Any(a => a.Control == control && a.Place == place && a.Corners.Split(' ').Contains(corner.ToString()));

        [AvaloniaTheory]
        [MemberData(nameof(CaseNames))]
        public void Render_EachPlace_MatchesTheCornersOfAButton(string name)
        {
            var test = Cases.Single(c => c.Name == name);
            var wrong = new List<string>();
            var stale = new List<string>();
            foreach (var check in test.Places)
            {
                var measured = Measure(test.Create(), check.Target, test.Prepare);
                var expected = MeasureButton(measured.Size, check.Reference);
                foreach (var corner in Enum.GetValues<Corner>())
                {
                    var matches = Matches(measured.Blocks[corner], expected.Blocks[corner]);
                    var line = $"{name} {check.Target} {corner}: measured {Short(measured.Blocks[corner])} expected {Short(expected.Blocks[corner])}";
                    if (!matches && !IsAllowed(name, check.Target, corner))
                        wrong.Add(line);
                    if (matches && IsAllowed(name, check.Target, corner))
                        stale.Add(line);
                }
            }

            Assert.True(wrong.Count == 0, "These corners differ from a Button. Fix the template, or add a line to Allowed with the step that fixes it:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
            Assert.True(stale.Count == 0, "These corners match a Button now. Take them out of Allowed:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        public static TheoryData<string> PanelChoiceNames()
        {
            var names = new TheoryData<string>();
            foreach (var choice in PanelChoice.All)
                names.Add(choice.Name);
            return names;
        }

        // The corners of PanelSide match a plain Border with its surface, its outline and CornerRadiusAll, whatever the choice shows.
        [AvaloniaTheory]
        [MemberData(nameof(PanelChoiceNames))]
        public void Render_PanelSide_MatchesTheCornersOfABorder(string choiceName)
        {
            var provider = TestServiceProviderFactory.Create();
            var viewModel = provider.GetRequiredService<Main>();
            provider.GetRequiredService<CMiX.Core.ControlRegistry>().ActivateAll();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            ((Composition)viewModel.Project.CompositionManager.SelectedItem).LayerManager.AddItem(typeof(Layer));
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            var choice = PanelChoice.All.Single(c => c.Name == choiceName);
            var panel = new PanelSide { Width = 200, Height = 140, Choices = PanelChoice.All, Choice = choice, Context = viewModel };

            var measured = Measure(panel, Place.All, (_, _) => TestServiceProviderFactory.Pump());
            var expected = Measure(PlainPanelSide(measured.Size), Place.All, (_, _) => { });

            var wrong = Enum.GetValues<Corner>()
                .Where(corner => !MatchesInColor(measured, expected, corner))
                .Select(corner => Line($"PanelSide {choiceName}", measured, expected, corner))
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a plain Border:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        private const int LayerCount = 20;
        private const int ScrollStep = 3;
        private const int ScrollSteps = 7;

        // The choices whose scrolled list reaches the bottom edge of the panel. Under the list of Tabs is the master beat.
        public static TheoryData<string> ScrolledChoiceNames() => new() { "Tree", "Assets", "Inspector", "Project" };

        // A composition of many layers. The tree selects every entry and hides the key hints, the inspector shows the first layer.
        private static PanelSide LongPanelSide(PanelChoice choice)
        {
            var provider = TestServiceProviderFactory.Create();
            var viewModel = provider.GetRequiredService<Main>();
            provider.GetRequiredService<CMiX.Core.ControlRegistry>().ActivateAll();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            for (var i = 0; i < LayerCount; i++)
                composition.LayerManager.AddItem(typeof(Layer));
            var tree = viewModel.ProjectTree;
            TestServiceProviderFactory.ExpandAll(tree);
            tree.Interface.ShowKeyHints = false;
            var layerNode = tree.CompositionNodes()[0].Children[0].Children[0];
            tree.SelectedNode = layerNode;
            tree.Inspect(layerNode);
            if (choice == PanelChoice.Tree)
            {
                foreach (var node in AllNodes(tree.Roots))
                    tree.AddToSelection(node);
            }

            return new PanelSide { Width = 200, Height = 140, Choices = PanelChoice.All, Choice = choice, Context = viewModel };
        }

        private static IEnumerable<CMiX.Studio.Avalonia.Tree.Nodes.TreeNode> AllNodes(IEnumerable<CMiX.Studio.Avalonia.Tree.Nodes.TreeNode> nodes) =>
            nodes.SelectMany(node => AllNodes(node.Children).Prepend(node));

        private static ScrollViewer? LongestScrollerOf(Control panel) =>
            panel.GetVisualDescendants().OfType<ScrollViewer>()
                .Where(scroller => scroller.IsEffectivelyVisible && scroller.Extent.Height > scroller.Viewport.Height + 1)
                .OrderByDescending(scroller => scroller.Extent.Height)
                .FirstOrDefault();

        // The list is longer than the panel and scrolled to the middle, then a step further, so an entry edge and an entry fill pass under the bottom corners.
        [AvaloniaTheory]
        [MemberData(nameof(ScrolledChoiceNames))]
        public void Render_PanelSideScrolled_MatchesTheCornersOfABorder(string choiceName)
        {
            var choice = PanelChoice.All.Single(c => c.Name == choiceName);
            var wrong = new List<string>();
            var scrolls = false;
            for (var step = 0; step < ScrollSteps; step++)
            {
                var offset = step * ScrollStep;
                var measured = Measure(LongPanelSide(choice), Place.All, (_, panel) =>
                {
                    TestServiceProviderFactory.Pump();
                    var scroller = LongestScrollerOf(panel);
                    if (scroller == null)
                        return;
                    scrolls = true;
                    var middle = Math.Floor((scroller.Extent.Height - scroller.Viewport.Height) / 2);
                    scroller.Offset = new Vector(0, middle + offset);
                    TestServiceProviderFactory.Pump();
                });
                var expected = Measure(PlainPanelSide(measured.Size), Place.All, (_, _) => { });
                wrong.AddRange(Enum.GetValues<Corner>()
                    .Where(corner => !MatchesInColor(measured, expected, corner))
                    .Select(corner => Line($"PanelSide {choiceName} scrolled +{offset}", measured, expected, corner)));
            }

            Assert.True(scrolls, $"PanelSide {choiceName}: the content is not longer than the panel.");
            Assert.True(wrong.Count == 0, "These corners differ from a plain Border:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        private static Border PlainPanelSide(Size size) => new()
        {
            Width = size.Width,
            Height = size.Height,
            Background = (IBrush)Application.Current!.FindResource("SurfaceSideBrush")!,
            BorderBrush = (IBrush)Application.Current!.FindResource("OutlinePanelBrush")!,
            BorderThickness = (Thickness)Application.Current!.FindResource("OutlineThickness")!,
            CornerRadius = (CornerRadius)Application.Current!.FindResource("CornerRadiusAll")!,
        };

        private sealed record CardCase(string Name, Func<Control> Create, Action<Window, Control> Prepare);

        private static readonly CardCase[] Cards =
        [
            new("closed", () => WithOpaqueBand(ClosedCard("Card")), (_, _) => { }),
            new("open", () => WithOpaqueBand(OpenCard("Card")), (_, _) => { }),
            new("open header pointerover", () => WithOpaqueBand(OpenCard("Card")), MovePointerOntoHeader),
            new("holds cards", () => WithOpaqueBand(CardOfCards()), (_, _) => { }),
        ];

        public static TheoryData<string> CardNames()
        {
            var names = new TheoryData<string>();
            foreach (var card in Cards)
                names.Add(card.Name);
            return names;
        }

        private static ExpanderIndented Card(string header, Control content) =>
            new() { Width = Wide, Header = header, Content = content };

        private static ExpanderIndented OpenCard(string header) => Card(header, new Border { Height = 40 });

        private static ExpanderIndented ClosedCard(string header)
        {
            var card = OpenCard(header);
            card.IsExpanded = false;
            return card;
        }

        // The band of a header is almost transparent, so the test paints the header of the measured card opaque to see its shape.
        private static ExpanderIndented WithOpaqueBand(ExpanderIndented card)
        {
            card.Name = "measuredCard";
            foreach (var state in new[] { ":unchecked", ":checked" })
            {
                card.Styles.Add(new Style(x => x.OfType<ExpanderIndented>().Name("measuredCard").Template()
                    .OfType<ToggleButton>().Class(state).Template().Is<Border>().Name("mainBorder"))
                {
                    Setters = { new Setter(Border.BackgroundProperty, Brushes.Gray) },
                });
            }
            return card;
        }

        // The cards fill the content of a card with no padding, so the last one lies on its bottom edge.
        private static ExpanderIndented CardOfCards()
        {
            var card = Card("Outer", new StackPanel { Children = { OpenCard("Open"), ClosedCard("Closed") } });
            card.Padding = new Thickness(0);
            return card;
        }

        private static void MovePointerOntoHeader(Window window, Control card) =>
            MovePointerOnto(window, card.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "PART_toggle"));

        // A card of ExpanderIndented, open or closed, has the corners of a plain Border with CornerRadiusAll.
        [AvaloniaTheory]
        [MemberData(nameof(CardNames))]
        public void Render_ExpanderIndented_MatchesTheCornersOfABorder(string cardName)
        {
            var card = Cards.Single(c => c.Name == cardName);

            var measured = Measure(card.Create(), Place.All, card.Prepare);
            var expected = Measure(PlainCard(measured.Size), Place.All, (_, _) => { });

            var wrong = Enum.GetValues<Corner>()
                .Where(corner => !Matches(measured.Blocks[corner], expected.Blocks[corner]))
                .Select(corner => $"ExpanderIndented {cardName} {corner}: measured {Short(measured.Blocks[corner])} expected {Short(expected.Blocks[corner])}")
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a plain Border:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        // The target is the card, or its header when only the header has the shape to measure.
        private sealed record ItemCardCase(string Name, Func<Expander> Create, Func<Expander, Control> FindTarget, Action<Window, Control> Prepare, Func<Size, Border> Expected);

        private static readonly ItemCardCase[] ItemCards =
        [
            new("closed", ClosedItemCard, card => card, (_, _) => { }, PlainCard),
            new("open", OpenItemCard, card => card, (_, _) => { }, PlainCard),
            new("open header pointerover", () => WithOpaqueHoverBand(OpenItemCard()), HeaderOf, MovePointerOnto, PlainHeader),
            new("closed header pointerover", () => WithOpaqueHoverBand(ClosedItemCard()), card => card, MovePointerOntoHeader, PlainCard),
        ];

        public static TheoryData<string> ItemCardNames()
        {
            var names = new TheoryData<string>();
            foreach (var card in ItemCards)
                names.Add(card.Name);
            return names;
        }

        // The fill of the card is almost transparent, so the test paints it opaque to see its shape.
        private static Expander OpenItemCard() => new()
        {
            Theme = Theme("ExpanderItem"),
            Width = Wide,
            Header = "Card",
            Content = new Border { Height = 40 },
            Background = Brushes.Gray,
        };

        private static Expander ClosedItemCard()
        {
            var card = OpenItemCard();
            card.IsExpanded = false;
            return card;
        }

        // The hover band lies over the fill of the card, so the test clears the fill and paints the band opaque to see the shape of the band.
        private static Expander WithOpaqueHoverBand(Expander card)
        {
            card.Background = Brushes.Transparent;
            card.Styles.Add(new Style(x => x.OfType<ToggleButton>().Class(":pointerover").Template().Is<Border>().Name("mainBorder"))
            {
                Setters = { new Setter(Border.BackgroundProperty, Brushes.Gray) },
            });
            return card;
        }

        private static Control HeaderOf(Expander card) =>
            card.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "PART_toggle");

        // A card of ExpanderItem, open or closed, has the corners of a plain Border with CornerRadiusAll. The hover band of the header has the corners of its place.
        [AvaloniaTheory]
        [MemberData(nameof(ItemCardNames))]
        public void Render_ExpanderItem_MatchesTheCornersOfABorder(string cardName)
        {
            var card = ItemCards.Single(c => c.Name == cardName);
            var root = card.Create();

            var measured = Measure(root, () => card.FindTarget(root), () => [], card.Prepare);
            var expected = Measure(card.Expected(measured.Size), Place.All, (_, _) => { });

            var wrong = Enum.GetValues<Corner>()
                .Where(corner => !Matches(measured.Blocks[corner], expected.Blocks[corner]))
                .Select(corner => $"ExpanderItem {cardName} {corner}: measured {Short(measured.Blocks[corner])} expected {Short(expected.Blocks[corner])}")
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a plain Border:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        // The header of an open card is the Top of the card: round at the top, square at the bottom.
        private static Border PlainHeader(Size size)
        {
            var radius = ((CornerRadius)Application.Current!.FindResource("CornerRadiusAll")!).TopLeft;
            var header = PlainCard(size);
            header.CornerRadius = new CornerRadius(radius, radius, 0, 0);
            return header;
        }

        private static Border PlainCard(Size size) => new()
        {
            Width = size.Width,
            Height = size.Height,
            Background = Brushes.Gray,
            CornerRadius = (CornerRadius)Application.Current!.FindResource("CornerRadiusAll")!,
        };

        private sealed record PartCase(string Name, Func<Control> CreateView, string PartName, Place Reference);

        // A part of a Studio view sits in a positioned row of the view. It has the corners of a Button at the same place.
        private static readonly PartCase[] ViewParts =
        [
            new("PanelBeat mainBorder", () => new PanelBeat { Width = 2 * Wide }, "mainBorder", Place.RowFirst),
            new("SelectorPrefab comboBox", SelectorPrefabWithASelection, "comboBox", Place.RowFirst),
            new("SelectorPrefab nameBox", SelectorPrefabWithASelection, "nameBox", Place.ColumnMiddle),
            new("SelectorPrefab deleteItemButton", SelectorPrefabWithASelection, "deleteItemButton", Place.RowLast),
        ];

        public static TheoryData<string> PartNames()
        {
            var names = new TheoryData<string>();
            foreach (var part in ViewParts)
                names.Add(part.Name);
            return names;
        }

        private static Control SelectorPrefabWithASelection()
        {
            var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            return new SelectorPrefab { Width = 2 * Wide, DataContext = compositions, ItemsSource = compositions.ManagerData.Items };
        }

        private static Control PartOf(Control view, string name) =>
            view.GetVisualDescendants().OfType<Control>().First(control => control.Name == name);

        // The neighbours are the other controls of the positioned row that holds the part.
        private static IEnumerable<Control> NeighboursInRow(Control part)
        {
            var child = part;
            while (child.GetVisualParent() is Control parent && parent is not IPanelPositioned)
                child = parent;
            if (child.GetVisualParent() is not Panel row)
                return [];
            return row.Children.Where(neighbour => neighbour != child && neighbour.IsVisible);
        }

        [AvaloniaTheory]
        [MemberData(nameof(PartNames))]
        public void Render_APartOfAView_MatchesTheCornersOfAButton(string partName)
        {
            var test = ViewParts.Single(part => part.Name == partName);
            var view = test.CreateView();

            var measured = Measure(view, () => PartOf(view, test.PartName), () => NeighboursInRow(PartOf(view, test.PartName)), (_, _) => { });
            var expected = MeasureButton(measured.Size, test.Reference);

            var wrong = Enum.GetValues<Corner>()
                .Where(corner => !Matches(measured.Blocks[corner], expected.Blocks[corner]))
                .Select(corner => $"{partName} {corner}: measured {Short(measured.Blocks[corner])} expected {Short(expected.Blocks[corner])}")
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a Button:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        // The headless screen is 1920 by 1280. A window of the full height lets a test put a box near the bottom of the screen.
        private const double ScreenHeight = 1280;

        private sealed record OpenedList(Measured Box, Measured List);

        // Opens the list of a ComboBox that is top from the top of the window. The list is in the root of its popup.
        private static OpenedList MeasureOpenedComboBox(double top, PopupSide expectedSide)
        {
            var combo = new ComboBox { Width = Wide, ItemsSource = Items, SelectedIndex = 0 };
            Canvas.SetLeft(combo, Inset);
            Canvas.SetTop(combo, top);
            var window = new Window { Width = 320, Height = ScreenHeight, Content = new Canvas { Children = { combo } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var frame = (Control)combo.GetVisualDescendants().OfType<Popup>().First(popup => popup.Name == "PART_Popup").Child!;
            Assert.Equal(expectedSide, PopupAnchoring.GetJoinedSide(frame));
            var box = MeasureIn(window, combo, []);
            var list = MeasureIn(TopLevel.GetTopLevel(frame)!, frame, []);
            window.Close();
            return new OpenedList(box, list);
        }

        private static IEnumerable<string> Differences(string name, Measured measured, Measured expected) =>
            Enum.GetValues<Corner>()
                .Where(corner => !Matches(measured.Blocks[corner], expected.Blocks[corner]))
                .Select(corner => $"{name} {corner}: measured {Short(measured.Blocks[corner])} expected {Short(expected.Blocks[corner])}");

        // The list above its box: the box keeps its bottom corners, the list keeps its top corners.
        [AvaloniaFact]
        public void Render_AComboBoxListOpenAbove_JoinsTheTopOfTheBoxToTheBottomOfTheList()
        {
            var opened = MeasureOpenedComboBox(ScreenHeight - 60, PopupSide.Top);

            var wrong = Differences("box", opened.Box, MeasureButton(opened.Box.Size, Place.ColumnLast))
                .Concat(Differences("list", opened.List, MeasureButton(opened.List.Size, Place.ColumnFirst)))
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a Button:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        // The list under its box: the box keeps its top corners, the list keeps its bottom corners.
        [AvaloniaFact]
        public void Render_AComboBoxListOpenBelow_JoinsTheBottomOfTheBoxToTheTopOfTheList()
        {
            var opened = MeasureOpenedComboBox(Inset, PopupSide.Bottom);

            var wrong = Differences("box", opened.Box, MeasureButton(opened.Box.Size, Place.ColumnFirst))
                .Concat(Differences("list", opened.List, MeasureButton(opened.List.Size, Place.ColumnLast)))
                .ToList();
            Assert.True(wrong.Count == 0, "These corners differ from a Button:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_NamesAControlAndACornerOfTheTable()
        {
            var corners = Enum.GetNames<Corner>();
            var unknown = Allowed
                .Where(a => !Cases.Any(c => c.Name == a.Control) || a.Corners.Split(' ').Any(corner => !corners.Contains(corner)))
                .Select(a => $"{a.Control} {a.Place} {a.Corners}")
                .ToList();

            Assert.True(unknown.Count == 0, "These lines of Allowed name no control or no corner of the table:" + Environment.NewLine + string.Join(Environment.NewLine, unknown));
        }
    }
}
