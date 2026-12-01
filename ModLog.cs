using MelonLoader;

namespace BetterSpecialCustomers
{
    // The mod's log, in one place. Info messages (what the mod is doing, step by step) are only written when the
    // DebugLogging setting is on, so players' logs stay tidy. Warnings and errors are always written, because
    // they're what's needed when someone reports a problem.
    internal static class ModLog
    {
        // True when the DebugLogging setting is on. Use it to skip work that only exists to be logged.
        public static bool Enabled => ModConfig.DebugLogging.Value;

        // A step-by-step message, written only with DebugLogging on.
        public static void Debug(string message)
        {
            if (Enabled) Melon<Core>.Logger.Msg(message);
        }

        // Always written: something didn't go to plan, but the mod carried on.
        public static void Warning(string message) => Melon<Core>.Logger.Warning(message);

        // Always written: something failed.
        public static void Error(string message) => Melon<Core>.Logger.Error(message);
    }
}
