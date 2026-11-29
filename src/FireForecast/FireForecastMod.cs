using MelonLoader;

namespace FireForecast
{
    internal class FireForecastMod : MelonMod
    {
        private static MelonPreferences_Entry<bool> s_debug;

        internal static bool FireOverhaulPresent { get; private set; }

        public override void OnInitializeMelon()
        {
            var category = MelonPreferences.CreateCategory("FireForecast", "Fire Forecast");
            s_debug = category.CreateEntry("DebugLog", false, "Write extra diagnostics to the MelonLoader log");
            category.SaveToFile(false);
        }

        public override void OnLateInitializeMelon()
        {
            FireOverhaulPresent = DetectFireOverhaul();
            if (FireOverhaulPresent)
                MelonLogger.Msg("FireOverhaul detected — Fire Forecast is hidden.");
            else
                Debug(FireAddonsHook.Describe());
        }

        internal static void Debug(string message)
        {
            if (s_debug != null && s_debug.Value)
                MelonLogger.Msg(message);
        }

        private static bool DetectFireOverhaul()
        {
            foreach (var mod in RegisteredMelons)
            {
                var name = mod.Info.Name;
                if (string.IsNullOrEmpty(name))
                    continue;
                if (name.Replace(" ", "").IndexOf("FireOverhaul", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return System.Type.GetType("FireOverhaul.Main, FireOverhaul") != null;
        }
    }
}
