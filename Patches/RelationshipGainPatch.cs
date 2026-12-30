using System;
using System.Reflection;
using HarmonyLib;
using BetterSpecialCustomers.Diagnostics;
using BetterSpecialCustomers.Relationships;
#if MONO
using ScheduleOne.NPCs;
using ScheduleOne.SpecialCustomers;
#elif IL2CPP
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.SpecialCustomers;
#endif

namespace BetterSpecialCustomers.Patches;

// When the player finishes a sale to a Special Customer group, tell GroupRelationships how many units were
// sold and what the group's buy limit is. It adds the sales up over the visit and gives the relationship
// gain once, after at least MinFractionOfLimitForGain of the limit has been sold in total.
//
// SpecialCustomerLeader.DealSubmit_Server runs only on the server/host, and it calls
// SpecialCustomerManager.DealCompleted_Client(receipt) to announce the finished sale. That method
// only passes the receipt on to a generated network method, RpcWriter___Observers_DealCompleted_Client_<number>.
// In the IL2CPP build DealCompleted_Client has been folded into its caller, so a patch on it is never called. We patch
// the generated method instead, which both builds still call once per sale, on the server.
// The number is a hash that can change with a game update, so the method is found by the start of its name.
// (Relationships are authoritative on the host; see the notes in the PR about multiplayer.)
[HarmonyPatch]
public class RelationshipGainPatch
{
    internal const string TargetPrefix = "RpcWriter___Observers_DealCompleted_Client_";

    public static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(SpecialCustomerManager))
            .Find(m => m.Name.StartsWith(TargetPrefix, StringComparison.Ordinal))
        ?? throw new MissingMethodException(nameof(SpecialCustomerManager), TargetPrefix + "*");

    public static void Postfix(SpecialCustomerManager __instance, SpecialCustomerDealReceipt dealRecipe)
    {
        PatchDiagnostics.Hit("RelationshipGainPatch (sale completed)");
        SpecialCustomerData group = __instance.CurrentGroupData;
        SpecialCustomerLeader leader = dealRecipe?.Leader;
        if (group == null || leader == null || dealRecipe.Items == null)
            return;

        int soldNow = 0;
        foreach (var item in dealRecipe.Items)
            soldNow += item.GetTotalAmount();

        // The game sets this whenever a group becomes active, both on arrival and when a save is loaded mid-visit.
        int limit = leader.StartingBuyQuantity;
        if (limit <= 0)
            return;

        GroupRelationships.RegisterSale(group.GroupId, soldNow, limit);
    }
}
