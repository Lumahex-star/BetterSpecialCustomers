using MelonLoader;
using UnityEngine;
using MelonLoader.Utils;
using HarmonyLib;
using BetterSpecialCustomers.Quests.Bikers;
using BetterSpecialCustomers.Quests.Hippies;
using BetterSpecialCustomers.QuestUtils.HippiesUtils;




// Conditional compilation example for IL2CPP and MONO
// #if <Build config> is used to check the build configuration
#if IL2CPP
using Il2CppScheduleOne.NPCs; // IL2Cpp using directive
#elif MONO
using ScheduleOne.NPCs; // Mono using directive
#else
// Other build configs
#endif

[assembly: MelonInfo(typeof(BetterSpecialCustomers.Core), "BetterSpecialCustomers", "1.1.0", "Lumahex", null)] 
[assembly: MelonGame("TVGS", "Schedule I")]
// MelonLoader already applies every [HarmonyPatch] class in the mod assembly on load.
// Opt out so the manual PatchAll() below is the only thing applying them (otherwise each patch is applied twice).
[assembly: HarmonyDontPatchAll]

namespace BetterSpecialCustomers
{
    public class Core : MelonMod
    {
        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Initialized.");
            ModConfig.Init();
            BetterSpecialCustomers.Diagnostics.PatchDiagnostics.Probe();
            // Patch each class separately (instead of PatchAll) so one failing patch can't stop the others.
            BetterSpecialCustomers.Diagnostics.PatchDiagnostics.PatchAllClasses(HarmonyInstance);
            BetterSpecialCustomers.Diagnostics.PatchDiagnostics.ListPatchedMethods(HarmonyInstance);
            // Krystal's shrooms must exist before a save's items are restored, so register them as each save starts loading.
            S1API.Lifecycle.GameLifecycle.OnPreLoad += KrystalsShrooms.Register;
        }

        public override void OnUpdate()
        {
            // About once a second: let the hippies' package job notice the package moving between dead drops.
            if (Time.unscaledTime >= _nextQuestTick)
            {
                _nextQuestTick = Time.unscaledTime + 1f;
                HippiesTask.Tick();
                Informant.Tick(); // puts the bikers' informant back in his hideout after a knock
                ClubBrawlTask.Tick(); // gathers the rivals and runs the brawl
            }
        }

        private float _nextQuestTick;
    }
}