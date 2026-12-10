// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Core.Tests
{
    // ModelMapper matches the properties of a model and its control by name, so a name that differs is a value that is not saved.
    public class ModelNamesTests
    {
        // The names that differ. The class saves and loads them in its own code.
        private static readonly HashSet<string> SavedByTheirClass = new(StringComparer.Ordinal)
        {
            "AssetManagerModel.AssetPaths",
            "DiffuseTextureModel.TextureFilterManager",
            "DitherModel.Dither",
            "GridModifierModel.CountX",
            "GridModifierModel.CountY",
            "GridModifierModel.CountZ",
            "ProjectModel.RedisAddressManager",
        };

        private static IEnumerable<(Type Control, Type Model)> Pairs() =>
            typeof(IControl).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && !type.IsGenericType && typeof(IControl).IsAssignableFrom(type))
                .Select(type => (type, type.Assembly.GetType(type.FullName + "Model")))
                .Where(pair => pair.Item2 != null);

        [Fact]
        public void Names_OfEveryModel_AreOnItsControl()
        {
            var missing = Pairs().SelectMany(pair => pair.Model.GetProperties()
                .Where(property => pair.Control.GetProperty(property.Name) == null)
                .Select(property => $"{pair.Model.Name}.{property.Name}"));

            Assert.Equal(SavedByTheirClass.Order(), missing.Order());
        }
    }
}
