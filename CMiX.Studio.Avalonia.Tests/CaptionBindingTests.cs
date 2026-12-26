// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The caption of a control shows the label of its value. A written caption fails this test, unless the control
// is a ContentCaptioned, the view is in Skipped, or the caption is in Allowed with its reason.
// A Modulatable editor, a color selector or a ComboBoxEnumValue takes the label of its value by itself: its row writes a caption only for another text.
public class CaptionBindingTests
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views";

    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Tag = new(@"<([\w:.]+)((?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
    private static readonly Regex Caption = new(@"(?<![\w:.])Caption\s*=\s*""([^""]*)""", RegexOptions.Compiled);

    // The label of the data context, or the label of a value in it.
    private static readonly Regex LabelBinding = new(@"^\{Binding ([\w.]+\.)?Label(, Mode=OneWay)?\}$", RegexOptions.Compiled);

    private const string ColorSelector = "SelectorColor";
    private const string EnumComboBox = "ComboBoxEnumValue";

    private static readonly string[] ModulatableEditors =
    [
        "SliderModulatable",
        "DragValueModulatable",
        "DragValueIntegerModulatable",
        "ToggleButtonModulatable",
        "ButtonMomentaryModulatable",
        "VectorModulatable",
    ];

    private const string NoLabelYet = "The owner sets no label yet.";
    private const string VectorPart = "A vector part has no label.";
    private const string NotACoreValue = "Not a Core value.";
    private const string TextDiffers = "The caption text differs from the label of the value.";
    private const string ShortCaption = "The card shows the short name under the full name, as Blender shows X, Y and Z under Location.";

    // A folder (ends with /) or a file under Views, a caption or null for every caption, and why the scan skips it.
    private static readonly (string Path, string? Caption, string Reason)[] Skipped =
    [
        ("Assets/Mesh/", null, NoLabelYet),
        ("Compositing/", null, NoLabelYet),
        ("Entities/", null, NoLabelYet),
        ("Materials/", null, NoLabelYet),
        ("Modulation/Modifiers/Color/ColorPaletteModifier.axaml", null, NoLabelYet),
        ("Modulation/Modifiers/Text/SplitModifier.axaml", null, NoLabelYet),
        ("Modulation/Modifiers/Transform/FlipModifier.axaml", null, NoLabelYet),
        ("Rendering/", null, NoLabelYet),
        ("Texturing/MaskTexture.axaml", "Invert", NoLabelYet),
        ("Texturing/SamplerState.axaml", "Border Color", NoLabelYet),
        ("Texturing/Sources/TypeWriter.axaml", "Position", VectorPart),
        ("Texturing/Texture.axaml", null, NoLabelYet),
        ("Texturing/TextureResolution.axaml", null, NoLabelYet),
        ("Texturing/Sources/VideoIn.axaml", "Resolution", VectorPart),
        ("Transformation/TransformSRT.axaml", null, NoLabelYet),
        ("Modulation/Modifiers/Color/ColorModifier.axaml", "Color Mode", NoLabelYet),
        ("Modulation/Modifiers/Layer/RenderRandomEntityModifier.axaml", "Entity Type", NoLabelYet),
        ("Modulation/Modifiers/Layer/RenderSequenceEntityModifier.axaml", "Entity Type", NoLabelYet),
        ("Modulation/Modifiers/ModifierModeSelector.axaml", "Type", NoLabelYet),
        ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Flip", NoLabelYet),
        ("Texturing/Filters/ColorEncoderLUTZ.axaml", "LUT", NoLabelYet),
        ("Modulation/Modulators/", null, NoLabelYet),
        ("Modulation/ListModulators.axaml", null, NotACoreValue),
        ("Modulation/SectionEntityModifiers.axaml", null, NotACoreValue),
        ("Shell/Areas/PanelInspector.axaml", null, NotACoreValue),
        ("Shell/Dialogs/", null, NotACoreValue),
        ("Shell/Networking/", null, NotACoreValue),
        ("Shell/Settings/", null, NotACoreValue),
        ("Tempo/", null, NotACoreValue),
        ("Texturing/PanelFilter.axaml", null, NotACoreValue),
    ];

    // A file under Views, the caption, and why it stays written text.
    private static readonly (string File, string Caption, string Reason)[] Allowed =
    [
        ("Texturing/Filters/ShiftRGB.axaml", "Factors", "The expander Channels already says what the factors move."),
        ("Texturing/Filters/Convolution.axaml", "Top", "The card names the place of the row Row0 in the kernel grid."),
        ("Texturing/Filters/Convolution.axaml", "Middle", "The card names the place of the row Row1 in the kernel grid."),
        ("Texturing/Filters/Convolution.axaml", "Bottom", "The card names the place of the row Row2 in the kernel grid."),
        ("Texturing/MaskTexture.axaml", "MaskChannel", TextDiffers),
        ("Texturing/PlayerTransport.axaml", "Play", TextDiffers),
        ("Texturing/SamplerState.axaml", "V", TextDiffers),
        ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Uniform", ShortCaption),
        ("Curves/EditorCurveValue.axaml", "X", NotACoreValue),
        ("Curves/EditorCurveValue.axaml", "Y", NotACoreValue),
    ];

    private static IEnumerable<(string File, string Element, string Caption)> Captions()
    {
        var folder = Path.Combine(SourceTree.Root(), ViewsFolder);
        foreach (var file in Directory.GetFiles(folder, "*.axaml", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
            var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));
            foreach (Match tag in Tag.Matches(text))
            {
                var caption = Caption.Match(tag.Groups[2].Value);
                if (!caption.Success)
                    continue;

                yield return (relative, tag.Groups[1].Value, caption.Groups[1].Value);
            }
        }
    }

    private static IEnumerable<(string File, string Element, string Caption)> WrittenCaptions() =>
        Captions()
            .Where(c => !c.Caption.StartsWith("{Binding", StringComparison.Ordinal))
            .Where(c => !c.Element.EndsWith("ContentCaptioned", StringComparison.Ordinal));

    private static bool TakesTheLabelByItself(string element)
    {
        var name = element.Split(':')[^1];
        return name is ColorSelector or EnumComboBox || ModulatableEditors.Contains(name);
    }

    private static bool Covers((string Path, string? Caption, string Reason) skip, (string File, string Element, string Caption) written)
    {
        if (skip.Caption is not null && skip.Caption != written.Caption)
            return false;

        if (skip.Path.EndsWith('/'))
            return written.File.StartsWith(skip.Path, StringComparison.Ordinal);

        return written.File == skip.Path;
    }

    private static bool IsSkipped((string File, string Element, string Caption) written) =>
        Skipped.Any(s => Covers(s, written));

    private static bool IsAllowed((string File, string Element, string Caption) written) =>
        Allowed.Any(a => a.File == written.File && a.Caption == written.Caption);

    [Fact]
    public void Scan_EveryView_BindsEveryCaptionOfAValue()
    {
        var wrong = WrittenCaptions()
            .Where(w => !IsSkipped(w) && !IsAllowed(w))
            .Select(w => $"{w.Element} Caption=\"{w.Caption}\" in {w.File}")
            .ToList();

        Assert.True(wrong.Count == 0,
            "Bind the caption to the label of the value, or add it to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Scan_EveryControlThatTakesTheLabelByItself_DoesNotWriteTheLabelOfItsValue()
    {
        var wrong = Captions()
            .Where(c => TakesTheLabelByItself(c.Element) && LabelBinding.IsMatch(c.Caption))
            .Select(c => $"{c.Element} in {c.File}")
            .ToList();

        Assert.True(wrong.Count == 0,
            "Remove the caption line, the control takes the label by itself:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheFiles()
    {
        var all = WrittenCaptions().ToList();
        var staleAllowed = Allowed
            .Where(a => !all.Any(w => w.File == a.File && w.Caption == a.Caption))
            .Select(a => $"{a.Caption} in {a.File}");
        var staleSkipped = Skipped
            .Where(s => !all.Any(w => Covers(s, w)))
            .Select(s => $"{s.Caption ?? "every caption"} in {s.Path}");
        var stale = staleAllowed.Concat(staleSkipped).ToList();

        Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }
}
