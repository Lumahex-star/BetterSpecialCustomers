# Better Special Customers

Make the Special Customer groups worth your time. They buy far more, they remember how you treat them, and each group's leader now has a job for you.

> **AI disclosure:** A large part of this mod was produced with AI. The code, the quest and dialogue text, and this description were written largely with Claude, Anthropic's AI assistant, working from my design decisions. I (Lumahex) chose what the mod should do, directed the work, and tested it in the game, but I did not write most of the code by hand. Please keep that in mind when you report problems, and see **Known issues** below.

---

## New in 1.2.0

- **Club Brawl:** Diesel Rodd's second job. A rival biker gang has gathered somewhere in town; take them all out.
- **Tougher bikers:** the informant fights back when provoked, and the bikers look angry, not scared, when hit.
- **Better-dressed targets:** the informant and the auditor wear their proper outfits again, and every biker gets a random look.
- **Loose Lips moves around:** the informant hides in a different building each time.
- **Per-job rewards:** every job has its own XP setting, and each job's cash has its own setting.

**Updating from 1.1.0:** finish any open job first. A job that's open when you update can't be picked up again. The reward settings were renamed after their jobs, so if you changed any, set them again.

## New in 1.1.0

- **Krystal's Cosmic Caps:** the hippies' job now hands you a brick of an exclusive purple shroom. Deliver it, or keep it and face the hippies.
- **Settings:** change the buy cap, relationship numbers and quest rewards from your mod manager.
- **Sturdier saving** of relationships. Your 1.0.0 saves carry over.

---

## What it does

### Higher buy limits
Vanilla groups stop buying at 120 units, and the game's own formula already reaches that at the top rank, so higher ranks did nothing. This mod replaces it with a straight line from each group's normal starting amount up to **200 units at Kingpin**.

### Relationships
Every Special Customer group now has its own relationship with you, from 0 to 5, using the same level names as the game's own relationships (Hostile, Unfriendly, Neutral, Friendly, Loyal).

- **It changes how much they buy.** The group's limit is multiplied by **x0.5** at relationship 0, **x1.0** at 2.5 and **x1.5** at 5. Every group starts at 2.5, so a fresh game plays like vanilla until you start building relationships.
- **You earn it by selling.** Sell a group at least **75% of their limit** during a visit and the relationship goes up by **0.5**. It can only rise once per visit, and it takes effect on their **next** visit.
- **Hurting a group costs you.** Attacking, aiming at or killing their customers, or failing a pickpocket on them, lowers the relationship. Each action has a short cooldown, so one fight doesn't wipe it out.
- **It's saved with your game,** per group. If you remove the mod, your save still loads.

At the top rank and top relationship a group can buy up to **300 units**.

### Quests from the group leaders
Open a leader's dialogue and ask for work. Each visit there is a **50% chance** they have a job (decided once per visit, and adjustable in the settings). Finishing a job pays its reward and adds **+0.5** to your relationship with the group. Each job can be done once per visit, and an unfinished job is dropped when the group leaves. Diesel Rodd has two jobs: Loose Lips (75% of the time) and Club Brawl (25%).

| Group | Leader | Job | Reward |
|---|---|---|---|
| Bikers | Diesel Rodd | **Loose Lips.** A club informant is hiding somewhere in town (a different building each time). Knock on the door to bring him out, then deal with him. He fights back. | $5,000 and 100 XP |
| Bikers | Diesel Rodd | **Club Brawl.** A rival biker gang of 3 to 6 has gathered somewhere in town, marked on your map. Get close or start a fight and the whole gang comes at you. Bigger gangs and more guns turn up at higher ranks. | $7,500 and 200 XP |
| Businessmen | Johnny Smith | **The Audit.** An auditor follows a daily routine around town. Find him and deal with him. | $5,000 and 100 XP |
| Hippies | Krystal Bird | **Special Delivery.** Carry a brick of Krystal's Cosmic Caps from one dead drop to another within 2 days. Or keep it... | Grow supplies (3 Extra Long-Life Soil, 3 Speed Grow, 3 PGR, 3 Fertilizer) and 100 XP |
| Party Bus | Chad Chaddington | **Spread the Word.** Invite 5 townspeople to the Party Bus. Some will say no. | $2,500, 5 Energy Drinks and 100 XP |

### Krystal's Cosmic Caps
A shroom product only Krystal has, and the package in the hippies' job.

- **$98 a unit** (1.5x regular shrooms), about **$1,960** a brick of 20.
- The exclusive **Cosmic** effect: NPCs who take it move a little slower.
- **40% addictive**, deep purple with violet and teal spots, as a brick and unpacked.
- Can't be grown, cooked or mixed.
- **Deliver it** to the second dead drop within 2 days and the hippies collect it, then tell Krystal for your reward.
- **Or keep it.** If it isn't delivered in time, or the hippies leave town first, the job fails, the hippies lose **1.0** relationship with you, and the shrooms are added to your Product Manager so you can sell them. Unpacking the brick counts as keeping it.

The bikers' and businessmen's jobs involve violence against NPCs. The targets are new characters made for the jobs, with a random name and look each time.

### Settings
Your mod manager's config editor (r2modman, Gale, Thunderstore Mod Manager) shows three sections, or edit `UserData/MelonPreferences.cfg` by hand with the game closed. They appear after you've started the game once with the mod. Restart the game after changing them.

- **Buy Limits & Relationships:** max buy quantity (200), starting relationship (2.5), buy multiplier at relationship 0 and 5 (x0.5 and x1.5), relationship gained per visit (0.5), share of the limit you must sell for it (75%), penalties for punching, aiming at, pickpocketing and killing customers (0.25, 0.25, 0.25, 1.0) and their cooldown (20 seconds).
- **Quests:** chance a leader has a job (50%), relationship reward (0.5), cash and XP for each job (Loose Lips $5,000 and 100 XP, Club Brawl $7,500 and 200 XP, The Audit $5,000 and 100 XP, Special Delivery 100 XP, Spread the Word $2,500 and 100 XP), and a debug mode that guarantees jobs.
- **Debug:** detailed logging (off). Turn it on to see what the mod is doing in the log.

---

## Requirements

- Schedule I
- [MelonLoader](https://melonwiki.xyz/)
- [S1API](https://github.com/ifBars/S1API) **3.2.1 or later** (used by the quests). Older versions don't support Krystal's Cosmic Caps.

## Installation

1. Install MelonLoader for Schedule I if you haven't already.
2. Install S1API for your version of the game (Mono or IL2CPP).
3. Put the mod's `.dll` in your game's `Mods` folder:
   - `BetterSpecialCustomers_Mono.dll` for the Mono version
   - `BetterSpecialCustomers_IL2Cpp.dll` for the IL2CPP version
4. Start the game.

**Updating from 1.0.0:** replace the `.dll` and update S1API. Your relationships carry over. If you saved in the middle of Krystal's job, the old package in the drop becomes a brick of Cosmic Caps, so pick it up again.

## Compatibility and known issues

- **Both builds exist, but the Mono build has had the most testing.** The IL2CPP build is newer and less tested.
- **Multiplayer:** relationships are tracked by the host. Other players' screens (for example the arrival popup) may show the normal number without the relationship bonus. Quest XP, fights and Club Brawl's rivals are run by the host. **Every player needs the mod**, because Krystal's Cosmic Caps only exist with it.
- **Removing the mod:** your save still loads, but any Krystal's Cosmic Caps in it disappear.
- **Quests are new,** and Club Brawl is the newest. Some quest NPC outfits use items that may not exist in every game version. A missing item is skipped and logged instead of crashing.

## Reporting problems

Please turn on **Detailed logging** (the `DebugLogging` setting in the Debug section), play until the problem happens, then include your `MelonLoader/Latest.log` and say whether you use the Mono or IL2CPP version. Lines starting with `[BetterSpecialCustomers]`, `[quest]` and `[shrooms]` are the useful ones. Warnings and errors are always logged, even with detailed logging off.

## Credits

Made by Lumahex, with a lot of help from Claude (Anthropic).
Built on [MelonLoader](https://melonwiki.xyz/), [Harmony](https://github.com/pardeike/Harmony) and [S1API](https://github.com/ifBars/S1API) by ifBars.
