// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A section of a view keeps its open state: its IsExpanded is a binding, or the section is in Allowed with its reason.
public class ExpanderStateTests
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
    private const string OpenState = nameof(Expander.IsExpanded);

    private static readonly string[] ExpanderNames =
    [
        nameof(Expander),
        .. typeof(ExpanderIndented).Assembly.GetTypes().Where(typeof(Expander).IsAssignableFrom).Select(type => type.Name),
    ];

    private const string OtherArea = "other area";

    // A file under Views, the header of the section, and why it keeps no open state.
    private static readonly (string File, string Header, string Reason)[] Allowed =
    [
        ("Assets/AssetManager.axaml", "Images", OtherArea),
        ("Assets/AssetManager.axaml", "Videos", OtherArea),
        ("Assets/AssetManager.axaml", "Geometries", OtherArea),
        ("Assets/AssetManager.axaml", "Image Sequences", OtherArea),
        ("Assets/AssetManager.axaml", "LUTs", OtherArea),
        ("Rendering/AmbientOcclusion.axaml", "Ambient Occlusion", OtherArea),
        ("Rendering/LocalReflection.axaml", "Local Reflection", OtherArea),
        ("Shell/Areas/TabSettings.axaml", "Output Mappings", OtherArea),
        ("Shell/Areas/TabSettings.axaml", "Redis Addresses", OtherArea),
        ("Shell/Dialogs/DialogPreferences.axaml", "Footer", OtherArea),
        ("Shell/Dialogs/DialogPreferences.axaml", "Log", OtherArea),
        ("Shell/Dialogs/DialogPreferences.axaml", "Auto Save", OtherArea),
        ("Shell/Dialogs/DialogPreferences.axaml", "Status", OtherArea),
        ("Shell/Dialogs/DialogPreferences.axaml", "Connection", OtherArea),
        ("Shell/Networking/PanelSync.axaml", "Peers", OtherArea),
        ("Shell/Networking/PanelSync.axaml", "Statistics", OtherArea),
        ("Shell/Settings/SettingsShortcut.axaml", "{Binding Name}", OtherArea),
    ];

    private static IEnumerable<(string File, int Line, string Header, bool IsBound)> Expanders()
    {
        foreach (var path in SourceTree.AxamlFiles())
        {
            var file = SourceTree.Relative(path).Replace('\\', '/');
            if (!file.StartsWith(ViewsFolder, StringComparison.Ordinal))
                continue;

            var document = XDocument.Load(path, LoadOptions.SetLineInfo);
            foreach (var expander in document.Descendants().Where(element => ExpanderNames.Contains(element.Name.LocalName)))
            {
                var line = ((IXmlLineInfo)expander).LineNumber;
                var header = expander.Attribute("Header")?.Value ?? "no header";
                yield return (file[ViewsFolder.Length..], line, header, BindsItsOpenState(expander));
            }
        }
    }

    private static bool BindsItsOpenState(XElement expander)
    {
        // A value on the element wins over a style.
        if (expander.Attribute(OpenState) is { } attribute)
            return IsBinding(attribute.Value);

        return expander.Document!.Descendants()
            .Where(element => element.Name.LocalName == "Style" && Targets(element, expander))
            .SelectMany(style => style.Elements())
            .Any(setter => setter.Attribute("Property")?.Value == OpenState && IsBinding(setter.Attribute("Value")?.Value));
    }

    // The selector of the style is the type of the expander, with or without a prefix.
    private static bool Targets(XElement style, XElement expander) =>
        style.Attribute("Selector")?.Value.Split('|')[^1] == expander.Name.LocalName;

    private static bool IsBinding(string? value) =>
        value is not null && value.StartsWith("{Binding", StringComparison.Ordinal);

    [Fact]
    public void Scan_EveryExpanderOfAView_BindsItsOpenState()
    {
        var all = Expanders().ToList();
        var wrong = all
            .Where(e => !e.IsBound && !Allowed.Any(a => a.File == e.File && a.Header == e.Header))
            .Select(e => $"{e.File}:{e.Line} Header=\"{e.Header}\"")
            .ToList();

        Assert.True(all.Count > Allowed.Length, "The scan found too few expanders. The scan is broken.");
        Assert.True(wrong.Count == 0,
            "Bind IsExpanded to a saved open state, or add the section to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillAnExpanderWithNoState()
    {
        var unbound = Expanders().Where(e => !e.IsBound).ToList();
        var stale = Allowed
            .Where(a => !unbound.Any(e => e.File == a.File && e.Header == a.Header))
            .Select(a => $"{a.Header} in {a.File}")
            .ToList();

        Assert.True(stale.Count == 0, "Take these out of the list, they keep their state now or they are gone:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }
}
