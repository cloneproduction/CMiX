# CMiX.Hap.Nodes

CMiX.Hap.Nodes holds the vvvv nodes of the HAP player. The nodes are in the category `CMiX.Engine.Texturing.Sources`.

## Use the nodes in vvvv

1. Use vvvv 8.0-0497. The project references VL.Core and VL.Stride.Runtime of this build.
2. Put the test patch `HapPlayerTest.vl` in this folder, next to `CMiX.Hap.Nodes.csproj`. The owner makes the test patch.
3. Add `CMiX.Hap.Nodes.csproj` to the dependencies of the patch as a file, as the probe patch did with `HapProbe.csproj`.
   vvvv builds the project and its reference `CMiX.Hap`.
4. Open the node browser and find `HapPlayer` in `CMiX.Engine.Texturing.Sources`.

## Rules of the project

- `StrideAssemblyProcessor` stays false. Without it, vvvv stops with a `TypeInitializationException`.
- The node runs the shader `shaders/HapToRgba.sdsl`. vvvv finds a shader in a `shaders` folder next to the patch,
  so the test patch stays in this folder.
- Do not write the `.vl` file by hand.
