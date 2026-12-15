# Caring for your pet in v0.3

Right-click your pet and select **fullness**, **mood**, or **energy**. The three meters run left to right. Select the same meter again to return home. The details show what changed and offer shortcuts to food, games, or rest. Desktop animations convey how your pet feels without showing a status bar.

When your pet settles, hover over the bowl, broken heart or moon to see the effect and recovery advice. The icons share the same rules as the meters. Hunger, low mood and fatigue slow walks and chases by 25% in total, even when several apply. Fatigue also pauses spontaneous climbs and ledge jumps. At 20 energy or less autonomous travel stops. The moon stays visible through an automatic nap until your pet wakes. Icons step aside during movement, menus, feeding, games and motion previews. They never capture clicks or award care points.

## A first day together

A new pet starts with **72 fullness, 40 mood, and 75 energy**. It feels calm but a little shy. The first 90 minutes are a settling-in period. Try a gentle stroke and finish a game. Those two actions can raise mood by four points. Playing again still animates the pet even if the hour’s reward has been spent.

If you leave the pet alone for five awake hours, it reaches about 22 fullness, 34.75 mood, and 45 energy. A stroke, meal, and game bring those values to 65, 38.75, and 41. Hunger clears immediately. Mood is still low. Come back an hour later for a stroke and a game to bring mood to 42.75 and return to calm.

## What changes each meter

| Action | Fullness | Mood | Energy |
| --- | ---: | ---: | ---: |
| Stroke the head back and forth for about one second | 0 | +1 | 0 |
| Eat a meal at 55 fullness or lower | +45 | +2 | 0 |
| Eat a snack at 85 fullness or lower | +12 | +1 | 0 |
| Bat a food item away as a toy | 0 | +1 | 0 |
| Finish a game | −2 | +3 | −4 |
| Spend an hour awake | −10 | See below | −6 |
| Study or work for an hour | −10 | See below | −12 total |
| Sleep for an hour | −4 | 0 | +3 per minute, up to 100 |

These are default changes before limits. Mods can customize the amounts within the mood caps. Clicks, double-clicks, dragging, animation previews, unattended activities, and cancelled interactions grant no mood points. A refused meal consumes no reward or digestion time. Each pet keeps its own limits.

- **Food.** Meals and snacks each need 30 minutes to digest. They have separate digestion timers but share one mood reward. If a pet is full it will turn down the offer.
- **Play.** A complete game earns its reward on the final hit. Only the first three completed games in any rolling 30 minutes affect fullness and energy. Every game uses the same game timer.
- **Sleep.** At 25 energy or lower, your pet gets sleepy. At 20 or lower, it dozes off at the next idle opportunity, even in focus mode. It finishes the current activity first. It wakes automatically at 75, about 18 minutes and 20 seconds from 20. If you ask it to rest, click to wake it. A wake-up leaves a brief opportunity to interact before another automatic nap.

## Why a pet can still be happy at 68

Mood enters the happy state at 70 and leaves it at 65. Low mood starts at 35 and lasts until 40. This gives each expression time to settle. A pet that has never reached 70 may still be cheerful at 68, while a pet coming down from 72 stays happy at 68. The pet remembers its state across restarts.

Hunger starts at 30 and clears at 40. At 20 or lower, the pet is very hungry. At 85 or above it is very full. Sleepiness clears at 40 energy. A hungry pet can also be happy or sad. The two cues can appear together. Focus mode suppresses spontaneous requests. Requests are spaced at least 20 active minutes apart.

## Reward timing

- Stroking, feeding, and completing a game each qualify once in a rolling 60 minutes. Batting an item away shares the stroke timer. Different foods or games share their category timer.
- Each qualifying action resets comfort time to 90 active minutes. Extra interactions in the same category during its cooldown do not extend it. Even at the mood cap, a fresh qualifying action restores comfort.
- The combined gain is limited to 4 points in any 60 minutes and 14 points in any 24 hours. Only actual points awarded count toward the limits. If just one point remains, a three-point game awards one. The oldest credit expires exactly at its own time boundary. Midnight never resets a budget.
- Once comfort runs out, awake mood falls by 1.5 points per hour, or 2 while very hungry. It stops at 20. Sleep uses comfort time without raising or lowering mood.
- Only the visible, selected pet ages. Switching pets, quitting, system suspension, and full-screen hiding do not deduct offline care. Digestion and reward timers use real elapsed time. Offline study or work can still count toward your title, up to the scheduled end.

## Example routine

The regression simulation starts an eight-hour session at the same time each day. Visits are evenly spaced from the start of each session. Each visit includes one stroke, a meal if fullness is 55 or less, and one completed game. Day eight has no visits.

| Visits per day | First happy day | End of day 7 | End of day 8 |
| --- | --- | ---: | ---: |
| None | Not reached | 20 | 20 |
| Four in the first four minutes | Not reached | 20 | 20 |
| Two spread out | Not reached | 44.5 | 29.5 |
| Three spread out | Day 4 | 88.8 | 75.4 |
| Four spread out | Day 3 | About 99 | 85.5 |

The simulation checks game balance. You can play at your own pace. You can run it from the source tree with `dotnet run --project src/desktoppet.csproj -c Release -- --verify`.

[Back to the project](../README.md) · [Modding guide](../MODDING.md)
