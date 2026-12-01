using System;
using System.Collections.Generic;
using MelonLoader;
using S1API.Entities;                              // NPC, NPCPrefabBuilder, Player
using S1API.Entities.Equippables;                  // Weapon (weapon paths)
using S1API.Leveling;                              // LevelManager, FullRank, Rank
using UnityEngine;
using BetterSpecialCustomers.QuestUtils.GenericUtils;



#if MONO
using ScheduleOne.NPCs.Responses;                  // NPCResponses_Civilian
#elif IL2CPP
using Il2CppScheduleOne.NPCs.Responses;
#endif

namespace BetterSpecialCustomers.QuestUtils.BikerUtils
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

        // ---- Gang size and weapons (they scale with the player's rank) ----

        // Guns turn up from Hustler III (the same rule as the informant), a second gun from Enforcer, shotguns from Block Boss.
        private static readonly FullRank GunRank = new FullRank(Rank.Hustler, 3);
        private static readonly FullRank SecondGunRank = new FullRank(Rank.Enforcer, 1);
        private static readonly FullRank ShotgunRank = new FullRank(Rank.Enforcer, 1);

        // No weapon: he fights with his fists.
        public const string Fists = "";

        // How far the player is from Street Rat (0) to Kingpin (1).
        private static float RankProgress()
        {
            if (!LevelManager.Exists) return 0f;
            return Mathf.Clamp01(LevelManager.CurrentRank.GetRankIndex() / (float)((int)Rank.Kingpin * 5));
        }

        // How many rivals turn up: 3 to 6. Low ranks usually get small gangs and high ranks big ones, but every size
        // can happen at any rank. Chances for 3/4/5/6 go from 40/30/20/10% at Street Rat to 10/20/30/40% at Kingpin.
        public static int PickGangSize()
        {
            float progress = RankProgress();
            float[] atLowest = { 4f, 3f, 2f, 1f };
            float[] atHighest = { 1f, 2f, 3f, 4f };

            var weights = new float[4];
            float total = 0f;
            for (int i = 0; i < 4; i++)
            {
                weights[i] = Mathf.Lerp(atLowest[i], atHighest[i], progress);
                total += weights[i];
            }

            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < 4; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return 3 + i;
            }
            return 6;
        }

        // A mixed set of weapons for a gang: mostly fists, broken bottles and knives. From Hustler III one of them
        // may have a gun, from Enforcer up to two, and from Block Boss a gun can be a shotgun. Guns get more likely
        // the higher the player's rank.
        public static string[] PickWeapons(int count)
        {
            var rank = LevelManager.Exists ? LevelManager.CurrentRank : new FullRank(Rank.StreetRat, 1);
            int maxGuns = rank < GunRank ? 0 : rank < SecondGunRank ? 1 : 2;
            float gunChance = Mathf.Lerp(0.25f, 0.5f, RankProgress());
            bool shotguns = rank >= ShotgunRank;

            var weapons = new string[count];
            int guns = 0;
            for (int i = 0; i < count; i++)
            {
                if (guns < maxGuns && UnityEngine.Random.value < gunChance)
                {
                    guns++;
                    if (shotguns && UnityEngine.Random.value < 0.25f) weapons[i] = Weapon.PumpShotgun;
                    else weapons[i] = UnityEngine.Random.value < 0.7f ? Weapon.M1911 : Weapon.Revolver;
                }
                else
                {
                    float melee = UnityEngine.Random.value;
                    weapons[i] = melee < 0.3f ? Fists : melee < 0.55f ? Weapon.BrokenBottle : Weapon.Knife;
                }
            }
            return weapons;
        }

        // A short name for a weapon path, for the log ("Knife", "M1911", "fists").
        public static string WeaponName(string weapon) =>
            string.IsNullOrEmpty(weapon) ? "fists" : weapon.Substring(weapon.LastIndexOf('/') + 1);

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

        // Brings him into the world at a position: alive, named, dressed and armed (weapon: see PickWeapons).
        public void Deploy(Vector3 position, string name, string weapon)
        {
            QuestNpcUtil.Revive(this);   // back to full health, and killable
            QuestNpcUtil.ApplyName(this, name);
            BikerLook.Apply(Appearance); // a fresh random biker look every brawl

            Aggressiveness = 1f;
            CombatBehaviour.GiveUpRange = 60f; // chase the player up to 60 metres before giving up
            CombatBehaviour.GiveUpTime = 60f;  // keep searching for a lost player for up to 60 seconds
            CombatBehaviour.DefaultWeaponAssetPath = weapon; // Fists ("") clears any weapon from an earlier brawl
            FightBackWhenThreatened();

            Position = position;         // move him to the ambush point
            if (ModConfig.DebugMode.Value) Melon<Core>.Logger.Msg($"[quest] rival '{NpcId}' is {name}, fighting with {WeaponName(weapon)}");
        }

        // Being aimed at, or hearing gunshots or explosions, makes him fight instead of running away or calling the
        // police (the same game setting the informant uses, see InformantCombat.cs). Being hit is handled by
        // QuestFighterResponsesPatch, so he fights back instead of cowering.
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
