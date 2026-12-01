# CMiX.Shaders

CMiX.Shaders is a vvvv package. It holds the uber TextureFX shaders of CMiX and the enums of their pins.
Layout: `src` holds the C# project of the enums. `lib` holds the DLL that the build writes. `shaders` holds the `.sdsl` files.
The owner creates `CMiX.Shaders.vl` in vvvv. The `.vl` file must have the name of this folder.
To build the DLL, run `dotnet build src` in this folder.
