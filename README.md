# desktoppet

**English** · [简体中文](README.zh-CN.md) · [Latest Windows release](https://github.com/KJTang/DesktopPet/releases/latest)

A tiny, moddable pixel pet for Windows that lives on your desktop and runs entirely offline.

**New in v0.6.0** · Pets can follow the pointer across monitors, climb to reachable windows and reach for a nearby pointer. Feeding and games now use the whole desktop. Hover over a care meter for details. Each click adds 1 mood point, and completing a game adds 10 per round.

<p align="center">
  <img src="docs/samples.gif" width="528" alt="Mochi the orange cat, Sprig the mint dragon, and Taro the lilac rabbit waving, jumping, and dozing off">
</p>

**Three pets are ready to play.** Each comes with 37 animations, 275 frames, its own care menu, and a different approach to exploring your windows. All three packs ship with the portable app and the source tree. You can play offline without downloading artwork or running a sprite generator.

| Pet | Try this |
| --- | --- |
| **Mochi** · orange cat | Toss yarn and wait for a return. Offer an ice berry and see why Mochi thinks it's a toy. |
| **Sprig** · mint dragon | Feed a frost berry, then start the bubble game within 20 seconds. Watch the rings turn to ice. |
| **Taro** · lilac rabbit | Feed a pudding, then toss the flower ball within 25 seconds to play with hearts. |

**Built entirely through vibe coding with OpenAI Codex.** The creator described the experience, tried each build, and guided the changes in plain language. Codex wrote all the code, including the Windows app, Mochi’s pixel animation tools, the tests, and the release scripts.

[Quick start](#quick-start) · [Language](#language) · [Window exploration](#window-exploration) · [Care](#care) · [Make a pet](#make-a-pet) · [Build from source](#build-from-source) · [MIT license](LICENSE)

## Language

The app supports **English**, **简体中文**, and **日本語**. Right-click your pet, choose the gear, then the center button at the bottom of Settings. You can also right-click the tray icon and open **Language**. Each choice is listed in its own language.

Automatic follows the Windows display language at startup. Chinese locales use Simplified Chinese, Japanese locales use Japanese, and other locales use English. Changes take effect immediately and persist in your profile without interrupting an activity. Older packs keep their original labels when a translation is missing.

<p align="center">
  <img src="docs/en-language.png" alt="Automatic, Simplified Chinese, English and Japanese language choices" width="280">
  <img src="docs/ja-home.png" alt="Mochi's main menu in Japanese" width="280">
</p>

## Easier clicks in v0.4.1

Mochi's paw pointer appears over the pet, active toys, food, and clickable menu controls. The tip marks the click point. The badge changes when you press. Empty space inside a game still blocks stray clicks, but keeps the normal arrow.

<p align="center"><img src="docs/pointers.png" width="288" alt="Paw cursor on dark and light backgrounds, with the pressed state in the middle"></p>

Open **Settings → Exploration settings** and use the bottom row to cycle between Compact, Comfortable (default), and Wide, or turn the themed pointer off. The pointer only changes inside desktoppet. [Custom PNG cursors](MODDING.md#cursor) can be supplied per pet.

## Window exploration

**New in v0.4** · Drag Mochi close to the top edge of a window. When a short line appears, release slowly. Mochi can sit there, ride along when you move the window, and land on the next available ledge when you minimize it.

<p align="center">
  <img src="docs/exploration.gif" alt="Mochi climbing, peeking over a ledge and sitting on a sample window" width="336">
</p>

The animation above uses an illustrative window frame. For an easy first jump, move a wide, non-maximized window so its top edge is about one pet height above the taskbar. Keep the area above it clear. Open the feather menu and choose the star. A high ledge may need an intermediate step or a climb up the window's exposed left side.

<p align="center">
  <img src="docs/en-explore.png" alt="Jump, climb, sit, look down, return to ground and motion preview" width="306">
  <img src="docs/en-roam.png" alt="Autonomous activities, exploration mode, climbing, ledges and click settings" width="306">
</p>

**Autonomous activities are on by default.** Toggle them in **Settings → Exploration** or the tray menu. Turning them off stops spontaneous movement and random performances. Manual commands, care reminders and automatic sleep still work.

In Standard or Active mode, an idle pet can take a short walk after about eight seconds, even with a stationary pointer and no suitable windows. Hungry or sad pets walk more slowly. A care cue may play first. Move the pointer to prompt a chase. Your pet follows it across the desktop and stops nearby, leaving room to click. Hold the pointer near your pet for about 0.7 seconds for a single grab attempt. On longer outings, your pet prefers to climb or jump onto the active window and settle on the ledge. Leave space above the window and beside its left edge. Manual placement gives your pet at least a minute to stay put.

**Multiple monitors work by default.** Keep the pointer in another monitor's work area for about 1.5 seconds. An idle pet can walk across shared edges, take a route through intermediate displays, or climb and descend between stacked screens. If the screens only touch at a corner or no path fits, the pet reappears at a safe spot on the destination screen. After arrival it waits 12 seconds in Standard mode or 6 seconds in Active before crossing again. Choose Manual to keep travel under your control.

Focus, position lock, click-through, meals, games, sleep and scheduled activities prevent new chases and visits. These interactions grant no care rewards. Route selection uses pointer position, window geometry and foreground status. Window titles and contents stay private.

## Desktop-wide feeding and games

Move between monitors while playing. The pet and the targets inside corner marks catch clicks. The rest of the desktop stays usable. Press Esc or right-click the pet to stop. Unlock the pet's position for fetch and chase.

- **Feed.** Food follows the pointer without a click. Pause at the mouth to feed. For food marked “Grill first”, hover over the grill for 1.2 seconds until the meter fills, then move to the mouth.
- **Fetch.** Drag and flick a toy, pause before releasing to drop it, or click for a quick toss. **Catch a star** ends on the first pickup. In multi-round games, wait for the toy to return before throwing again.
- **Chase.** Lead the light with the pointer and pause for a catch. Guide it above a reachable window ledge to encourage a climb or jump. Lower it if there is no route. **Fireflies** ends on the first catch. In multi-round games, move again to start the next round.
- **Rings.** Guide the pointer through the middle or click a ring. Later rings can fly to other monitors.

See [Sprig’s grill and progress bar](docs/grill.png) and the [window and input guide](docs/WINDOWS.md) for gestures, settings, and limitations.

## Quick start

**Windows 10 or 11, x64.** The portable build includes the .NET runtime. No account, internet connection, or Codex installation is needed to play.

1. Get the Windows x64 ZIP from **Releases**, if available. You can also download the `desktoppet-win-x64` artifact from a successful **Windows desktop build** run under **Actions**.
2. Extract the entire ZIP to a writable folder. Keep `desktoppet.exe` and the `Pets` folder together.
3. Run `desktoppet.exe`. Look near the lower-right corner of the screen that contains your pointer. Right-click the pet to open its menu.
4. Choose **My Pets** at the bottom left, then click a portrait to switch. Mochi greets you on first launch and your selection is saved for next time.

<p align="center"><img src="docs/en-pets.png" alt="Pet picker showing all three installed pets" width="290"></p>

**Lost your pet?** Click the system tray icon to bring it to the current screen and turn off click-through mode. Right-click the tray icon to open settings or quit.

## Life on your desktop

Mochi has 37 animations across 275 frames. Watch for a hungry glance, a playful hop, or a sleepy stretch. Each pet keeps its own stats, and they stay unchanged while the app is closed.

**Right-click your pet and hover over Food, Mood or Energy** to see the current value, affected actions and recovery conditions in the menu header. Move away to dismiss the tip or click the meter for details.

Light bubbles show pet reactions using icons only. Dark system notices display instructions, restrictions and results. Both disappear automatically and let clicks pass through. [View the energy tooltip](docs/en-status.png).

<p align="center">
  <img src="docs/en-home.png" alt="Pet menu with fullness, mood, energy, and six activity buttons" width="306">
  <img src="docs/en-settings.png" alt="Settings with launch at sign-in, size, focus mode, position lock, full-screen hiding, and click-through" width="306">
</p>

| Try this | What happens |
| --- | --- |
| Click, double-click, or stroke the pet’s head | Each left click on an awake pet adds one mood point. Double-click for a signature move and two points in total. Stroke the head back and forth for about a second. |
| Drag and release | Carry your pet between monitors or give it a gentle toss. Scroll over it to resize. |
| Feed | Move the pointer to the mouth. Toast special snacks at the grill first. |
| Play | Toss yarn or guide a light around the screen. The menu shows the current reward and energy cost before you start. |
| Study or work | Keep each other company. Shared activity time earns new titles at 10 minutes, 1 hour, 5 hours, and 20 hours. |
| Rest | Sleep restores energy. Click to wake your pet after a scheduled nap. It wakes on its own after dozing off. |
| Right-click or press Esc | Put away a toy or close the menu. The active app may also receive Esc. |

**Focus mode** reduces wandering and spontaneous reactions. You can also lock the pet in place, let clicks pass through it, or hide it while a full-screen app is active.

**Launch at sign-in** is off by default. To enable it, open Settings using the gear button and turn on the top switch. This creates `desktoppet.lnk` in your Windows user’s Startup folder. You can inspect it with **Win + R** → `shell:startup`. Turn the switch off before moving the app, then turn it back on at the new location.

## Care

**A meal restores fullness. A nap restores energy. Click or play to raise mood.** New pets start with 72 fullness, 40 mood, and 75 energy. Right-click your pet and select any meter to see how it changes and what to do next.

<p align="center">
  <img src="docs/en-mood.png" alt="Recent mood gains, game rewards and remaining comfort time" width="306">
  <img src="docs/en-food.png" alt="Mochi's meal, toy, and snack with live care previews" width="306">
</p>

Try a pudding as a first snack. Save the fish biscuit for when fullness drops to 55 or below. Mochi plays with an ice berry, so it counts as attention rather than a meal.

Each click adds **1 mood point**. Completing a game awards **10 points per round** in one payout. A three-round game raises a new pet from 40 to 70, the happy threshold. Clicks and games have no mood cooldown and refresh 90 minutes of comfort. Mood stops at 100. Food and strokes keep their own cooldowns. See the [care guide](docs/CARE.md) for details.

## Make a pet

A minimal pet needs two files. Put a transparent 192 × 208 image named `atlas.png` in `Pets/sprout/`, then save this as `Pets/sprout/pet.json`.

```json
{
  "id": "sprout",
  "name": "Sprout",
  "careLabel": "Water",
  "foods": [
    { "label": "Rainwater", "kind": "meal", "icon": "bowl" },
    { "label": "Dew", "kind": "snack", "icon": "berry" }
  ],
  "games": [
    { "label": "Chase the light", "icon": "light", "template": "chase", "rounds": 3 }
  ]
}
```

Open **My Pets** at the bottom left of the home menu, then choose **Reload**. You can switch pets without restarting. To start with a full set of animations, copy `Pets/mochi/` and give the copy a unique `id` and `name`. Keep that ID stable so the pet retains its stats. The new `exploration` settings are optional. Older pets can still use platforms without the new climbing or sitting frames.

- [Modding guide](MODDING.md) and [agent instructions](AGENTS.md) cover animation anchors, custom props, needs, game templates, and validation. Both guides are in Simplified Chinese.
- [Pet schema](schemas/pet.schema.json) and [motion schema](schemas/motions.schema.json) describe the JSON formats for editors and coding agents.
- [External artwork and local packs](docs/EXTERNAL-PETS.md) includes an agent prompt, an atlas mapping example and a release checklist for art outside the project license.

## Build from source

Install the **.NET 10 SDK** on Windows x64. Open PowerShell in the repository root. The initial restore may need NuGet access.

```powershell
dotnet build src/desktoppet.csproj -c Release
dotnet run --project src/desktoppet.csproj -c Release
```

The app uses C#, WinForms, Win32 layered windows, and System.Drawing. The source lives in `src/`. A normal build reads the PNG and JSON files already in `Pets/`. The optional tools in `Tools/Mochi/` use Node.js and `pngjs`. Run `node Tools/Mochi/check.cjs sprig` to check an atlas. Substitute `mochi` or `taro` to select a different pack. Running `build.cjs` with a pet ID overwrites that pet’s atlas and motion data. The optional gallery generator `samples.cjs` also requires `sharp`.

### Run the checks

Run the last two commands from an interactive Windows desktop. The window test briefly opens its own foreground application for hit testing. Leave the pointer away from the test area.

```powershell
foreach ($pet in 'mochi','sprig','taro') {
    dotnet run --project src/desktoppet.csproj -c Release -- --check-mod "Pets/$pet"
    if ($LASTEXITCODE) { throw "Invalid pack: $pet" }
}
dotnet run --project src/desktoppet.csproj -c Release -- --verify
dotnet run --project src/desktoppet.csproj -c Release -- --smoke
dotnet run --project src/desktoppet.csproj -c Release -- --window-test
```

| Check | Report |
| --- | --- |
| Load a pet pack and validate its configuration | `artifacts/mod-check.json` |
| Test interactions, care, saves, animations, and startup shortcuts | `artifacts/checks/result.txt` |
| Verify window visibility, menu input, and click-through | `artifacts/smoke/result.txt` |
| Probe the play area and attach to a separate test window | `artifacts/windows/result.txt` |

Tests use separate saves and a temporary shortcut directory. They leave your Windows startup settings alone. The verification suite includes a legacy save migration, cooldown boundaries, and an eight-day care simulation.

### Package a portable release

```powershell
.\build.ps1
Compress-Archive -LiteralPath .\dist\desktoppet-public -DestinationPath .\dist\desktoppet-win-x64.zip -Force
```

Start with a clean output directory. The script copies the self-contained executable, all three sample packs, the guides, the schemas, and the license into `dist/desktoppet-public/`. It leaves any existing extra files in place.

### Publish with a Git tag

Branch pushes, pull requests, and manual runs of **Windows desktop build** produce a downloadable Actions artifact. Only pushing a **new** stable tag such as `v0.5.0` publishes a GitHub Release. Check that the tagged commit includes `.github/workflows/windows.yml` and that the tag matches the `<Version>` in `src/desktoppet.csproj` with a lowercase `v` prefix.

For example, with project version `0.5.0` and an unused tag, run these commands from the public repository. Push the branch first and check that its Actions run passes.

```powershell
git push origin master
git tag -a v0.5.0 -m "desktoppet v0.5.0"
git push origin refs/tags/v0.5.0
```

The tag run checks the three bundled pets, runs offline tests, and builds the public Windows app. A separate job uses the built-in GitHub token with `contents: write` to publish the ZIP, a SHA-256 checksum and generated release notes. No personal token is required. The job verifies the version and commit and leaves an existing release unchanged.

For the next release, update and commit the project version first, then use the matching new tag. Check **Actions → Windows desktop build** for errors. Re-run failed jobs for transient errors. If you need to change code, publish a new version instead of moving a published tag.

## Saves and updates

The public build saves progress in `%LOCALAPPDATA%\desktoppet\profile.json`. The personal build uses `personal.json` in the same directory. Check `pet.log` there if a pack fails to load.

Feeding and play pause study or work. Switching pets ends the current activity and keeps the time earned. If you quit during an activity, offline credit stops at its scheduled end.

**Upgrading** — Quit the old app from the tray. Extract the new release into its own folder, then copy over your custom pet directories without changing their IDs. Keep the new built-in packs unless you have intentionally customized them. If the app path changes, turn launch at sign-in off in the old build and back on in the new one. Version 0.6 reads v0.4 and v0.5 saves directly. Existing saves without a language setting default to Automatic.

On first load of an older save, v0.4 keeps the original alongside it as `profile.json.pre-v04.bak` or `personal.json.pre-v04.bak`. Titles, pet IDs, settings, meters, comfort time and cooldowns carry over. Window attachments are temporary. Mood values below 20 rise to the floor introduced in v0.3. If you roll back, close the app first and use a copy of the backup to restore the old save.

To uninstall, disable launch at sign-in, quit, and remove the app folder. You can keep your local saves for a future installation.

## License

The project’s original code, documentation, and artwork for Mochi, Sprig, and Taro are available under the [MIT License](LICENSE). You may use, modify, redistribute, and sell them. Include the copyright and permission notices with copies or substantial portions.

Third-party components and separately supplied character artwork remain subject to their own licenses.
