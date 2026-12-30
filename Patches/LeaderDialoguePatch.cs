using HarmonyLib;
using BetterSpecialCustomers.Diagnostics;
#if MONO
using ScheduleOne.NPCs;
#elif IL2CPP
using Il2CppScheduleOne.NPCs;
#endif

namespace BetterSpecialCustomers.Patches
{
    // Gives the group leader every group's job options when a group arrives (each option checks which leader it is for).
    //
    // The obvious method to patch is SpecialCustomerLeader.SetCustomerData, but in the IL2CPP build the compiler has
    // folded it into its only caller, so a patch on it is never called. The game calls SetGroupMates on the leader right
    // after it, and that one is still a separate method. It also runs for the ordinary customers, which are skipped.
    [HarmonyPatch(typeof(SpecialCustomer), nameof(SpecialCustomer.SetGroupMates))]
    internal class LeaderDialoguePatch
    {
        public static void Postfix(SpecialCustomer __instance)
        {
#if MONO
            var leader = __instance as SpecialCustomerLeader;
#elif IL2CPP
            var leader = __instance.TryCast<SpecialCustomerLeader>();
#endif
            if (leader == null) return;

            PatchDiagnostics.Hit("LeaderDialoguePatch (group leader set up)");
            BikersQuestChoicePatch.Register(leader);
            BusinessmenQuestChoicePatch.Register(leader);
            HippiesQuestChoicePatch.Register(leader);
            PartyBusQuestChoicePatch.Register(leader);
        }
    }
}
