// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Compositing;

// An item that is blended, masked and modified in a stack: a group (Composition), a scene (Layer) or a texture.
public interface IComposable : IModifiable, ITextureModifiable
{
    CompositingSettings Compositing { get; }
    MaskSettings Mask { get; }
    // The number of the output, from 1. 0 for an item that is not in the root stack.
    GenericValue<int> SelectedOutput { get; }
}
