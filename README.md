# Rice Field Guardian 2D

A 2D lane-defense game made in Unity about protecting a farm with **natural pest control**.
Insects march across the field from the right. Stop them with frogs, spiders, ladybugs, ducks
and other natural allies before they eat your crops.

All three difficulties are farm campaigns:

- **Easy (Spring Planting)**: 4 gentle waves and 4 allies, to learn the basics.
- **Medium (Monsoon Paddies)**: 6 waves and all 6 allies.
- **Hard (Harvest Dusk)**: 7 waves, tougher pests and field rats.

In every level you:

- Grow and harvest crops to earn grain, and spend it on allies.
- Survive every wave of pests.
- Learn real facts about each crop, pest and ally along the way.

**Play it in your browser:** https://longchhunhour.github.io/Rice_Field_Guardian_2D/

## Requirements

- Unity **2022.3.47f1** (LTS)

Open the project folder in Unity Hub, then open `Assets/Scenes/HomeScene.unity` and press Play.

## Classic mode (original Easy level)

Easy used to be the original conveyor-belt mode. That scene is kept at `Assets/Scenes/Classic/GameScene_easy_classic.unity`
(not in the menus) and can still be opened and played in the Unity editor.

| Action | Control |
| --- | --- |
| Place a defender | Press on a card on the conveyor and drag it onto an empty tile |
| Pause / resume | Pause button, or **Esc** |

### Defenders

| Defender | Behaviour |
| --- | --- |
| Frog | Eats an ant or grasshopper in its lane instantly, then needs a few seconds to digest |
| Spider | Shoots webs at the closest insect to its right in the same lane |
| Crow | Pecks any insect close to it, on either side |

### Insects

| Insect | Behaviour |
| --- | --- |
| Ant | Walks steadily |
| Grasshopper | Jumps forward in bursts |
| Snail | Very slow, but its shell halves incoming damage |

## Farm levels (Easy, Medium and Hard)

| Action | Control |
| --- | --- |
| Harvest a ripe (sparkling) crop | Click / tap it |
| Replant a crop that was eaten (25 grain) | Click / tap the bare bed |
| Place an ally | Click a card, then a paddy tile (or drag the card onto a tile) |
| Cancel the selected card | Right-click or **Esc** |
| Field Guide (every crop, pest and ally you have discovered) | Book button, or from the pause menu |
| Double speed | x1 / x2 button |
| Pause | II button, or **Esc** |

- Each lane has a crop that grows through four stages.
- A pest stops to eat the first ally in its way, then the crop.
- If the crop is gone, the pest walks into the barn and you lose a heart. Lose 3 hearts and the harvest is lost.

On the menus, **Esc** or the **Back** button returns to the previous screen, and Settings shows whether music and sound are on.
The farmer's introduction on the title screen plays once per visit; **Skip** (or **Esc**) ends it early.

### Learning features

- **New pest cards:** the first time a pest appears, the game pauses to show a real fact about it and a tip for beating it.
- **"Did you know?" notes:** placing an ally or harvesting a crop for the first time shows a fact about it.
- **Farmer's Quiz:** a quiz between some waves. A correct answer earns +50 grain, and every answer explains the real science.
- **Field Guide:** keeps every fact you have discovered. Progress is saved.

### Crops

| Crop | Grain per harvest | Grows |
| --- | --- | --- |
| Rice | 20 | medium |
| Corn | 35 | slow |
| Cabbage | 15 | fast |
| Chili | 30 | slow-ish |

### Allies

| Ally | Cost | Behaviour |
| --- | --- | --- |
| Ladybug | 25 | Quick short-range bites, triple damage against aphids |
| Rice Frog | 50 | Swallows small pests whole, then digests for a few seconds |
| Wolf Spider | 75 | Long-range webs that damage and slow |
| Scarecrow | 50 | Very tough wall that pests have to chew through |
| Crow | 100 | Strong long-range peck, extra damage to grasshoppers and armyworms |
| Paddy Duck | 125 | Patrols its tile and swallows snails and aphids whole (rice-duck farming) |

### Pests

| Pest | Notes |
| --- | --- |
| Fire Ant | Weak, comes in lines |
| Aphid | Tiny, comes in swarms |
| Golden Apple Snail | Slow, shell blocks 40% of damage |
| Grasshopper | Jumps over the first ally in its way |
| Fall Armyworm | Slow and very tough |
| Rice-field Rat | Hard level only. Fast, tough and hungry |

All balance numbers and all educational text live in `Assets/Script/Farm/FarmData.cs`.

## Levels

| Difficulty | Game scene | Win scene | Lose scene |
| --- | --- | --- | --- |
| Easy | `GameScene_easy` | `WinScene_1` | `LooseScene_1` |
| Medium | `GameScene_medium` | `WinScene_2` | `LooseScene_2` |
| Hard | `GameScene_hard` | `WinScene_3` | `LooseScene_3` |

`GameFlow.cs` picks the right win and lose scene from the current scene name.

## Code layout (`Assets/Script`)

- `GameFlow.cs`: scene changes (win, lose, menus). It also unpauses the game whenever a scene loads.
- `GameManager.cs`, `ObjectContainer.cs`, `DefenderScript/ConveyorItem.cs`: drag-and-drop placement.
- `EnermyScript/Enemy.cs`: shared insect logic (health, damage, death, reaching the field).
  It also keeps a list of living insects that defenders search.
  `Ant`, `Grasshopper` and `Snail` only add movement.
- `DefenderScript/`: `Frog`, `Spider` (+ `SpiderWeb` projectile), `Crow`, and the conveyor spawner.
- `Music_Loading/`: audio manager, pause menu, loading screen, UI helpers.
- `Timer.cs`: level countdown. The text turns red in the last 10 seconds.
- `Farm/`: the Medium and Hard levels. The board and HUD are built at runtime, so each scene only holds a camera,
  an EventSystem and a `FarmLevel` component.
  - `FarmData.cs`: crops, pests, allies, waves, quiz questions and facts.
  - `FarmLevel.cs`: game loop, economy, placement, HUD, quiz, fact cards and Field Guide.
  - `FarmUnits.cs`: crops, pests, allies and projectiles.
  - `FarmUI.cs`, `FarmArt.cs`: UI helpers and the sprite/sound database.
  - `MenuPolish.cs`: on-screen Back button, Esc to go back, notes beside the difficulty buttons, and on/off highlighting in Settings.
  - `TitleDialogueSkin.cs`: gives the title-screen dialogue the farm levels' pixel-art panel. **Build Farm Levels** adds it to `HomeScene`.
  - `FarmDemo.cs`, `FarmDirector.cs`: demo autopilot. It plays the menus and both farm levels on its own (see below).
  - `FarmCapture.cs`: records video and audio straight from the engine, for trailers.

## Farm art and levels

- The new art is pixel art drawn in code by the Python scripts in `Tools/ArtGen`.
  - `farm_map.py`: the three field maps (spring, monsoon, harvest).
  - `farm_sprites.py`: crops, new creatures, icons and UI panels.
  - `farm_sfx.py`: sound effects.
  - To change the art, edit a script and run it with `Assets/Art/Farm` (or `Assets/Art/Farm/Audio` for `farm_sfx.py`) as the argument.
    For example: `python Tools/ArtGen/farm_map.py Assets/Art/Farm`. This needs Pillow (`pip install pillow`).
- In Unity, **Rice Field Guardian > Build Farm Levels** imports the art as crisp pixel sprites,
  fills `Assets/Art/Farm/FarmArt.asset`, and regenerates `GameScene_easy`, `GameScene_medium` and `GameScene_hard`.
  It also adds `MenuPolish` (Back button, Esc, difficulty notes, toggle states) to the Settings and Difficulty scenes.

## Web version (GitHub Pages)

The browser build is a normal Unity WebGL build, using the page template in `Assets/WebGLTemplates/RiceField`.
That page has a full-window 16:9 game, a loading bar in the game's colours, and a fullscreen button.

- Build from the command line:
  `Unity.exe -batchmode -nographics -buildTarget WebGL -projectPath . -executeMethod FarmBuilder.BatchBuild -farmWebGL -farmOut <folder>`
- The build is gzip-compressed with Unity's decompression fallback turned on.
  That lets it run on static hosts that don't send `Content-Encoding` headers, such as GitHub Pages.
- The page caps the canvas pixel ratio at 1.5. That's plenty for pixel art and keeps phones and weak laptops smooth.
- Publishing: the build output lives on the `gh-pages` branch (with an empty `.nojekyll` file).
  In the repository settings, Pages is set to deploy from that branch.

## Recording a demo video

The game can play and record itself, so trailers are smooth and repeatable:

```powershell
& 'RiceFieldGuardian.exe' -popupwindow -screen-width 1920 -screen-height 1080 -farmDemo -recordTo 'D:\demo\take' -ffmpeg 'C:\path\to\ffmpeg.exe'
```

- `-farmDemo` turns on the autopilot.
  - A hand cursor clicks through the title dialogue, picks Medium, plays it, goes on to Hard, then quits.
  - It clicks the real UI through Unity's EventSystem, so everything works as it would for a player.
  - Discoveries in demo mode are kept in memory only, so every fact card shows and your saved progress is untouched.
- `-demoLevel easy|medium|hard` picks the level the autopilot starts on (default `medium`).
  - Starting on `easy` is a quick self-test: after the win or lose screen it clicks Next Level or Retry, logs `easy_test_done next=<scene>` and quits.
  - The `level_end` marker in the log carries the hearts and grain left.
- `-demoIdle` makes the autopilot place no allies, so the level is lost on purpose. Use it with `-demoLevel easy` to test the lose path.
- `-demoNoMusic` mutes the game's music for that run only. The player's saved music setting is not changed.
  The editing script then lays one continuous music track under the cut instead of the choppy in-game music.
- `-recordTo <folder>` writes `video.mp4` and `audio.wav` to that folder.
  - Time is stepped at exactly 30 fps and each frame is piped to ffmpeg.
  - The audio is rendered frame by frame, so picture and sound stay in sync even on a slow machine, with the screen locked or behind other windows.
- The player log gets `[DEMO] <seconds> <event>` lines (quiz, pest card, wave, scene).
  Use them to find the moments worth cutting into a trailer.
- `python Tools/Demo/edit.py <take folder> demo.mp4` turns a take into the roughly 3-minute submission video.
  It reads those markers, frames the game above a caption band, adds a title card and an end card, and normalises loudness.
  It needs `ffmpeg` on PATH and Pillow.
  The log must sit next to the folder as `<take folder>.log`; pass that path to `-logFile` when recording.
