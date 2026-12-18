# Mr Smith desktop pet (C# / WPF)

Low-poly chibi desktop pet. Transparent always-on-top window, ~80px tall, tilted camera so you see his face and body.
Windows only, no Node needed.

## Run
Double-click `run-mr-smith.bat`. First run installs the .NET 8 SDK via winget if missing, builds, then launches him.
Or manually: `dotnet build -c Release` then run `bin\Release\net8.0-windows\MrSmithPet.exe`.

## Controls
- Drag him = pick him up (legs dangle); release = he hops down. Click (or right-click) = menu. Clicks on empty space pass through.
- Menu tabs:
  - 👕 **Wear** - pink/blue cat headphones, top/party/wizard hats, beanie, duck, sunglasses, monocle, reading glasses, fake moustache,
    bow tie, scarf, teacher lanyard, cape, backpack, mug, pointer, red pen, chalk, class sign. Presets: Teacher / Party / Chill. Worn items are remembered.
  - 🎯 **Mess** - poke, feather, ball, fish slap, water gun, confetti, rocket, spin (dizzy), shrink/grow ray, pie, whoopee cushion.
  - 🎭 **Actions** - dance, sleep, sit, wave, angry, snack, jump, follow cursor, perch on the foreground window, stand up.
  - 🎓 **Teach** - whiteboard + lessons, pop quiz (score), jokes/tips, bug hunt (click the bugs), compile gag, grade papers, laptop,
    rubber duck, 25-minute focus timer (then 5 min break).
  - ⚙ **Settings** - smaller/bigger, wander on/off, sounds, reset position, quit.

## Layout
- `Geo.cs` - flat-shaded low-poly primitives + pivot `Node`.
- `Smith.cs` - procedural placeholder model + rig (Root, Body, Torso, Head, Eyes, Arm/Leg, slots: Head/Eyes/Face/Neck/Back/Hand).
- `Items.cs` - all items. Add one with `W(...)` (wearable in a slot) or `A(...)` (action); it shows up in the menu automatically.
- `Props.cs` - world props (whiteboard, laptop, papers, duck, fish, bug, ...).
- `Quiz.cs` - quiz questions, jokes, lessons (just add entries).
- `Settings.cs` - saved to `%AppData%/MrSmithPet/settings.json`.
- `WindowTracker.cs` - foreground window lookup for perching.
- `MainWindow.xaml(.cs)` - window, camera, behaviour, poses, particles, menu.

## Swapping in the Blender model
Export Blender to `.obj`/`.xaml`/`.glb` and load it as a `Model3DGroup` (e.g. with HelixToolkit) using the same part names,
then replace `Smith` with a loader that fills the same `Node` fields. Keep arm/leg pivots at shoulder/hip.
