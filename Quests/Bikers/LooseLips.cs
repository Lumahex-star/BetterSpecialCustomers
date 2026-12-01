using System;
using BetterSpecialCustomers.QuestUtils.BikerUtils;
using BetterSpecialCustomers.QuestUtils.GenericUtils;
using MelonLoader;
using S1API.Entities;               // NPC
using S1API.Entities.Appearances.AccessoryFields;     // Chest, Feet, Neck, Head, Hands, Waist
using S1API.Entities.Appearances.BodyLayerFields;     // Shirts, Pants, Accessories (gloves), tattoos
using S1API.Entities.Appearances.CustomizationFields; // SkinColor, HairStyle, ...
using S1API.Entities.Appearances.FaceLayerFields;     // Face, FacialHair
using S1API.Internal.Abstraction;   // Saveable
using S1API.Quests;                 // Quest
using S1API.Saveables;              // SaveableField
using UnityEngine;

namespace BetterSpecialCustomers.Quests.Bikers
{
    // Diesel Rodd's job: a club informant hiding in a random building (picked each run). The shared rules (roll, start, reward, reset) are in
    // JobController; this file holds only what is specific to the bikers.

    // Saved progress. S1API saves the one SaveableField as JSON.
    public class BikersQuestSave : Saveable
    {
        public static BikersQuestSave Instance { get; private set; }

        public BikersQuestSave() { Instance = this; }

        [SaveableField("bikers_quest")]
        public JobSaveData Data = new JobSaveData();

        protected override void OnLoaded()
        {
            Instance = this;
            Informant.Refresh(); // the informant may have been created before the save finished loading
        }
    }

    // The target. S1API creates this NPC when the world loads, and there is no way to spawn or remove it later,
    // so instead it is "parked" far away and made invincible until the quest needs him, then moved to his hiding place.
    public sealed class Informant : NPC
    {
        private const string NpcId = "bikers_informant";
        // Where he can hide. One is picked at random each run. Names must match the game's building names exactly
        // (turn on debug mode to log them all); names that aren't found, or have no door, are skipped.
        // NOTE: only "The Piss Hut" is confirmed; check the others against the debug log.
        private const string DefaultHideout = "The Piss Hut";
        private static readonly string[] Hideouts =
        {
            DefaultHideout,
            "Motel Office",
            "Bud's Bar",
            "The Crimson Canary",
            "Supermarket",

        };

        // How long he may be out of the building (after a knock) before he slips back in, and how far away the
        // player must be for that. Keeps him out while you're fighting him nearby.
        private const float RehideDelaySeconds = 30f;
        private const float RehidePlayerDistance = 20f;
        private static float _outSince = -1f;
        private static bool _buildingsLogged;
        private const string BikerLeaderNpcId = "diesel_rodd";

        private static Informant _instance;

        // For InformantCombat: the NPC's id, and the informant while he's out on a job (null otherwise).
        internal const string Id = NpcId;
        internal static Informant ActiveInstance
        {
            get
            {
                var save = BikersQuestSave.Instance?.Data;
                return save != null && save.Accepted && !save.TargetKilled && !save.Completed ? _instance : null;
            }
        }
        private static int _lookAppliedForRun = -1; // in-memory only: which run his random look was made for

        private static readonly string[] FirstNames =
            { "Dale", "Rusty", "Vince", "Eddie", "Skeet", "Lenny", "Wade", "Cody", "Marv", "Gus", "Terry", "Bo" };
        private static readonly string[] LastNames =
            { "Hollis", "Brandt", "Keane", "Mercer", "Voss", "Pruitt", "Lund", "Garrity", "Boone", "Sykes", "Dunn", "Rourke" };

        public static string PickName() => QuestNpcUtil.RandomName(FirstNames, LastNames);

        // A random hiding place among the ones that actually exist in this world.
        public static string PickHideout()
        {
            var valid = new System.Collections.Generic.List<string>();
            foreach (var name in Hideouts)
            {
                if (QuestNpcUtil.HasEnterableBuilding(name)) valid.Add(name);
                else Melon<Core>.Logger.Warning($"[quest] informant hideout '{name}' not found (or has no door), skipped");
            }
            string pick = valid.Count > 0 ? valid[UnityEngine.Random.Range(0, valid.Count)] : DefaultHideout;
            Melon<Core>.Logger.Msg($"[quest] the informant is hiding in '{pick}' this run");
            return pick;
        }

        // The building this run's informant hides in (older saves without one fall back to The Piss Hut).
        public static string CurrentHideout()
        {
            string name = BikersQuestSave.Instance?.Data?.TargetBuilding;
            return string.IsNullOrEmpty(name) ? DefaultHideout : name;
        }

        public override bool IsPhysical => true;

        public Informant() : base() { }

        protected override void ConfigurePrefab(NPCPrefabBuilder builder)
        {
            builder.WithIdentity(NpcId, "Informant", string.Empty)
                   .WithSpawnPosition(QuestNpcUtil.ParkedPosition);
            // No schedule: the prefab is built before the save loads, so it can't know this run's hideout.
            // Tick() puts him back inside after a knock instead.
        }

        protected override void OnCreated()
        {
            base.OnCreated();
            Appearance.Build();
            _instance = this;
            Melon<Core>.Logger.Msg("[quest] the informant NPC was created");
            if (ModConfig.DebugMode.Value && !_buildingsLogged)
            {
                _buildingsLogged = true;
                QuestNpcUtil.LogBuildings(); // helps check the Hideouts list
                AppearanceUtil.LogAllAvatarObjects();             // every outfit item in the game...
                AppearanceUtil.LogWornObjects(BikerLeaderNpcId);  // ...and what the real bikers wear
            }

            // Vanilla's Quest_DefeatCartel only counts a kill (IsDead), so we do the same.
            OnDeath += LooseLips.Job.OnObjectiveDone;
            Refresh();
        }

        // Puts him inside this run's hideout while the job is open and he is still alive, otherwise parks him.
        public static void Refresh()
        {
            if (_instance == null) return;
            var save = BikersQuestSave.Instance?.Data;
            bool wanted = save != null && save.Accepted && !save.TargetKilled;
            try
            {
                if (wanted) _instance.Deploy(save); else QuestNpcUtil.Park(_instance, NpcId);
            }
            catch (Exception ex)
            {
                Melon<Core>.Logger.Error($"[quest] informant {(wanted ? "deploy" : "park")} failed: {ex}");
            }
        }

        private void Deploy(JobSaveData save)
        {
            QuestNpcUtil.ApplyName(this, save.TargetName);
            if (_lookAppliedForRun != save.Runs)
            {
                _lookAppliedForRun = save.Runs;
                ApplyBikerLook(); // a different face each run, but always a believable biker
            }

            QuestNpcUtil.Revive(this);
            QuestNpcUtil.EnterBuilding(NpcId, CurrentHideout());
            InformantCombat.Setup(this, NpcId); // fights back with a knife, or an M1911 from Hustler III
            _outSince = -1f;
        }

        // Called about once a second. After a knock brings him out, he slips back into his hideout once he has been
        // out a while and the player isn't close by (so he never vanishes mid-fight).
        public static void Tick()
        {
            if (_instance == null) return;
            var save = BikersQuestSave.Instance?.Data;
            if (save == null || !save.Accepted || save.TargetKilled || save.Completed || _instance.IsDead) { _outSince = -1f; return; }

            try
            {
                if (QuestNpcUtil.IsInBuilding(NpcId)) { _outSince = -1f; return; }
                if (InformantCombat.IsFighting(NpcId)) { _outSince = Time.unscaledTime; return; } // never vanish mid-fight
                if (_outSince < 0f) { _outSince = Time.unscaledTime; return; }
                if (Time.unscaledTime - _outSince < RehideDelaySeconds) return;

                var cam = Camera.main;
                if (cam != null && (cam.transform.position - _instance.Position).sqrMagnitude < RehidePlayerDistance * RehidePlayerDistance) return;

                QuestNpcUtil.EnterBuilding(NpcId, CurrentHideout());
                _outSince = -1f;
            }
            catch (Exception ex)
            {
                Melon<Core>.Logger.Error($"[quest] informant re-hide failed: {ex}");
                _outSince = Time.unscaledTime; // don't spam the log every second
            }
        }

        // ---- Look ----------------------------------------------------------------------------------------------
        // A controlled look instead of S1API's fully random one (random skin and clothing colours looked wrong):
        // a natural skin tone and hair colour, and the game's biker clothes.

        private void ApplyBikerLook()
        {
            BikerLook.Apply(Appearance); // the shared random biker look (BikerLook.cs), also used by the Club Brawl rivals
            if (ModConfig.DebugMode.Value) AppearanceUtil.LogWornObjects(NpcId); // what actually ended up on him
        }
    }

    public class LooseLips : Quest
    {
        internal static readonly JobController Job = new JobController(new JobDefinition
        {
            QuestIdPrefix = "bikers_informant_quest",
            RewardLogLabel = "Diesel's informant job",
            CashReward = () => ModConfig.LooseLipsCashReward.Value,
            XpReward = () => ModConfig.LooseLipsXpReward.Value,
            GetSave = () => BikersQuestSave.Instance?.Data,
            PickName = Informant.PickName,
            PickBuilding = Informant.PickHideout,
            RefreshTarget = Informant.Refresh,
            CreateQuest = id => QuestManager.CreateQuest<LooseLips>(id),
        });

        protected override string Title => "Loose Lips";
        protected override string Description => "Someone in the club has been talking to the cops. Diesel Rodd wants the informant dealt with.";
        // S1API finishes setting a quest up (OnCreated, entries) on the NEXT frame after CreateQuest, so we can't call
        // Begin() ourselves straight away. We only create this quest when Diesel gives the job, so let it begin itself.
        protected override bool AutoBegin => true;

        protected override void OnCreated()
        {
            base.OnCreated();
            Job.Attach(this);
            string name = Job.TargetNameOr("the informant");
            var kill = AddEntry($"Knock on the door of {Informant.CurrentHideout()} and kill {name}");
            kill.SetPOIToNPC<Informant>(); // the marker follows him; while hidden he sits at the hideout's door
            AddEntry($"Tell Diesel {name} is dealt with");
        }

        protected override void OnLoaded()
        {
            base.OnLoaded();
            Job.Attach(this); // S1API only reloads quests that were still active, so this is the open job
        }
    }
}
