# Windows, walls and desktop-wide play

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

| Preset | Body padding | Toy pickup radius | Ring click radius |
| --- | ---: | ---: | ---: |
| Compact | 6 px | 32 px | 34 px |
| Comfortable | 16 px | 46 px | 48 px |
| Wide | 24 px | 54 px | 56 px |

The targets scale with pet size and display DPI. The bottom-right tile toggles the pet's cursor. The colored badge signals a valid left-click. Plain game space still catches stray clicks. A moving ring still scores when the pointer enters its inner area, while clicking works in the larger outer margin. Chasing lights uses pointer movement alone. During click-through mode, the app leaves your pointer alone. Dangling feet stay clear of the title bar.

![Illustration of the protected play area and its corner marks](game-area.png)

Food, rings, thrown toys and lights travel across the desktop. The corner marks surround just the current target, grill or toy handoff. Blank space within the marks catches stray clicks without scoring. The pointer can leave the marks. A drag started on a throwable toy stays captured until release. The pet remains available for right-click cancellation.

- Right-click inside or press Esc to put away a toy. The active app can also receive Esc. A recent release point may retain a small guard for the Windows double-click interval.
- Move food directly to the mouth. If a grill appears, keep the food there until the bar fills, then move it to the pet. Toasting alone never awards care.
- A quick flick sends a toy farther. The pet runs to the landing spot and picks it up. In chase games, guide the light above a reachable ledge for a climb, then pause near the pet. Sprig's star and firefly games end after one pickup or catch. In multi-round games, wait for the next toy or move the pointer again. Position lock prevents starting either moving game.
- Rings fly across the desktop and can visit other screens. The marks dim after 15 seconds of inactivity. Play normally ends after 30 seconds without input. A held drag does not time out.
- Use the ball icon under exploration settings for a clearer border. Global click-through takes priority. Click the tray icon to recall the pet and restore interaction.
- An invalidated ledge can interrupt play after the current press. Interrupted actions do not earn rewards.

## Autonomy and limits

**Autonomous activities** is the top switch in **Settings → Exploration** and a check mark in the tray menu. It starts on, including for older profiles. Switching it off stops automatic trips, pointer responses and random idle actions. Manual commands, care cues and sleep remain available. The switch preserves your exploration mode.

Click the feather tile to cycle through Off, Manual, Standard (default) and Active. Standard and Active allow the following responses after about eight seconds without interacting with the pet. You can keep using other apps.

- **Take a stroll.** When no other activity takes priority, a pet with `run` in its idle actions and motion library can walk along the floor or its ledge. A stationary pointer, even over the pet's head, does not restart the idle timer. A hungry or sad pet walks more slowly but can still follow the pointer and cross screens. A care cue may play first. Sleep takes priority at low energy.
- **Follow the pointer.** The pet adjusts speed to the remaining distance, turns with the pointer and slows down near it. It stops short of the pointer to leave room for clicks. A chase can cross screens or use reachable ledges. Without a suitable ledge it follows the pointer horizontally along the floor. Pressing a mouse button interrupts pursuit. Chases have a cooldown of at least 45 seconds in Standard or 24 seconds in Active.
- **Grab attempt.** Pause within about 1.4 pet widths of the body center for 0.7 seconds. The pet reaches toward the pointer once and retracts. Move away and return to trigger another attempt after at least eight seconds. This response works during chase cooldown and never grants a care reward.
- **Visit the active window.** On a longer outing the pet favors a foreground window with a visible ledge that has been available for two seconds. It can climb, jump or look down from its perch. Switching windows during the approach or climb ends the visit. When no route fits, the pet can use its ordinary exploration choices.

Standard allows up to two longer outings in ten minutes, with a typical three-to-six-minute cooldown. Active shortens the wait. A manual placement gives the pet at least a minute before autonomous travel. The pet may still react or settle in place.

Focus and click-through suppress autonomous travel. Position lock detaches the pet and fixes its screen coordinates. Sleep, activities, pointer proximity, hunger, fatigue and mood affect when it explores. Exploration never earns care points or spends extra energy. The app does not save other applications' window handles or a pointer history.

The app uses visible top-level window rectangles and stacking order, without reading titles or screen contents. Special overlays, irregular transparent windows, maximized windows and narrow edges can be skipped. Rectangular bounds are conservative. Unplugging a display or losing an attachment can cause a return to the work area.

## Multiple monitors

Cross-screen travel follows the **Autonomous activities** switch and works in Standard and Active modes. Leave the pointer on another monitor for about 1.5 seconds while your pet is idle. It can leave a ledge, walk across several displays, then resume pursuit. The crossing has its own travel time. After arrival the pet waits 12 seconds in Standard or 6 seconds in Active before setting out for another screen. With a stationary pointer, a longer outing can instead follow keyboard focus to a suitable window on another monitor.

The pet uses the display layout in Windows, including portrait orientations, offsets, negative coordinates and each monitor's taskbar. A route can turn a corner through intermediate screens. At different floor heights the pet can climb or drop. If there's only a corner contact, a gap, or insufficient clearance for the available motions, it reappears safely on the destination floor. The input area skips taskbars and gaps. Reconfiguring the displays interrupts the current route and lets the pet plan again.

## Verification

Run `--verify` for simulated geometry, motion, cooldowns and input maps. Run `--smoke` and `--window-test` on an interactive Windows desktop. The latter briefly brings its own separate test window to the foreground, checks native hit targets and routes counter messages exclusively to that test process. It never generates physical mouse input. Avoid covering the test window while it runs.

[Back to README](../README.md) · [Pet pack reference](../MODDING.md)
