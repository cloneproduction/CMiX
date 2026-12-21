// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;
using VL.Core.Import;

[assembly: ImportAsIs(Namespace = "CMiX.Engine.Texturing.Sources", Category = "CMiX.Engine.Texturing.Sources")]

// The enums of the library are pin types of the node. CMiX.Hap has no VL reference, so this assembly imports them.
[assembly: ImportType(typeof(PlayMode), Category = "CMiX.Engine.Texturing.Sources")]
[assembly: ImportType(typeof(PlayDirection), Category = "CMiX.Engine.Texturing.Sources")]
[assembly: ImportType(typeof(ClipStatus), Category = "CMiX.Engine.Texturing.Sources")]
[assembly: ImportType(typeof(HapType), Category = "CMiX.Engine.Texturing.Sources")]

// The engine asks it which player plays a file.
[assembly: ImportType(typeof(HapFile), Category = "CMiX.Engine.Texturing.Sources")]

// The anchor pins of the node carry these records.
[assembly: ImportType(typeof(PlaybackAnchor), Category = "CMiX.Engine.Texturing.Sources")]
[assembly: ImportType(typeof(PlayheadAnchor), Category = "CMiX.Engine.Texturing.Sources")]
