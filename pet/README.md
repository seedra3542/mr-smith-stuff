# Mr Smith desktop pet

Low-poly chibi desktop pet (Electron + Three.js). Always on top, ~80px tall, tilted camera so you see face and body.

## Run
```bash
cd pet && npm install && npm start
```
Windows: double-click `run-mr-smith.bat` (installs on first run, then launches without a console window).

Tray icon -> Quit (or click him -> Quit).

## Controls
- Drag him = pick him up (legs dangle); release = he drops.
- Click him = menu: wear items (pink cat headphones, top hat, sunglasses) or mess with him (poke, feather, throw ball).

## Browser preview (no Electron)
`npm run preview` then open http://localhost:8080/index.html

## Swapping in the Blender model
`src/model.js` builds a procedural placeholder. Export a `.glb` whose nodes are named
`root, body, torso, head, eyes, headSlot, eyesSlot, armL, armR, legL, legR` (arms/legs pivot at shoulder/hip)
and use `loadModel(url)` in `src/main.js` instead of `buildMrSmith()`.

## Adding items
Add an entry to `ITEMS` in `src/items.js`: `wear` items return a mesh from `build()` placed in `headSlot`/`eyesSlot`;
`use` items run `run(pet)` with `pet.react(name)`, `pet.say(text)`, `pet.throwBall()`.
