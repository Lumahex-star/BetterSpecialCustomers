# Changelog

Nexus Mods takes one plain-text line per change; paste the lines under a version as its changelog entries.

## 1.2.0 (in development)

Changed: Diesel Rodd's informant in Loose Lips hides in a different building each run, and Diesel tells you which one.
Fixed: Diesel Rodd's informant wasn't wearing his biker outfit. He now wears a biker jacket, leather jacket or open vest, with gloves, boots, a chain and more.
New: Diesel Rodd's informant can have a chest or arm tattoo.
New: Diesel Rodd's informant always fights back when provoked, with a knife, or an M1911 once you reach Hustler III.
Changed: Diesel Rodd's informant and the Club Brawl rivals no longer look scared, cower or run when they're hit. They get angry and fight back.
New: Club Brawl, a second job from Diesel Rodd. A rival biker gang of 3 to 6 has gathered somewhere in town; take them all out. Bigger gangs are more likely at higher ranks. Pays $7,500 and 200 XP.
New: the Club Brawl rivals each have their own name and look, and a mix of weapons: fists, broken bottles and knives, with a gun turning up from Hustler III, and up to two guns (sometimes shotguns) from Enforcer.
Changed: Diesel Rodd now offers either Loose Lips (75%) or Club Brawl (25%) on a visit.
Fixed: the businessmen's auditor in The Audit now wears his suit, tie and glasses again.
Changed: both quest targets are dressed with the current game's outfit items.
New: each job has its own XP reward setting, and Club Brawl has its own cash reward setting.
Changed: the hippies' Special Delivery reward now includes 3 PGR and 3 Fertilizer (was 1 of each).
Changed: the quest reward settings were renamed after their jobs (for example BikersCashReward is now LooseLipsCashReward), and the shared JobXpReward is replaced by one XP setting per job. If you changed these, set them again.
New: a Detailed logging setting (DebugLogging, in a new Debug section). The mod's step-by-step log messages are now off by default, so the log stays tidy; warnings and errors are always written. Quest debug mode no longer adds extra log lines.
Note: finish any open job before updating to 1.2.0. A job that's open when you update can't be picked up again, and is dropped when that group leaves town.

## 1.1.0

New: Krystal's Cosmic Caps, an exclusive shroom product ($98 a unit, about $1,960 a brick) that can't be grown, cooked or mixed.
New: the Cosmic effect, only found on Krystal's Cosmic Caps. NPCs who take it move a little slower.
New: Krystal's Cosmic Caps are 40% addictive and deep purple with violet and teal spots, both as a brick and unpacked.
Changed: Krystal Bird's Special Delivery job now has you carry a brick of Krystal's Cosmic Caps between two dead drops within 2 days.
New: you can keep Krystal's brick instead. If it isn't delivered in time, or the hippies leave town first, the job fails, the hippies lose 1.0 relationship, and the shrooms are added to your Product Manager so you can sell them.
New: Krystal has new dialogue for the job, including a line for players who stole from her.
New: settings for the buy cap, relationship numbers (starting value, multiplier range, gain per visit, sales needed, penalties and their cooldown) and quest rewards (job chance, XP, relationship, cash per job, debug mode). Edit them in your mod manager (r2modman, Gale, Thunderstore Mod Manager) or in UserData/MelonPreferences.cfg.
Changed: relationships are now saved with Newtonsoft.Json, which is sturdier. Saves from 1.0.0 load as before.
Changed: now requires S1API 3.2.1 or later.
Note: every player in a multiplayer game needs the mod, because Krystal's Cosmic Caps only exist with it.
Note: if you saved in the middle of Krystal's job in 1.0.0, the old package in the dead drop is swapped for a brick of Krystal's Cosmic Caps.

## 1.0.0

Initial release: higher buy limits, per-group relationships, and a job from each group leader.
