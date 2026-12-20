# Third party notices

CMiX.Hap is licensed under LGPL-3.0-or-later. See LICENSE and COPYING.
This file lists each third party part that the code uses or follows.

## Snappier 1.3.3

- License: BSD-3-Clause (the `license` element of snappier.nuspec).
- Link: https://github.com/brantburnett/Snappier
- Use: CMiX.Hap references the NuGet package. It decodes the Snappy blocks of a HAP frame. The package is a binary dependency.
- Copyright line of the package: Copyright 2011-2020, Google, Inc. and Snappier Authors.

The license text below is the file COPYING.txt of the repository, branch main. The repository has no tag for version 1.3.3, so the text of that exact version is not proved. Its copyright line says 2011-2024.

```text
Copyright 2011-2024, Google, Inc. and Snappier Authors.
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

    * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
    * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
    * Neither the name of Google, Inc., any Snappier authors, nor the 
names of its contributors may be used to endorse or promote products 
derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## HAP specification (Vidvox)

- License of the Vidvox repository: BSD-2-Clause style text, "Copyright (c) 2012-2013, Tom Butterworth and Vidvox LLC" (the file LICENSE of https://github.com/Vidvox/hap, read on 2026-12-20).
- Link: https://github.com/Vidvox/hap
- Use: CMiX.Hap follows the HAP frame format, the texture formats and the Snappy and chunk layout. It copies no code and no spec text from that repository.

## YCoCg to RGB formula in the shader

- File: CMiX.Hap.Nodes/shaders/HapToRgba.sdsl.
- Source: the function `CoCgSY2RGB` in `HapY.shader` of KlakHap by Keijiro Takahashi.
- License: MIT, "Copyright (c) 2019 Unity Technologies" (the file LICENSE of https://github.com/keijiro/KlakHap).
- Link: https://github.com/keijiro/KlakHap
- Use: the shader has the same formula: subtract 128/255 from Co and Cg, scale by 1 / (z * 255 / 8 + 1), build (Co - Cg, Cg, -Co - Cg) and add the Y of the w channel. The code is written again in SDSL. It adds an exact sRGB to linear step, the alpha plane, the alpha only mode and the crop scale. The shader keeps the credit in its header.

The KlakHap license text:

```text
Copyright (c) 2019 Unity Technologies

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## VL.Core and VL.Stride.Runtime (vvvv)

- Version: 2026.8.0-0497-g7911ce04b2 (both, from the csproj of CMiX.Hap.Nodes).
- License: LGPL-3.0-only (the `license` element of vl.core.nuspec and vl.stride.runtime.nuspec).
- Link: http://vvvv.org/
- Use: CMiX.Hap.Nodes references both packages to build the nodes. CMiX.Hap does not ship them. The vvvv install provides them.

## VL.Audio

CMiX.Hap does not reference VL.Audio. The audio node implements the `IAudioSource` interface of VL.Core.

## FFmpeg

- License: LGPL-2.1-or-later or GPL-2.0-or-later, by the build. This is the license page of FFmpeg, not a file of this repository. It is not proved here.
- Link: https://ffmpeg.org/
- Use: the script CMiX.Hap.Tests/Fixtures/make-fixtures.ps1 calls ffmpeg and ffprobe to make the test clips and their packet tables. No FFmpeg code is in this repository. The clips are generated test signals (test pictures and sine tones).

## Test packages

The test project uses xunit, Xunit.SkippableFact, Microsoft.NET.Test.Sdk and xunit.runner.visualstudio. They are not shipped.
