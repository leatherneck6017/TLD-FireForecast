using HarmonyLib;
using Il2Cpp;

namespace FireForecast
{
    internal static class Patches
    {
        private static string s_lastPredictKey;
        private static bool s_feedSnap;
        private static string s_feedItem;
        private static bool s_feedForge;
        private static float s_feedRemaining;
        private static float s_feedHeat;
        private static float s_feedShown;
        private static Prediction s_feedPredicted;
        private static bool s_feedHadPredict;

        [HarmonyPatch(typeof(Panel_FeedFire), nameof(Panel_FeedFire.Enable))]
        private static class EnablePatch
        {
            private static void Postfix(Panel_FeedFire __instance, bool enable)
            {
                if (!enable || FireForecastMod.FireOverhaulPresent)
                {
                    PreviewLabel.Hide();
                    s_lastPredictKey = null;
                }
            }
        }

        [HarmonyPatch(typeof(Panel_FeedFire), "RefreshFireDurationLabel")]
        private static class RefreshDurationPatch
        {
            private static void Postfix(Panel_FeedFire __instance)
            {
                UpdatePreview(__instance, true);
            }
        }

        [HarmonyPatch(typeof(Panel_FeedFire), nameof(Panel_FeedFire.OnScrollItemSelect))]
        private static class ScrollSelectPatch
        {
            private static void Postfix(Panel_FeedFire __instance)
            {
                UpdatePreview(__instance, true);
            }
        }

        private static void UpdatePreview(Panel_FeedFire panel, bool log)
        {
            if (FireForecastMod.FireOverhaulPresent)
            {
                PreviewLabel.Hide();
                return;
            }

            var fire = panel.m_FireplaceInteraction != null ? panel.m_FireplaceInteraction.Fire : null;
            var gear = panel.GetSelectedFuelSource();
            bool inForge = panel.FireInForge();

            if (!Preview.TryPredict(gear, fire, inForge, out var p))
            {
                PreviewLabel.Hide();
                return;
            }

            PreviewLabel.Show(panel, Preview.LabelText(p));

            if (!log)
                return;

            string key = p.itemName + "|" + p.condition.ToString("0.###") + "|" +
                p.remainingHours.ToString("0.##") + "|" + p.currentHeat.ToString("0.#") + "|" +
                p.addHours.ToString("0.###") + "|" + p.capBlocks + "|" + p.coalTooSoon + "|" + p.tooWindy;
            if (key == s_lastPredictKey)
                return;
            s_lastPredictKey = key;
            Preview.LogPrediction(p);
        }

        // log even when vanilla refuses the add (FireAddons may still siphon time)
        [HarmonyPatch(typeof(Panel_FeedFire), nameof(Panel_FeedFire.OnFeedFire))]
        private static class OnFeedFirePatch
        {
            private static void Prefix(Panel_FeedFire __instance)
            {
                s_feedSnap = false;
                if (FireForecastMod.FireOverhaulPresent || __instance == null)
                    return;
                var fire = __instance.m_FireplaceInteraction != null ? __instance.m_FireplaceInteraction.Fire : null;
                if (fire == null)
                    return;
                var gear = __instance.GetSelectedFuelSource();
                s_feedSnap = true;
                s_feedItem = gear != null ? gear.name : "?";
                s_feedForge = __instance.FireInForge();
                s_feedRemaining = fire.GetRemainingLifeTimeHours();
                s_feedHeat = fire.m_FuelHeatIncrease;
                s_feedShown = fire.GetCurrentTempIncrease();
                s_feedHadPredict = gear != null && Preview.TryPredict(gear, fire, s_feedForge, out s_feedPredicted);
            }

            private static void Postfix(Panel_FeedFire __instance)
            {
                if (!s_feedSnap || FireForecastMod.FireOverhaulPresent || __instance == null)
                    return;
                var fire = __instance.m_FireplaceInteraction != null ? __instance.m_FireplaceInteraction.Fire : null;
                if (fire == null)
                    return;
                LogDelta("feed", fire, s_feedItem, s_feedForge, s_feedRemaining, s_feedHeat, s_feedShown, s_feedHadPredict, s_feedPredicted);
                s_feedSnap = false;
                s_lastPredictKey = null;
            }
        }

        [HarmonyPatch(typeof(Fire), nameof(Fire.AddFuel))]
        private static class AddFuelPatch
        {
            private static bool s_snap;
            private static string s_item;
            private static bool s_forge;
            private static float s_remaining;
            private static float s_heat;
            private static float s_shown;
            private static Prediction s_predicted;
            private static bool s_hadPredict;

            private static void Prefix(Fire __instance, GearItem fuel, bool inForge)
            {
                s_snap = false;
                if (FireForecastMod.FireOverhaulPresent || __instance == null)
                    return;
                s_snap = true;
                s_item = fuel != null ? fuel.name : "?";
                s_forge = inForge;
                s_remaining = __instance.GetRemainingLifeTimeHours();
                s_heat = __instance.m_FuelHeatIncrease;
                s_shown = __instance.GetCurrentTempIncrease();
                s_hadPredict = fuel != null && Preview.TryPredict(fuel, __instance, inForge, out s_predicted);
            }

            private static void Postfix(Fire __instance)
            {
                if (!s_snap || FireForecastMod.FireOverhaulPresent || __instance == null)
                    return;
                LogDelta("add", __instance, s_item, s_forge, s_remaining, s_heat, s_shown, s_hadPredict, s_predicted);
                s_snap = false;
                s_lastPredictKey = null;
            }
        }

        private static void LogDelta(string tag, Fire fire, string item, bool inForge, float remBefore, float heatBefore, float shownBefore, bool hadPredict, Prediction predicted)
        {
            float remaining = fire.GetRemainingLifeTimeHours();
            float fuelHeat = fire.m_FuelHeatIncrease;
            float shownTemp = fire.GetCurrentTempIncrease();
            FireForecastMod.Debug(
                tag + "     item=" + item +
                "  inForge=" + inForge +
                "  remainingH before=" + remBefore.ToString("0.###") +
                " after=" + remaining.ToString("0.###") +
                " delta=" + Signed(remaining - remBefore) +
                "  fuelHeat before=" + heatBefore.ToString("0.##") +
                " after=" + fuelHeat.ToString("0.##") +
                " delta=" + Signed(fuelHeat - heatBefore) +
                "  shownTemp before=" + shownBefore.ToString("0.##") +
                " after=" + shownTemp.ToString("0.##") +
                " delta=" + Signed(shownTemp - shownBefore));

            if (!hadPredict)
                return;
            FireForecastMod.Debug(
                "compare item=" + item +
                "  predictedAdd=" + predicted.addHours.ToString("0.###") +
                "  modifiedHours=" + predicted.modifiedHours.ToString("0.###") +
                "  siphonHours=" + predicted.siphonHours.ToString("0.###") +
                "  actualAdd=" + (remaining - remBefore).ToString("0.###") +
                "  predictedHeat=" + predicted.heatApplied.ToString("0.##") +
                "  actualFuelHeat=" + (fuelHeat - heatBefore).ToString("0.##") +
                "  actualShownTemp=" + (shownTemp - shownBefore).ToString("0.##"));
        }

        private static string Signed(float value)
        {
            return (value >= 0f ? "+" : "") + value.ToString("0.###");
        }
    }
}
