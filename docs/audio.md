# Local sound and music

The game runs silently without the optional recording collection. The original WAVs and their import sidecars stay local under `src/Game/assets/original/audio/`, outside version control. Keep a separate backup. Godot imports the files when you open the project; missing clips do not prevent play.

## Listening in town

With audio installed, open **Sound** on the top bar. Master, Music, Ambience and SFX default to 80%, 60%, 70% and 75%. **Reset** restores those values. Changes persist in `user://audio.cfg`, separately from saved games and key bindings. The mixer steps aside for conversations, action menus and key settings. If no sounds load, the button is hidden.

- Music fades in and leaves 20 seconds of quiet after a play. The ambience blends between garden day/night, waves near the water and the cottage interior. Move the player to change those layers; panning the observer camera alone does not relocate the player.
- Footsteps use distance actually walked, with grass, dirt, road, sand and wood variations. The camera is the listener for spatial footsteps, doors and nearby physical actions.
- Successful physical actions use `PhysicalWorld.Committed`. Previewing a menu, hovering over an action or failing a transfer should not make a pour or pickup sound.

## File layout and checks

`TownAudio.cs` contains the filename map and creates the buses at runtime. The local set has 55 WAVs: `music/salt_on_the_windowsill.wav`, four `ambience/` beds, five variants each of five `footsteps/` materials (for example `sand_01.wav`), plus `interactions/` and `ui/` cues. Use lower-case paths. This is a small automatic mix, not an authored system of acoustic zones.

Run `pwsh -File tools/verify-foundation.ps1`. The Godot household probe checks music playback, beach footsteps, mixer gain and persistence when the corresponding local clips are present. Test runs use process-specific settings, not your own mixer file. A headless test checks playback state, not how the balance sounds on speakers.
