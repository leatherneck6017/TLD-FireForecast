using System.Reflection;
using Il2Cpp;
using UnityEngine;

namespace FireForecast
{
    internal struct Prediction
    {
        public string itemName;
        public float condition;
        public float rawHours;
        public float modifiedHours;
        public int skillTier;
        public float skillScale;
        public float siphonHours;
        public float addHours;
        public float heatAdd;
        public float heatApplied;
        public float remainingHours;
        public float currentHeat;
        public float currentShownTemp;
        public float maxHeat;
        public float maxHours;
        public bool inForge;
        public bool capBlocks;
        public bool coalTooSoon;
        public int coalMinutesNeeded;
        public bool tooWindy;
        public bool fireAddonsEmbers;
    }

    internal static class Preview
    {
        internal static bool TryPredict(GearItem gear, Fire fire, bool inForge, out Prediction p)
        {
            p = default;
            if (gear == null || fire == null)
                return false;

            var fuel = gear.m_FuelSourceItem;
            if (fuel == null)
                return false;

            var manager = GameManager.GetFireManagerComponent();
            var skill = GameManager.GetSkillFireStarting();

            p.itemName = gear.name;
            p.condition = gear.GetNormalizedCondition();
            p.rawHours = fuel.m_BurnDurationHours;
            // GetModifiedBurnDurationHours already includes condition and fire-starting skill
            // (at the logged 45.6% torch: raw*cond*skillScale == modifiedHours).
            p.modifiedHours = fuel.GetModifiedBurnDurationHours(p.condition);
            p.skillTier = skill != null ? skill.GetCurrentTierNumber() : -1;
            p.skillScale = skill != null ? skill.GetDurationScale() : 1f;
            p.heatAdd = fuel.m_HeatIncrease;
            p.remainingHours = fire.GetRemainingLifeTimeHours();
            p.currentHeat = fire.m_FuelHeatIncrease;
            p.currentShownTemp = fire.GetCurrentTempIncrease();
            p.inForge = inForge;
            p.maxHours = manager != null ? manager.m_MaxDurationHoursOfFire : 0f;
            p.maxHeat = manager == null
                ? 0f
                : (inForge ? manager.m_MaxHeatIncreaseOfFireInForge : manager.m_MaxHeatIncreaseOfFire);
            p.heatApplied = Mathf.Min(p.heatAdd, Mathf.Max(0f, p.maxHeat - p.currentHeat));

            bool checkCap = !inForge || fuel.m_FireAgeMinutesBeforeAdding <= 0f;
            p.capBlocks = checkCap && manager != null && p.remainingHours + p.modifiedHours > p.maxHours;

            p.coalMinutesNeeded = Mathf.CeilToInt(fuel.m_FireAgeMinutesBeforeAdding - fire.m_ElapsedOnTODSeconds / 60f);
            p.coalTooSoon = p.coalMinutesNeeded >= 1;
            p.tooWindy = fire.FireShouldBlowOutFromWind();

            p.siphonHours = FireAddonsHook.SiphonHours(p.itemName, p.rawHours, p.remainingHours, fire);
            p.fireAddonsEmbers = FireAddonsHook.EmbersOn;
            p.addHours = Mathf.Max(0f, p.modifiedHours - p.siphonHours);
            return true;
        }

        internal static string LabelText(in Prediction p)
        {
            if (p.tooWindy)
                return "TOO WINDY";
            if (p.coalTooSoon)
                return "TOO SOON FOR COAL (" + p.coalMinutesNeeded + "M)";
            if (p.capBlocks)
            {
                // FireAddons still siphons wood/coal/charcoal on a refused click
                if (p.siphonHours > 0f)
                    return "WON'T FIT (EMBERS STILL TAKE " + FormatDuration(p.siphonHours) + ")";
                return "WON'T FIT";
            }
            return "ADDS " + FormatHours(p.addHours) + ", " + FormatHeat(p.heatApplied);
        }

        internal static string FormatHours(float hours)
        {
            string text = FormatDuration(hours);
            if (!text.StartsWith("+"))
                text = "+" + text;
            return text;
        }

        // game duration string, no leading plus (24M, 1H 30M)
        internal static string FormatDuration(float hours)
        {
            float minutes = hours * 60f;
            int mins = minutes < 1f ? Mathf.CeilToInt(minutes) : Mathf.RoundToInt(minutes);
            if (mins < 0)
                mins = 0;
            string text = Il2Cpp.Utils.GetDurationString(mins);
            if (string.IsNullOrEmpty(text))
                text = mins + "m";
            return text.ToUpperInvariant();
        }

        // second arg is deltaTemperature: Fahrenheit uses C*9/5 with no +32, plus the game's unit symbol
        internal static string FormatHeat(float celsius)
        {
            return Il2Cpp.Utils.GetTemperatureString(celsius, true, true, true);
        }

        internal static void LogPrediction(in Prediction p)
        {
            FireForecastMod.Debug(
                "predict  item=" + p.itemName +
                "  cond=" + p.condition.ToString("0.###") +
                "  rawHours=" + p.rawHours.ToString("0.###") +
                "  modifiedHours=" + p.modifiedHours.ToString("0.###") +
                "  skillTier=" + p.skillTier +
                "  skillLevel=" + (p.skillTier >= 0 ? (p.skillTier + 1).ToString() : "?") +
                "  skillScale=" + p.skillScale.ToString("0.###") +
                "  siphonHours=" + p.siphonHours.ToString("0.###") +
                "  addHours=" + p.addHours.ToString("0.###") +
                "  heatAdd=" + p.heatAdd.ToString("0.##") +
                "  heatApplied=" + p.heatApplied.ToString("0.##") +
                "  remainingH=" + p.remainingHours.ToString("0.###") +
                "  fuelHeat=" + p.currentHeat.ToString("0.##") +
                "  shownTemp=" + p.currentShownTemp.ToString("0.##") +
                "  maxHours=" + p.maxHours.ToString("0.##") +
                "  maxHeat=" + p.maxHeat.ToString("0.##") +
                "  inForge=" + p.inForge +
                "  capBlocks=" + p.capBlocks +
                "  fireAddonsEmbers=" + p.fireAddonsEmbers +
                "  coalTooSoon=" + p.coalTooSoon +
                (p.coalTooSoon ? " (" + p.coalMinutesNeeded + "m)" : "") +
                "  tooWindy=" + p.tooWindy);
        }
    }

    // FireAddons' OnFeedFire postfix siphons rawHours * embersFuelRatio off the burn timer
    // for wood/coal/charcoal when embers are on and the fire is under 11h. That runs even
    // when vanilla refuses the add, which is why refused birch clicks dropped ~0.4h each.
    internal static class FireAddonsHook
    {
        private const float ElevenHours = 11f;
        private static bool s_resolved;
        private static object s_options;
        private static FieldInfo s_embersSystem;
        private static FieldInfo s_embersFuelRatio;
        private static FieldInfo s_embersTime;

        internal static bool EmbersOn => ReadOptions() && s_embersSystem != null && (bool)s_embersSystem.GetValue(s_options);

        internal static float SiphonHours(string itemName, float rawHours, float remainingHours, Fire fire)
        {
            if (!ReadOptions() || s_embersSystem == null || !(bool)s_embersSystem.GetValue(s_options))
                return 0f;
            if (string.IsNullOrEmpty(itemName))
                return 0f;
            string n = itemName.ToLowerInvariant();
            if (!(n.Contains("wood") || n.StartsWith("gear_coal") || n.StartsWith("gear_charcoal")))
                return 0f;
            if (remainingHours >= ElevenHours)
                return 0f;
            float maxEmber = s_embersTime != null ? (float)s_embersTime.GetValue(s_options) : 8f;
            if (fire.m_EmberDurationSecondsTOD >= maxEmber * 3600f)
                return 0f;
            float ratio = s_embersFuelRatio != null ? (float)s_embersFuelRatio.GetValue(s_options) : 0.2f;
            return rawHours * ratio;
        }

        internal static string Describe()
        {
            if (!ReadOptions())
                return "FireAddons not found (preview uses vanilla add only)";
            bool on = s_embersSystem != null && (bool)s_embersSystem.GetValue(s_options);
            float ratio = s_embersFuelRatio != null ? (float)s_embersFuelRatio.GetValue(s_options) : 0.2f;
            float hours = s_embersTime != null ? (float)s_embersTime.GetValue(s_options) : 8f;
            return "FireAddons embers " + (on ? "on" : "off") + "  ratio=" + ratio.ToString("0.###") + "  bankHours=" + hours.ToString("0.##");
        }

        private static bool ReadOptions()
        {
            if (s_resolved)
                return s_options != null;
            s_resolved = true;
            var type = System.Type.GetType("FireAddons.Settings, FireAddons");
            if (type == null)
            {
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = asm.GetType("FireAddons.Settings", false, false);
                    if (type != null)
                        break;
                }
            }
            if (type == null)
                return false;
            var field = type.GetField("options", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            s_options = field != null ? field.GetValue(null) : null;
            if (s_options == null)
                return false;
            var ot = s_options.GetType();
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            s_embersSystem = ot.GetField("embersSystem", f);
            s_embersFuelRatio = ot.GetField("embersFuelRatio", f);
            s_embersTime = ot.GetField("embersTime", f);
            return true;
        }
    }
}
