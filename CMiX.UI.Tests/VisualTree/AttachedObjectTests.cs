// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.VisualTree;

public class AttachedObjectTests
{
    private static readonly AttachedProperty<object?> ObjectProperty =
        AvaloniaProperty.RegisterAttached<Control, object?>("Object", typeof(AttachedObjectTests));

    [AvaloniaFact]
    public void GetOrMake_CalledTwice_MakesOneObjectForTheOwner()
    {
        var owner = new Border();
        var makes = 0;

        var first = owner.GetOrMake(ObjectProperty, _ => { makes++; return new object(); });
        var second = owner.GetOrMake(ObjectProperty, _ => { makes++; return new object(); });

        Assert.Same(first, second);
        Assert.Equal(1, makes);
    }

    [AvaloniaFact]
    public void GetOrMake_OfTwoOwners_GivesEachOneItsObject()
    {
        var first = new Border().GetOrMake(ObjectProperty, _ => new object());
        var second = new Border().GetOrMake(ObjectProperty, _ => new object());

        Assert.NotSame(first, second);
    }

    [AvaloniaFact]
    public void GetOrMake_TheFirstCall_GivesTheOwnerToTheMaker()
    {
        var owner = new Border();

        Assert.Same(owner, owner.GetOrMake(ObjectProperty, made => made));
    }
}
