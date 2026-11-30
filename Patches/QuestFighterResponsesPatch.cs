using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BetterSpecialCustomers.Quests;
using MelonLoader;
#if MONO
using FishNet;
using ScheduleOne.NPCs.Responses;
using ScheduleOne.PlayerScripts;
#elif IL2CPP
using Il2CppFishNet;
using Il2CppScheduleOne.NPCs.Responses;
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace BetterSpecialCustomers.Patches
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

        // True for the NPCs this patch is for.
        private static bool IsQuestFighter(string npcId) =>
            !string.IsNullOrEmpty(npcId) && (npcId == Informant.Id || npcId.StartsWith("brawl_rival_"));

        // Runs before the game's reaction. Returning false skips it.
        private static bool Prefix(NPCResponses_Civilian __instance, Player perpetrator)
        {
            try
            {
                var npc = __instance.npc;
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
}
