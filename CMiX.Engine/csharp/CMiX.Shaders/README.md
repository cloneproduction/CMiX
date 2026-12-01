# CMiX.Shaders

CMiX.Shaders is the C# project of the enums of the uber TextureFX shaders: Read, AlphaBlend, SampleMode, Orientation, TextureSpace and BlendMode.
A shader pin binds one with `[EnumType("CMiX.Shaders.Read, CMiX.Shaders")]`.
The shader files are in `CMiX.Engine\shaders\TextureFX`, next to the old copies, with the prefix `CMiX`.
A vvvv document references `src\CMiX.Shaders.csproj` as a project dependency, as the engine does with `CMiX_ENGINEUtils`.
To build the DLL, run `dotnet build src` in this folder. It lands in `lib
et10.0`.
