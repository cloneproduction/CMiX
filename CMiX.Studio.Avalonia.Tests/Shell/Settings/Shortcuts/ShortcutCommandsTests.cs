// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings.Shortcuts;

// Each command name of the map outside the Curve scope comes from ShortcutCommands, and each name of ShortcutCommands is in the map.
public class ShortcutCommandsTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

    public void Dispose() => temp.Dispose();

    [Fact]
    public void Names_OfTheMap_AreTheNamesOfShortcutCommands()
    {
        var map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
        var commands = typeof(ShortcutCommands)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Concat(Enumerable.Range(1, OutputMappingManager.SlotCount).Select(ShortcutCommands.PreviewShowOutput))
            .ToList();
        var names = map.Names.Where(name => ShortcutMap.ScopeOf(name) != "Curve").ToList();

        Assert.NotEmpty(commands);
        foreach (var name in names)
            Assert.Contains(name, commands);
        foreach (var command in commands)
            Assert.Contains(command, names);
    }

    [Theory]
    [InlineData("Preview.ShowOutput1", "Show Output 1")]
    [InlineData("Preview.ShowOutput9", "Show Output 9")]
    public void LabelOf_AnOutput_EndsWithItsNumber(string name, string label)
    {
        Assert.Equal(label, ShortcutCommands.LabelOf(name));
    }

    [Fact]
    public void KeyLabelOf_EveryName_IsNotLongerThanItsLabel()
    {
        var map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));

        Assert.All(map.Names, name => Assert.True(
            ShortcutCommands.KeyLabelOf(name).Length <= ShortcutCommands.LabelOf(name).Length, $"{name}: {ShortcutCommands.KeyLabelOf(name)}"));
    }

    [Theory]
    [InlineData(ShortcutCommands.TreeExpandBranch, "Expand Branch")]
    [InlineData(ShortcutCommands.FileOpen, "Open File")]
    [InlineData("Curve.Remove", "Remove")]
    [InlineData("Curve.Copy", "Copy")]
    [InlineData("Curve.Paste", "Paste")]
    public void KeyLabelOf_ANameWithALongLabel_GivesTheShortLabel(string name, string label)
    {
        Assert.Equal(label, ShortcutCommands.KeyLabelOf(name));
    }

    [Theory]
    [InlineData(ShortcutCommands.TreeCollapseOthers)]
    [InlineData(ShortcutCommands.TreeInspect)]
    [InlineData("Curve.GridFiner")]
    public void KeyLabelOf_ANameWithNoShortLabel_GivesItsLabel(string name)
    {
        Assert.Equal(ShortcutCommands.LabelOf(name), ShortcutCommands.KeyLabelOf(name));
    }
}
