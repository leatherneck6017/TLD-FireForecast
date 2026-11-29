using Il2Cpp;
using UnityEngine;

namespace FireForecast
{
    // clone a panel label (a new UILabel with no font NREs) and sit it under the stats box, centered on the fire icon
    internal static class PreviewLabel
    {
        private const string ObjectName = "FireForecast_AddsLabel";
        private const float Gap = 8f;
        private const float CaptionReach = 40f;
        private static UILabel s_label;

        internal static void Hide()
        {
            if (s_label != null)
                s_label.gameObject.SetActive(false);
        }

        internal static void Show(Panel_FeedFire panel, string text)
        {
            var label = Ensure(panel);
            if (label == null)
                return;
            Place(panel, label);
            label.gameObject.SetActive(true);
            label.text = text;
        }

        private static UILabel Ensure(Panel_FeedFire panel)
        {
            if (s_label != null)
                return s_label;

            var source = panel.m_Label_EstimatedFireDuration;
            if (source == null)
                source = panel.m_Label_FireTemperature;
            if (source == null)
                return null;

            var go = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
            go.name = ObjectName;
            go.SetActive(true);
            go.layer = source.gameObject.layer;

            var localize = go.GetComponent<UILocalize>();
            if (localize != null)
                UnityEngine.Object.DestroyImmediate(localize);

            s_label = go.GetComponent<UILabel>();
            if (s_label == null)
            {
                UnityEngine.Object.Destroy(go);
                return null;
            }

            s_label.overflowMethod = UILabel.Overflow.ResizeFreely;
            s_label.pivot = UIWidget.Pivot.Top;
            s_label.alignment = NGUIText.Alignment.Center;
            s_label.color = new Color(1f, 0.82f, 0.4f, 1f);
            s_label.SetAnchor((Transform)null);
            go.transform.localScale = source.transform.localScale;
            go.transform.localRotation = Quaternion.identity;
            return s_label;
        }

        private static void Place(Panel_FeedFire panel, UILabel label)
        {
            var parent = label.transform.parent;
            if (parent == null)
                return;

            // only the duration / heat numbers and the fire icon — not the fuel list or other panel chrome
            float minY = 0f, maxY = 0f, iconMinX = 0f, iconMaxX = 0f;
            bool any = false, anyIcon = false;
            Encapsulate(parent, panel.m_Label_EstimatedFireDuration, ref minY, ref maxY, ref any);
            Encapsulate(parent, panel.m_Label_FireTemperature, ref minY, ref maxY, ref any);
            Encapsulate(parent, panel.m_Sprite_FireFill, ref minY, ref maxY, ref any);
            if (panel.m_Sprite_FireFill != null)
                WidgetX(parent, panel.m_Sprite_FireFill, ref iconMinX, ref iconMaxX, ref anyIcon);

            // also the DURATION / HEAT OUTPUT captions, which sit one line under the numbers
            if (any && panel.m_Label_EstimatedFireDuration != null)
            {
                var box = panel.m_Label_EstimatedFireDuration.transform.parent;
                float clusterMinY = minY;
                if (box != null)
                {
                    foreach (var other in box.GetComponentsInChildren<UILabel>(true))
                    {
                        if (other == null || other == label)
                            continue;
                        if (!TryBounds(parent, other, out _, out _, out float otherMinY, out float otherMaxY))
                            continue;
                        if (otherMaxY < clusterMinY - CaptionReach)
                            continue;
                        Encapsulate(parent, other, ref minY, ref maxY, ref any);
                    }
                }
            }

            if (!any)
                return;

            float x;
            if (anyIcon)
                x = (iconMinX + iconMaxX) * 0.5f;
            else if (panel.m_Label_EstimatedFireDuration != null && panel.m_Label_FireTemperature != null)
                x = (panel.m_Label_EstimatedFireDuration.transform.localPosition.x + panel.m_Label_FireTemperature.transform.localPosition.x) * 0.5f;
            else
                x = label.transform.localPosition.x;

            label.transform.localPosition = new Vector3(x, minY - Gap, 0f);
        }

        private static bool TryBounds(Transform parent, UIWidget widget, out float minX, out float maxX, out float minY, out float maxY)
        {
            minX = maxX = minY = maxY = 0f;
            bool any = false;
            WidgetBounds(parent, widget, ref minX, ref maxX, ref minY, ref maxY, ref any);
            return any;
        }

        private static void Encapsulate(Transform parent, UIWidget widget, ref float minY, ref float maxY, ref bool any)
        {
            float minX = 0f, maxX = 0f;
            WidgetBounds(parent, widget, ref minX, ref maxX, ref minY, ref maxY, ref any);
        }

        private static void WidgetX(Transform parent, UIWidget widget, ref float minX, ref float maxX, ref bool any)
        {
            float minY = 0f, maxY = 0f;
            WidgetBounds(parent, widget, ref minX, ref maxX, ref minY, ref maxY, ref any);
        }

        private static void WidgetBounds(Transform parent, UIWidget widget, ref float minX, ref float maxX, ref float minY, ref float maxY, ref bool any)
        {
            if (widget == null || parent == null)
                return;
            var corners = widget.worldCorners;
            if (corners == null || corners.Length < 4)
                return;
            for (int i = 0; i < 4; i++)
            {
                var loc = parent.InverseTransformPoint(corners[i]);
                if (!any)
                {
                    minX = maxX = loc.x;
                    minY = maxY = loc.y;
                    any = true;
                }
                else
                {
                    if (loc.x < minX) minX = loc.x;
                    if (loc.x > maxX) maxX = loc.x;
                    if (loc.y < minY) minY = loc.y;
                    if (loc.y > maxY) maxY = loc.y;
                }
            }
        }
    }
}
