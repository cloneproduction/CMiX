# CMiX.Shaders

CMiX.Shaders is the C# project of the enums of the uber TextureFX shaders: Read, AlphaBlend, SampleMode, Orientation, TextureSpace, BlendMode, ColorSpace and NoiseKind.
`Read` binds the value that a file reads from a color (17 values).
`AlphaBlend` binds the 8 modes that combine two alpha values.
`SampleMode` binds how a tile read samples.
`Orientation` binds horizontal or vertical.
`TextureSpace` binds where a second input is read: the tile or the composition.
`BlendMode` binds the 45 blend modes.
`ColorSpace` binds the five color spaces: RGB, HSV, HSL, CMYK and Oklab.
`NoiseKind` binds the noise of Noise and Fbm: Value, Gradient and White. Fbm renders Value for White.
A shader pin binds one with `[EnumType("CMiX.Shaders.Read, CMiX.Shaders")]`.
The shader files are in `CMiX.Engine\shaders\TextureFX`, next to the old copies, with the prefix `CMiX`.
A vvvv document references `src\CMiX.Shaders.csproj` as a project dependency, as the engine does with `CMiX_ENGINEUtils`.
To build the DLL, run `dotnet build src` in this folder. It lands in `lib\net10.0`.
