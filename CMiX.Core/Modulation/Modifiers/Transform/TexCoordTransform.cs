// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    // The Location, Scale, Rotation and Uniform values of TexCoordModifier. The owner saves and loads them.
    public class TexCoordTransform
    {
        public TexCoordTransform(PartFactory parts)
        {
            Location = parts.Make<ModulatableVector2>().Labeled(nameof(Location));
            Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
            Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
            Uniform = parts.Modulatable<float>().Labeled(nameof(Uniform));
        }

        public ModulatableVector2 Location { get; }
        public ModulatableVector2 Scale { get; }
        public ModulatableValue<float> Rotation { get; }
        public ModulatableValue<float> Uniform { get; }

        public List<ModulatableValue<float>> Bindables =>
            new() { Location.X, Location.Y, Scale.X, Scale.Y, Rotation, Uniform };
    }
}
