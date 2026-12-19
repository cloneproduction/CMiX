// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing;

namespace CMiX.Studio.Avalonia.Presets;

// Makes the preset of one shader with the services of the Studio.
public delegate ShaderPreset ShaderPresetFactory(TextureShaderBase item);
