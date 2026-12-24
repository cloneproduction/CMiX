# CMiX.Shaders

The namespace CMiX.Shaders in CMiX.Core holds the enums of the uber TextureFX shaders: Read, AlphaBlend, SampleMode, Orientation, TextureSpace, BlendMode, ColorSpace and NoiseKind.
`Read` binds the value that a file reads from a color (17 values).
`AlphaBlend` binds the 8 modes that combine two alpha values.
`SampleMode` binds how a tile read samples.
`Orientation` binds horizontal or vertical.
`TextureSpace` binds where a second input is read: the tile or the composition. The selected source gives the space: Tile for a shader source with Use Composition Resolution on, else Composition.
`BlendMode` binds the 51 blend modes.
`BlendModeOrder` is not an enum: it holds the order of the blend modes in a list of the UI, the modes of Photoshop first.
`BlendModeOrder.Groups` holds the modes of each group, and `All` is the groups joined. `GroupStarts` holds the first mode of each group but the first: the list shows a line above it.
A new mode goes into one group of `Groups`.
`ColorSpace` binds the five color spaces: RGB, HSV, HSL, CMYK and Oklab.
`NoiseKind` binds the noise of Noise and Fbm: Value, Gradient and White. Fbm renders Value for White.
`ConvolutionKernel` binds the kernel of Convolution: Custom reads Row0 to Row2, the other values use a fixed grid.
A shader pin binds one with `[EnumType("CMiX.Shaders.Read, CMiX.Core")]`.
The shader files are in `CMiX.Engine\shaders\TextureFX`, next to the old copies, with the prefix `CMiX`.
The enums are in CMiX.Core and not in a project of their own: vvvv cannot build a document project that has a project reference.
The namespace does not follow the folder: the VL patches and the shader files name `CMiX.Shaders`.
