using System;
using System.Collections.Generic;
using MelonLoader;
using S1API.Entities;                              // NPC, NPCPrefabBuilder, Player
using S1API.Entities.Equippables;                  // Weapon (weapon paths)
using S1API.Leveling;                              // LevelManager, FullRank, Rank
using UnityEngine;
#if MONO
using ScheduleOne.NPCs.Responses;                  // NPCResponses_Civilian
#elif IL2CPP
using Il2CppScheduleOne.NPCs.Responses;
#endif

namespace BetterSpecialCustomers.Quests
{
    // A rival club member for Diesel's Club Brawl job. Like the informant, S1API creates these when the world loads
    // and there's no way to make more later, so they're "parked" far away until a brawl needs them.
    //
    // This class is ABSTRACT: a blueprint for other blueprints. S1API skips abstract classes, so it only creates the
    // small RivalBiker1, RivalBiker2... classes at the bottom of this file, one NPC each.
    public abstract class RivalBiker : NPC
    {
        // Every rival that exists in the world right now. Each one adds itself when it's created.
        public static readonly List<RivalBiker> All = new List<RivalBiker>();

        // Each rival class fills this in with its own id (see the bottom of the file).
        protected abstract string NpcId { get; }

        public override bool IsPhysical => true;

        // True when he's out of the fight: dead or knocked out.
        public bool IsDown => IsDead || !IsConscious;

        // True while he's fighting someone. Used to make the whole gang join in when one of them is attacked.
        public bool IsFighting
        {
            get
            {
                var combat = QuestNpcUtil.FindGameNpc(NpcId)?.Behaviour?.CombatBehaviour;
                return combat != null && combat.Active;
            }
        }

        // Below this rank they fight with knives, from it with guns (the same rule as the informant).
        private static readonly FullRank GunRank = new FullRank(Rank.Hustler, 3);

        // Rival names. Different from the informant's, so a rival never shares his name.
        private static readonly string[] FirstNames =
            { "Butch", "Rocco", "Duke", "Jesse", "Clint", "Hank", "Earl", "Buck", "Reno", "Floyd", "Mack", "Tex", "Cyrus", "Ike" };
        private static readonly string[] LastNames =
            { "Cutter", "Draven", "Kessler", "Holt", "Briggs", "Maddox", "Crowe", "Tolliver", "Rusk", "Vance", "Stroud", "Kilgore" };

        // A random name that isn't in "taken" (so two rivals in one brawl never share a name). Adds it to "taken".
        public static string PickName(HashSet<string> taken)
        {
            string name = QuestNpcUtil.RandomName(FirstNames, LastNames);
            for (int tries = 0; tries < 20 && taken.Contains(name); tries++)
                name = QuestNpcUtil.RandomName(FirstNames, LastNames);
            taken.Add(name);
            return name;
        }

        protected override void ConfigurePrefab(NPCPrefabBuilder builder)
        {
            builder.WithIdentity(NpcId, "Rival", "Biker")
                   .WithSpawnPosition(QuestNpcUtil.ParkedPosition);
        }

        protected override void OnCreated()
        {
            base.OnCreated();
            Appearance.Build();

            // Forget rivals from a save we've left (their game objects are gone), then add this one.
            All.RemoveAll(r => r == null || r.gameObject == null);
            if (!All.Contains(this)) All.Add(this);

            Park(); // out of sight until a brawl needs him
            Melon<Core>.Logger.Msg($"[quest] rival biker '{NpcId}' was created");
        }

        // Brings him into the world at a position: alive, named, dressed and armed.
        public void Deploy(Vector3 position, string name)
        {
            QuestNpcUtil.Revive(this);   // back to full health, and killable
            QuestNpcUtil.ApplyName(this, name);
            BikerLook.Apply(Appearance); // a fresh random biker look every brawl

            Aggressiveness = 1f;
            CombatBehaviour.GiveUpRange = 60f; // chase the player up to 60 metres before giving up
            CombatBehaviour.GiveUpTime = 60f;  // keep searching for a lost player for up to 60 seconds
            CombatBehaviour.DefaultWeaponAssetPath =
                LevelManager.Exists && LevelManager.CurrentRank >= GunRank ? Weapon.M1911 : Weapon.Knife;
            FightBackWhenThreatened();

            Position = position;         // move him to the ambush point
            if (ModConfig.DebugMode.Value) Melon<Core>.Logger.Msg($"[quest] rival '{NpcId}' is {name}");
        }

        // Being aimed at, or hearing gunshots or explosions, makes him fight instead of running away or calling the
        // police (the same game setting the informant uses, see InformantCombat.cs).
        private void FightBackWhenThreatened()
        {
            try
            {
                var responses = QuestNpcUtil.FindGameNpc(NpcId)?.Responses;
                if (responses == null) return;
#if MONO
                var civilian = responses as NPCResponses_Civilian;
#elif IL2CPP
                var civilian = responses.TryCast<NPCResponses_Civilian>();
#endif
                if (civilian == null) return;
                civilian.OverrideThreatResponses = true;
                civilian.ThreatResponseOverride = NPCResponses_Civilian.EAttackResponse.Fight;
            }
            catch (Exception ex)
            {
                Melon<Core>.Logger.Warning($"[quest] rival '{NpcId}' couldn't be set to fight back: {ex.Message}");
            }
        }

        // Sends him after a player.
        public void Attack(Player player) => CombatBehaviour.SetAndAttackTarget(player);

        // Takes him out of the world: invincible and far away.
        public void Park() => QuestNpcUtil.Park(this, NpcId);
    }

    // One tiny class per rival. Want bigger brawls? Copy a line and bump the number!
    public sealed class RivalBiker1 : RivalBiker { protected override string NpcId => "brawl_rival_1"; }
    public sealed class RivalBiker2 : RivalBiker { protected override string NpcId => "brawl_rival_2"; }
    public sealed class RivalBiker3 : RivalBiker { protected override string NpcId => "brawl_rival_3"; }
    public sealed class RivalBiker4 : RivalBiker { protected override string NpcId => "brawl_rival_4"; }
    public sealed class RivalBiker5 : RivalBiker { protected override string NpcId => "brawl_rival_5"; }
    public sealed class RivalBiker6 : RivalBiker { protected override string NpcId => "brawl_rival_6"; }
}
