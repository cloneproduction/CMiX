// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Values;

public class ModulatableVector4Tests
{
    [Fact]
    public void ToModel_AfterFromModel_KeepsTheFourValues()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector4>();

        vector.FromModel(ModulatableVector4Model.Of(1, 2, 3, 4));
        var model = (ModulatableVector4Model)vector.ToModel();

        Assert.Equal(1f, model.X.Value.Value);
        Assert.Equal(2f, model.Y.Value.Value);
        Assert.Equal(3f, model.Z.Value.Value);
        Assert.Equal(4f, model.W.Value.Value);
    }

    [Fact]
    public void Constructor_AFreshVector_GivesTheLabelsXYZW()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector4>();

        Assert.Equal("X", vector.X.Label);
        Assert.Equal("Y", vector.Y.Label);
        Assert.Equal("Z", vector.Z.Label);
        Assert.Equal("W", vector.W.Label);
    }

    [Fact]
    public void Labeled_OnAVector4_LabelsThePartsWithTheName()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector4>();

        vector.Labeled("CellSize");

        Assert.Equal("Cell Size X", vector.X.Label);
        Assert.Equal("Cell Size Y", vector.Y.Label);
        Assert.Equal("Cell Size Z", vector.Z.Label);
        Assert.Equal("Cell Size W", vector.W.Label);
    }

    [Fact]
    public void Labeled_OnAVector4_SetsTheLabelOfTheVector()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector4>();

        vector.Labeled("CellSize");

        Assert.Equal("Cell Size", vector.Label);
    }

    [Fact]
    public void Bindables_OfAVector4_AreXYZWInOrder()
    {
        var vector = TestServiceProviderFactory.Create().GetRequiredService<ModulatableVector4>();

        Assert.Equal([vector.X, vector.Y, vector.Z, vector.W], vector.Bindables);
    }
}
