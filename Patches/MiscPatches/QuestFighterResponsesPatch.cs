using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using BetterSpecialCustomers.Quests.Bikers;
using BetterSpecialCustomers.QuestUtils.BikerUtils;



#if MONO
using FishNet;
using ScheduleOne.AvatarFramework.Emotions;
using ScheduleOne.NPCs.Responses;
using ScheduleOne.PlayerScripts;
using GameNPC = ScheduleOne.NPCs.NPC;
#elif IL2CPP
using Il2CppFishNet;
using Il2CppScheduleOne.AvatarFramework.Emotions;
using Il2CppScheduleOne.NPCs.Responses;
using Il2CppScheduleOne.PlayerScripts;
using GameNPC = Il2CppScheduleOne.NPCs.NPC;
#endif

namespace BetterSpecialCustomers.Patches.MiscPatches
{
    // When an ordinary townsperson is hit, the game's civilian reactions make them cower, panic or run away. Our
    // quest fighters (the bikers' informant and the Club Brawl rivals) are tough guys, so for them we skip those
    // reactions and make them fight back instead. Everyone else reacts as normal.
    [HarmonyPatch]
    internal static class QuestFighterResponsesPatch
    {
        // The civilian reactions to being hit (each takes the player who did it, and the hit itself).
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in new[]
            {
                "RespondToFirstNonLethalAttack",
                "RespondToRepeatedNonLethalAttack",
                "RespondToLethalAttack",
                "RespondToAnnoyingImpact",
            })
            {
                var method = AccessTools.Method(typeof(NPCResponses_Civilian), name);
                if (method != null) yield return method;
                else Melon<Core>.Logger.Warning($"[quest] couldn't find NPCResponses_Civilian.{name} to patch");
            }
        }

        // True for the NPCs these patches are for: the bikers' informant and the Club Brawl rivals.
        internal static bool IsQuestFighter(string npcId) =>
            !string.IsNullOrEmpty(npcId) && (npcId == Informant.Id || npcId.StartsWith("brawl_rival_"));

        // Runs before the game's reaction. Returning false skips it.
        private static bool Prefix(NPCResponses_Civilian __instance, Player perpetrator)
        {
            try
            {
                // The NPC these reactions belong to. (NPCResponses.npc is protected in the Mono build, so we ask Unity.)
                var npc = __instance.GetComponentInParent<GameNPC>();
                if (npc == null || !IsQuestFighter(npc.ID)) return true; // an ordinary NPC: react as normal

                if (InstanceFinder.IsServer && perpetrator != null) // fights are run by the host
                {
                    if (npc.ID == Informant.Id)
                        InformantCombat.FightBack(perpetrator); // arms him for the player's rank, then attacks
                    else
                    {
                        var combat = npc.Behaviour?.CombatBehaviour;
                        if (combat != null && !combat.Active) combat.SetTargetAndEnable_Server(perpetrator.NetworkObject);
                    }
                }
                return false; // no cowering, panicking or running away
            }
            catch (Exception ex)
            {
                Melon<Core>.Logger.Error($"[quest] quest fighter reaction failed: {ex}");
                return true; // something went wrong: let the game react as normal rather than break
            }
        }
    }

    // When something scary happens (like being hit), the game puts a scared face on the NPC for a few seconds.
    // Our quest fighters are tough guys, so for them a fear-like face becomes an angry one instead.
    [HarmonyPatch(typeof(AvatarEmotionManager), nameof(AvatarEmotionManager.AddEmotionOverride))]
    internal static class QuestFighterEmotionPatch
    {
        // Parts of emotion names that mean fear. (In debug mode every emotion our fighters get is logged, so this
        // list can be checked against the game's real names.)
        private static readonly string[] FearWords = { "scared", "fear", "terrif", "panic", "concern", "worr" };

        private static bool IsFearful(string emotion)
        {
            if (string.IsNullOrEmpty(emotion)) return false;
            string lower = emotion.ToLowerInvariant();
            foreach (string word in FearWords)
                if (lower.Contains(word)) return true;
            return false;
        }

        // Runs before the face changes. "emotionName" is "ref", so we can swap it for another emotion.
        private static bool Prefix(AvatarEmotionManager __instance, ref string emotionName, string overrideLabel)
        {
            try
            {
                var npc = __instance.GetComponentInParent<GameNPC>();
                if (npc == null || !QuestFighterResponsesPatch.IsQuestFighter(npc.ID)) return true; // not ours: as normal

                if (ModConfig.DebugMode.Value)
                    Melon<Core>.Logger.Msg($"[quest] {npc.ID} emotion '{emotionName}' ({overrideLabel})");

                if (!IsFearful(emotionName)) return true; // not a scared face: as normal

                if (__instance.HasEmotion("Angry")) { emotionName = "Angry"; return true; }   // scared → angry
                if (__instance.HasEmotion("Annoyed")) { emotionName = "Annoyed"; return true; }
                return false; // no angry face to use: just keep his current face
            }
            catch (Exception ex)
            {
                Melon<Core>.Logger.Warning($"[quest] quest fighter face change failed: {ex.Message}");
                return true;
            }
        }
    }
}
