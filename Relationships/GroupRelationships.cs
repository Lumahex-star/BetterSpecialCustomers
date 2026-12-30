using System;
using System.Collections.Generic;
using MelonLoader;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
#if MONO
using ScheduleOne.NPCs.Relation;
#elif IL2CPP
using Il2CppScheduleOne.NPCs.Relation;
#endif

namespace BetterSpecialCustomers.Relationships;

/// <summary>
/// Holds the relationship state of every Special Customer GROUP, keyed by the game's GroupId (e.g. "hippies").
///
/// This copies the shape of the game's own NPCRelationData: a float from 0 to 5 that is changed and clamped,
/// with the vanilla RelationshipCategory (Hostile ... Loyal) used for naming the levels. We can't reuse
/// NPCRelationData itself because it needs an NPC instance (it networks itself through NPC.SendRelationship),
/// and the game reuses ONE leader NPC for every group - so an NPC-owned value would be shared by all groups.
///
/// Each group has two relationship numbers:
///   Current - what the player has earned. Rises by GainPerVisit, at most once per visit.
///   Applied - what the buy quantity multiplier actually uses. It is a snapshot of Current taken when the
///             group ARRIVES, so a gain only takes effect the next time the group comes to town.
/// </summary>
public static class GroupRelationships
{
    // Same scale as NPCRelationData.MinRelationship / MaxRelationship.
    public const float Min = 0f;
    public const float Max = 5f;

    // The tunable numbers below come from ModConfig (defaults in brackets).

    // New groups start in the middle of the scale ("Neutral", 2.5), where the multiplier is exactly 1.0,
    // so a fresh save behaves like it did before this feature existed.
    public static float DefaultValue => ModConfig.StartingRelationship.Value;

    // Buy quantity multiplier at relationship 0 and 5 (x0.5 and x1.5). It is a straight line between the two, the same
    // Mathf.Lerp(min, max, delta / 5) pattern the game uses for Supplier order limits.
    public static float MultiplierAtMin => ModConfig.MultiplierAtWorst.Value;
    public static float MultiplierAtMax => ModConfig.MultiplierAtBest.Value;

    // Relationship gained per visit (0.5), no matter how many sales the player makes during it.
    // (For comparison, a vanilla customer deal changes relationship by -0.5 to +0.5.)
    public static float GainPerVisit => ModConfig.GainPerVisit.Value;

    // The gain is only given once the player has sold, over the whole visit, at least this fraction (0.75) of the
    // group's buy limit (the limit shown on the handover screen, which refills each morning).
    public static float MinFractionOfLimitForGain => ModConfig.SalesNeededForGain.Value;

    private class State
    {
        public float Current = DefaultValue;
        public float Applied = DefaultValue;
        public bool InVisit;          // the group is in town right now
        public bool GainedThisVisit;  // the one gain for this visit has already been given
        public int SoldThisVisit;     // units sold to the group since it arrived (all days of the visit)
    }

    private static readonly Dictionary<string, State> States = new Dictionary<string, State>();

    private static string Key(string groupId) => (groupId ?? string.Empty).ToLowerInvariant();

    private static State GetState(string groupId)
    {
        string key = Key(groupId);
        if (!States.TryGetValue(key, out State state))
        {
            state = new State();
            States[key] = state;
        }
        return state;
    }

    private static float Clamp(float value) => Math.Max(Min, Math.Min(Max, value));

    /// <summary>The relationship the player has earned (not necessarily applied yet).</summary>
    public static float GetCurrent(string groupId) => GetState(groupId).Current;

    /// <summary>The relationship that is currently affecting the buy quantity.</summary>
    public static float GetApplied(string groupId) => GetState(groupId).Applied;

    public static ERelationshipCategory GetCategory(float value) => RelationshipCategoryExtensions.GetCategory(value); // was RelationshipCategory before game 0.4.8

    public static float GetMultiplier(string groupId)
    {
        float normalized = (GetApplied(groupId) - Min) / (Max - Min);
        return MultiplierAtMin + (MultiplierAtMax - MultiplierAtMin) * normalized;
    }

    // ---- Visit lifecycle (called from RelationshipVisitPatches / RelationshipGainPatch) ------------

    /// <summary>
    /// A group is arriving. If this really is a new visit, snapshot Current into Applied and re-arm the
    /// once-per-visit gain. If we are already inside a visit (the save was loaded mid-visit and the game
    /// activated the group again), do nothing.
    /// </summary>
    public static void BeginVisit(string groupId)
    {
        State state = GetState(groupId);
        if (state.InVisit)
            return;

        state.InVisit = true;
        state.GainedThisVisit = false;
        state.SoldThisVisit = 0;
        state.Applied = state.Current;
        Melon<Core>.Logger.Msg(
            $"[{groupId}] new visit. Relationship {state.Applied:0.00} ({GetCategory(state.Applied)}) now applies: buy multiplier x{GetMultiplier(groupId):0.00}");
    }

    /// <summary>The group left town.</summary>
    public static void EndVisit(string groupId)
    {
        GetState(groupId).InVisit = false;
    }

    /// <summary>
    /// The player completed a sale of unitsSold to the group, whose buy limit is limit. Sales are added up
    /// over the whole visit (the limit refills each morning, but this total does not), and the gain is given
    /// once, as soon as the total reaches MinFractionOfLimitForGain of the limit.
    /// </summary>
    public static void RegisterSale(string groupId, int unitsSold, int limit)
    {
        State state = GetState(groupId);
        if (state.GainedThisVisit || limit <= 0)
            return;

        state.SoldThisVisit += unitsSold;
        float fraction = state.SoldThisVisit / (float)limit;
        if (fraction < MinFractionOfLimitForGain)
        {
            Melon<Core>.Logger.Msg(
                $"[{groupId}] sold {state.SoldThisVisit} so far this visit ({fraction:P0} of their limit of {limit}); need {MinFractionOfLimitForGain:P0} for a relationship gain");
            return;
        }

        state.GainedThisVisit = true;
        float before = state.Current;
        state.Current = Clamp(before + GainPerVisit);
        Melon<Core>.Logger.Msg(
            $"[{groupId}] relationship {before:0.00} -> {state.Current:0.00} ({GetCategory(state.Current)}). It applies from their next visit; this visit stays at x{GetMultiplier(groupId):0.00}");
    }
    public static void Penalize(string groupId, float amount, string reason)
    {
        State state = GetState(groupId);
        float before = state.Current;
        state.Current = Clamp(before - amount);
        Melon<Core>.Logger.Msg($"[{groupId}] relationship {before:0.00} -> {state.Current:0.00} ({reason})");
    }

    // Immediate bonus (e.g. a completed quest). Like a penalty it changes Current only; it applies from the next visit.
    public static void Reward(string groupId, float amount, string reason)
    {
        State state = GetState(groupId);
        float before = state.Current;
        state.Current = Clamp(before + amount);
        Melon<Core>.Logger.Msg($"[{groupId}] relationship {before:0.00} -> {state.Current:0.00} ({reason})");
    }

    // ---- Persistence -------------------------------------------------------------------------------
    // We store the state INSIDE the game's own SpecialCustomers.json as an extra property:
    //
    //   "BetterSpecialCustomers_Relationships": [
    //       { "id": "hippies", "current": 3.0, "applied": 2.5, "inVisit": true, "gained": true, "sold": 120 }, ...
    //   ]
    //
    // The game reads that file with JsonUtility, which ignores properties it doesn't know, so the save
    // stays valid if the mod is removed. Doing it this way (instead of our own file) matters because the
    // game deletes unknown files from the save folder every time it saves. See RelationshipPersistencePatches.cs.
    // We use Newtonsoft.Json (the plain build S1API also uses), not JsonUtility, which can't serialize mod classes on IL2CPP.
    // InVisit, Applied and the sold total are saved too, otherwise loading a save in the middle of a visit would
    // start a "new" visit and apply the relationship early.

    public const string JsonKey = "BetterSpecialCustomers_Relationships";

    // Don't turn date-like strings in the game's part of the file into dates; it has to be written back unchanged.
    private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };

    // One group's saved state. Older saves wrote inVisit and gained as 1/0; Newtonsoft reads those as booleans too.
    private class SavedGroup
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("current")] public float Current = DefaultValue;
        [JsonProperty("applied")] public float? Applied;
        [JsonProperty("inVisit")] public bool InVisit;
        [JsonProperty("gained")] public bool Gained;
        [JsonProperty("sold")] public int Sold;
    }

    public static void Clear()
    {
        States.Clear();
    }

    /// <summary>Returns the game's save JSON with our relationship property added.</summary>
    public static string AddToSaveJson(string json)
    {
        JObject root = JsonConvert.DeserializeObject<JObject>(json, JsonSettings);
        var groups = new List<SavedGroup>();
        foreach (KeyValuePair<string, State> pair in States)
        {
            State s = pair.Value;
            groups.Add(new SavedGroup
            {
                Id = pair.Key, Current = s.Current, Applied = s.Applied,
                InVisit = s.InVisit, Gained = s.GainedThisVisit, Sold = s.SoldThisVisit,
            });
        }
        root[JsonKey] = JArray.FromObject(groups);
        return root.ToString(Formatting.Indented);
    }

    /// <summary>Replaces all state with what the save JSON holds (none if it has no relationship property).</summary>
    public static void LoadFromJson(string json)
    {
        States.Clear();
        if (string.IsNullOrEmpty(json))
            return;

        JObject root = JsonConvert.DeserializeObject<JObject>(json, JsonSettings);
        if (root?[JsonKey] is not JArray saved)
            return;

        foreach (SavedGroup group in saved.ToObject<List<SavedGroup>>())
        {
            if (group == null || string.IsNullOrEmpty(group.Id))
                continue;

            State state = GetState(group.Id);
            state.Current = Clamp(group.Current);
            state.Applied = Clamp(group.Applied ?? group.Current);
            state.InVisit = group.InVisit;
            state.GainedThisVisit = group.Gained;
            state.SoldThisVisit = group.Sold;
        }
    }
}
