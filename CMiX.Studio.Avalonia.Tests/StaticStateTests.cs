// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using CMiX.Core.Compositing;
using CMiX.Foundation.Persistence;
using CMiX.UI;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Static state is a static field that the code can set again, or that holds an object that can change: a collection, a Lazy,
// a disposable object or an object that tells its changes. A fixed table passes with a read only type, as IReadOnlyDictionary.
// Not found: a static object of a plain class with fields that change.
public class StaticStateTests
{
    // The type, the field or the property, and why it is static. A new line needs a yes from the owner.
    private static readonly (string Type, string Name, string Reason)[] Allowed =
    [
        ("CursorWin32", "CursorPlacer", "the platform seam: a test replaces user32"),
        ("CursorWin32", "ScreenBoundsAt", "the platform seam: a test replaces user32"),
        ("CursorWin32", "HoldsMouse", "the platform seam: a test replaces user32"),
        ("CursorWin32", "WindowBoundsAt", "the platform seam: a test replaces user32"),
        ("OutsideClick", "installed", "an application installs the input hook once"),
        ("PopupPressDrag", "installed", "an application installs the input hook once"),
        ("PopupMove", "installed", "an application installs the input hook once"),
        ("PopupMove", "moveCursor", "one cursor image for every move"),
        ("ToolTipDefaults", "applied", "an application sets the defaults once"),
        ("ValueDragSource", "BeginDragHandler", "the application connects the drag of a value once"),
        ("Icons", "_kinds", "the application registers its icon keys once"),
        ("Icons", "_valueKeys", "the application registers its icon keys once"),
        ("Icons", "_geometries", "the application registers its icon keys once"),
        ("Icons", "_parsedGeometries", "the drawings of the icon keys, read once"),
        ("ModulatorCategoryAttribute", "Cache", "the category of a type never changes"),
        ("FilterCategoryAttribute", "Cache", "the category of a type never changes"),
        ("SourceCategoryAttribute", "Cache", "the category of a type never changes"),
        ("ModelMapper", "Maps", "the map of a type never changes"),
        ("AddableTypes", "cache", "the types that an owner takes never change"),
        ("PrefabListItemTemplates", "Templates", "the templates of the file, read once"),
        ("ComboBoxSearch", "searches", "the search of each ComboBox: it goes away with its ComboBox"),
    ];

    // Tables that the code only reads. A new table has a read only type and needs no line here.
    private static readonly (string Type, string Name)[] FixedTables =
    [
        ("AssetTypes", "Extensions"),
        ("ControlModelJsonConverter", "TypeMap"),
        ("ControlModelJsonConverter", "LegacyTypeNames"),
        ("FactoryPresets", "Lists"),
        ("ValueExpression", "LogicFunctions"),
    ];

    private static readonly Assembly[] Assemblies =
        [typeof(ModelMapper).Assembly, typeof(Project).Assembly, typeof(GlobalInput).Assembly, typeof(App).Assembly];

    private static readonly Type[] HoldersOfOneValue = [typeof(Lazy<>), typeof(ThreadLocal<>), typeof(AsyncLocal<>), typeof(ConditionalWeakTable<,>)];

    private static List<(string Type, string Name)> StaticState() =>
        Assemblies.SelectMany(assembly => assembly.GetTypes())
            .Where(IsWrittenByHand)
            .SelectMany(StateOf)
            .ToList();

    private static IEnumerable<(string Type, string Name)> StateOf(Type type) =>
        type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(field => !field.IsLiteral && !IsMadeByTheXamlCompiler(field) && IsState(field))
            .Select(field => (type.Name, NameOf(field)));

    private static bool IsState(FieldInfo field) => !field.IsInitOnly || CanChange(field.FieldType);

    private static bool CanChange(Type type)
    {
        if (type.IsArray || type.Namespace is "System.Collections.Immutable" or "System.Collections.Frozen")
            return false;

        if (type.IsGenericType && HoldersOfOneValue.Contains(type.GetGenericTypeDefinition()))
            return true;

        return IsCollection(type)
            || type.IsAssignableTo(typeof(IDisposable))
            || type.IsAssignableTo(typeof(INotifyPropertyChanged));
    }

    private static bool IsCollection(Type type) =>
        type.GetInterfaces().Append(type).Any(part => part.IsGenericType && part.GetGenericTypeDefinition() == typeof(ICollection<>));

    // The compiler gives a type that it makes a name with a "<".
    private static bool IsWrittenByHand(Type type) =>
        type.FullName!.StartsWith("CMiX.", StringComparison.Ordinal) && !type.FullName.Contains('<');

    private static bool IsMadeByTheXamlCompiler(FieldInfo field) => field.Name.StartsWith('!');

    // The field of a property has the name <Property>k__BackingField.
    private static string NameOf(FieldInfo field) => field.Name.Replace("<", "").Replace(">k__BackingField", "");

    private static List<(string Type, string Name)> Listed() =>
        Allowed.Select(entry => (entry.Type, entry.Name)).Concat(FixedTables).ToList();

    private static string Lines(string text, IEnumerable<string> lines) =>
        text + Environment.NewLine + string.Join(Environment.NewLine, lines);

    [Fact]
    public void Scan_StaticStateNotInTheList_IsNotFound()
    {
        var wrong = StaticState().Except(Listed())
            .Select(state => $"{state.Type}.{state.Name}").ToList();

        Assert.True(wrong.Count == 0, Lines(
            "Use an instance, or a read only type for a fixed table. A new static state needs a yes from the owner:", wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheCode()
    {
        var stale = Listed().Except(StaticState())
            .Select(state => $"{state.Type}.{state.Name}").ToList();

        Assert.True(stale.Count == 0, Lines("Take these out of the list, they are no static state now:", stale));
    }
}
