# Caring for your pet

Right-click your pet and select **fullness**, **mood**, or **energy**. The three meters run left to right. Select the same meter again to return home. The details show what changed and offer shortcuts to food, games, or rest. Desktop animations convey how your pet feels without showing a status bar.

Hover over any meter to see an illustrated tip in the menu header. It shows the current value and how to help, including how to wake a sleeping pet. Hunger, low mood and fatigue slow walks and chases by 25% in total, even when several apply. Fatigue also pauses spontaneous climbs and ledge jumps. At 20 energy or less autonomous travel stops. Light bubbles display reactions with icons only. Dark system notices provide instructions and results. Both disappear automatically, let clicks pass through and never award care points.

## A first day together

A new pet starts with **72 fullness, 40 mood, and 75 energy**. The first 90 minutes are a settling-in period. A single three-round game raises mood to 70, the happy threshold. Three one-round games do the same.

After five awake hours without interaction, a new pet has about 22 fullness, 34.75 mood, and 45 energy. A stroke, meal, and one-round game bring those values to 65, 47.75, and 41. Both hunger and low mood clear in one visit.

## What changes each meter

| Action | Fullness | Mood | Energy |
| --- | ---: | ---: | ---: |
| Left-click an awake pet | 0 | +1 per click | 0 |
| Stroke the head back and forth for about one second | 0 | +1 | 0 |
| Eat a meal at 55 fullness or lower | +45 | +2 | 0 |
| Eat a snack at 85 fullness or lower | +12 | +1 | 0 |
| Bat a food item away as a toy | 0 | +1 | 0 |
| Finish a game | −2 | +10 × rounds | −4 |
| Spend an hour awake | −10 | See below | −6 |
| Study or work for an hour | −10 | See below | −12 total |
| Sleep for an hour | −4 | 0 | +3 per minute, up to 100 |

These are default changes before limits. A double-click counts as two clicks. Dragging, waking, opening menus, animation previews, unattended activities and cancelled interactions grant no mood points. A refused meal consumes no reward or digestion time. Each pet keeps its own limits.

- **Food.** Meals and snacks each need 30 minutes to digest. They have separate digestion timers but share one mood reward. If a pet is full it will turn down the offer.
- **Play.** A complete game earns its reward on the final hit. Mods can specify a lower total using the game's `mood` field, including zero. Only the first three completed games in any rolling 30 minutes affect fullness and energy.
- **Sleep.** At 25 energy or lower, your pet gets sleepy. At 20 or lower, it dozes off at the next idle opportunity, even in focus mode. It finishes the current activity first. It wakes automatically at 75, about 18 minutes and 20 seconds from 20. If you ask it to rest, click to wake it. A wake-up leaves a brief opportunity to interact before another automatic nap.

## Why a pet can still be happy at 68

Mood enters the happy state at 70 and leaves it at 65. Low mood starts at 35 and lasts until 40. This gives each expression time to settle. A pet that has never reached 70 may still be cheerful at 68, while a pet coming down from 72 stays happy at 68. The pet remembers its state across restarts.

Hunger starts at 30 and clears at 40. At 20 or lower, the pet is very hungry. At 85 or above it is very full. Sleepiness clears at 40 energy. A hungry pet can also be happy or sad. The two cues can appear together. Focus mode suppresses spontaneous requests. Requests are spaced at least 20 active minutes apart.

## Reward timing

- Clicks and completed games award mood every time, up to 100. Recent gains in the menu include the actual points awarded.
- Strokes and food each qualify once in a rolling 60 minutes. Toys share the stroke timer. These categories together grant at most 4 points per hour and 14 per 24 hours. Clicks and games are exempt from both limits.
- Every direct click, completed game and qualifying care action resets comfort time to 90 active minutes, even at maximum mood.
- Once comfort runs out, awake mood falls by 1.5 points per hour, or 2 while very hungry. It stops at 20. Sleep uses comfort time without raising or lowering mood.
- Only the visible, selected pet ages. Switching pets, quitting, system suspension, and full-screen hiding do not deduct offline care. Digestion and reward timers use real elapsed time. Offline study or work can still count toward your title, up to the scheduled end.

## Example routine

The regression simulation starts an eight-hour session at the same time each day. Visits are evenly spaced from the start of each session. Each visit includes one stroke, a meal if fullness is 55 or less, and one completed game. Day eight has no visits.

| Visits per day | Rounds per game | First happy day | End of day 7 | End of day 8 |
| --- | ---: | --- | ---: | ---: |
| None | — | Not reached | 20 | 20 |
| One | 1 | Not reached | 44.8 | 29.4 |
| One | 3 | Day 1 | 88.0 | 72.7 |
| Two spread out | 1 | Day 2 | 96.7 | 81.7 |
| Three spread out | 1 | Day 1 | 98.2 | 84.9 |
| Four spread out | 1 | Day 1 | 99.2 | 85.5 |
| Four in the first four minutes | 1 | Day 1 | 87.9 | 72.1 |

The simulation checks game balance. You can play at your own pace. You can run it from the source tree with `dotnet run --project src/desktoppet.csproj -c Release -- --verify`.

[Back to the project](../README.md) · [Modding guide](../MODDING.md)
