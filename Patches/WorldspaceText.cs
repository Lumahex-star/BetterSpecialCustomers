using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
#if MONO
using ScheduleOne.Dialogue;
using ScheduleOne.UI;
#elif IL2CPP
using Il2CppScheduleOne.Dialogue;
using Il2CppScheduleOne.UI;
#endif

namespace BetterSpecialCustomers.Patches
{
    // Shows one of our own lines in the speech bubble over an NPC's head.
    //
    // Since game 0.4.8, DialogueHandler.ShowWorldspaceDialogue(key, duration) takes a localization KEY and looks the line
    // up in the NPC's dialogue tables, so passing our plain English text just logs "Could not find dialogue line" and
    // shows nothing. The game's replacement for raw text, ShowRawWorldspaceText(text, duration), ignores the duration
    // it is given (it always uses length x 0.2s, clamped to 2-5s), which is too short for the longer job offers.
    // So we go straight to the handler's speech bubble (WorldspaceRend.ShowText, which is what both of those end up
    // calling) and fall back to ShowRawWorldspaceText if that can't be reached.
    internal static class WorldspaceText
    {
        // A private field on Mono; the IL2CPP wrappers expose private fields as properties, so look for either.
        private static readonly FieldInfo RendField = AccessTools.Field(typeof(DialogueHandler), "WorldspaceRend");
        private static readonly PropertyInfo RendProperty = RendField == null ? AccessTools.Property(typeof(DialogueHandler), "WorldspaceRend") : null;
        private static bool _reportedMissing;

        public static void Show(DialogueHandler handler, string text, float seconds)
        {
            if (handler == null || string.IsNullOrEmpty(text)) return;

            try
            {
                var rend = (RendField != null ? RendField.GetValue(handler) : RendProperty?.GetValue(handler)) as WorldspaceDialogueRenderer;
                if (rend != null)
                {
                    // Same check the game makes before it shows a line.
                    if (handler.NPC != null && !handler.NPC.IsConscious) return;
                    rend.ShowText(text, seconds);
                    return;
                }

                if (!_reportedMissing)
                {
                    _reportedMissing = true;
                    Melon<Core>.Logger.Warning("WorldspaceText: can't reach DialogueHandler.WorldspaceRend; NPC lines will use the game's own (shorter) display time.");
                }
            }
            catch (Exception ex)
            {
                if (!_reportedMissing)
                {
                    _reportedMissing = true;
                    Melon<Core>.Logger.Warning("WorldspaceText: showing a line directly failed, using the game's fallback: " + ex.Message);
                }
            }

            handler.ShowRawWorldspaceText(text, seconds);
        }
    }
}
