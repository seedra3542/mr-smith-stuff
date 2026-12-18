# Mr Smith desktop pet (C# / WPF)

Low-poly chibi desktop pet. Transparent always-on-top window, ~80px tall, tilted camera so you see his face and body.
Windows only, no Node needed.

## Run
Double-click `run-mr-smith.bat`. First run installs the .NET 8 SDK via winget if missing, builds, then launches him.
Or manually: `dotnet build -c Release` then run `bin\Release\net8.0-windows\MrSmithPet.exe`.

## Controls
- Drag him = pick him up (legs dangle); release = he hops down.
- Click him (or right-click) = menu: wear items (pink cat headphones, top hat, sunglasses) or mess with him (poke, feather, throw ball). Quit is in the menu.
- Clicks on empty space go straight through to whatever is underneath.

## Layout
- `Geo.cs` - flat-shaded low-poly primitives + pivot `Node`.
- `Smith.cs` - the procedural placeholder model and its rig (Root, Body, Torso, Head, Eyes, HeadSlot, EyesSlot, ArmL/R, LegL/R).
- `Items.cs` - item list. Wear items return a `Model3DGroup` placed in the head/eyes slot; use items run `Run(IPet)`.
- `MainWindow.xaml(.cs)` - window, camera, behaviour (wander/idle/held), animation, menu.

## Swapping in the Blender model
Export Blender to `.obj`/`.xaml`/`.glb` and load it as a `Model3DGroup` (e.g. with HelixToolkit) using the same part names,
then replace `Smith` with a loader that fills the same `Node` fields. Keep arm/leg pivots at shoulder/hip.
