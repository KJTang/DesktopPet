# Windows, walls and play areas · v0.4.1

Open the pet menu with a right-click. Select the **feather** for exploration. The bottom-right link opens exploration settings from either this page or the gear menu. **My Pets** now lives in the lower left of the home menu.

## Place your pet

Try a wide, ordinary window with space above it. Drag the pet until its feet are near the top edge. A short line marks a safe landing. Pause briefly and release. A fast fling keeps its momentum. The pet can rise through a ledge and land on a visible platform on the way down.

To climb, drag near the exposed left side of a window or an outer side of your desktop. Pause for about a quarter second until a paw appears, then release. The pet needs a path to the top. A shared boundary with a second monitor is a passage. The pet only climbs outer edges. A wall next to window controls is generally excluded.

| Menu position | Command |
| --- | --- |
| Top left | Jump to a nearby window. The pet can approach on foot or use one intermediate ledge. |
| Top right | Walk to an accessible side and climb. Screen edges lead to a slide and kick. |
| Middle left | Sit and swing the feet, or stand up again. |
| Middle right | Lean over the edge and look down. |
| Bottom left | Drop to the work-area floor, skipping shelves on the way down. |
| Bottom right | Preview motion clips without movement or rewards. |

A standard leap reaches roughly 1.6 pet heights up and three body lengths across. If no ledge is close enough, try dragging the pet onto one. While attached, the pet moves with the window. A sudden shift can trigger a balancing pose. A missing, covered or tiny ledge makes it fall to the next safe surface. Work, study and sleep can resume after landing.

## Play without stray clicks

**Settings → Exploration settings → Click area** is the bottom-left tile. It cycles through these presets at the default pet size and 100% Windows display scaling.

| Preset | Body padding | Food and toy pickup radius | Ring click radius |
| --- | ---: | ---: | ---: |
| Compact | 6 px | 32 px | 34 px |
| Comfortable | 16 px | 46 px | 48 px |
| Wide | 24 px | 54 px | 56 px |

The targets scale with pet size and display DPI. The bottom-right tile toggles the pet's cursor. The colored badge signals a valid left-click. Plain game space still catches stray clicks. A moving ring still scores when the pointer enters its inner area, while clicking works in the larger outer margin. Chasing lights uses pointer movement alone. During click-through mode, the app leaves your pointer alone. Dangling feet stay clear of the title bar.

![Illustration of the protected play area and its corner marks](game-area.png)

The corner marks enclose a **local play area**. The whole rectangle is protected, including empty space, a ring's center, and the gaps between throws. Each toy still has its own scoring or pickup rule. Clicks outside the marks work normally. Only a gesture started inside belongs to the game.

- Right-click inside or press Esc to put away a toy. The active app can also receive Esc. A recent release point may retain a small guard for the Windows double-click interval.
- Move the pointer within the marks in chase games. The target waits at the edge when you leave. Without input the marks dim after 15 seconds and play ends after 30 seconds. A held drag does not time out.
- Use the ball icon under exploration settings for a clearer border. Global click-through takes priority. Click the tray icon to recall the pet and restore interaction.
- A new game can be declined if neither side leaves space around window buttons. If its supporting window moves away, the game closes after the current press. Interrupted actions do not earn rewards.

## Autonomy and limits

Cycle the first setting to choose Off, Manual only, Standard (default), or Active. Other controls toggle wall climbing, window ledges, and the play-area outline. Standard allows up to two autonomous outings in ten minutes, with a typical three-to-six-minute cooldown. Active shortens the wait. A manual placement gives the pet at least a minute before autonomous travel. The pet may still react or settle in place.

Focus suppresses new autonomous travel. Position lock detaches the pet and fixes its screen coordinates. Sleep, activities, pointer proximity, hunger, fatigue and mood affect when it explores. Exploration never earns care points or spends extra energy. The app does not save other applications' window handles.

The app uses visible top-level window rectangles and stacking order, without reading titles or screen contents. Special overlays, irregular transparent windows, maximized windows and narrow edges can be skipped. Rectangular bounds are conservative. Unplugging a display or losing an attachment can cause a return to the work area.

## Verification

Run `--verify` for simulated geometry, motion, cooldowns and input maps. Run `--smoke` and `--window-test` on an interactive Windows desktop. The latter briefly brings its own separate test window to the foreground, checks native hit targets and routes counter messages exclusively to that test process. It never generates physical mouse input. Avoid covering the test window while it runs.

[Back to README](../README.md) · [Pet pack reference](../MODDING.md)
