#if MELONLOADER
using Il2Cpp;
using Il2CppTMPro;
#else
using TMPro;
#endif
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace ShopLuck
{
    [HarmonyPatch(typeof(Settings))]
    internal static class Options
    {
        internal const int MaxLevels = 20;
        internal static readonly Option Levels = new("Levels", "Upgrade levels", 1, MaxLevels, MaxLevels);
        internal static readonly Option Maximum = new("Maximum", "Max bonus Luck (%)", 1, 100, 60);
        internal static readonly Option Price = new("Price", "First level (silver)", 1, 50, 6);
        internal static readonly Option Increase = new("Increase", "Extra silver per level", 0, 100, 6);
        internal static readonly Option Growth = new("Growth", "Price growth per level (%)", 0, 100, 15);

        internal static readonly Option[] All = { Levels, Maximum, Price, Increase, Growth };
        static bool _changed;

        static Options()
        {
            var data = SaveData.Current;
            if (data == null)
                return;

            foreach (var option in All)
            {
                if (!data.Settings.TryGetValue(option.Key, out var value))
                    continue;

                option.Value = value;
                if (option.Value != value)
                    _changed = true;
            }
        }

        [HarmonyPrefix, HarmonyPatch(nameof(Settings.Start))]
        static void AddSettings(Settings __instance)
        {
            var parent = __instance.otherContent;
            if (parent == null || parent.Find("ShopLuck") != null)
                return;

            var header = UnityEngine.Object.Instantiate(__instance.headerPrefab, parent);
            header.name = "ShopLuck";
            UnityEngine.Object.Destroy(header.GetComponent<SettingsHeaderMonoObject>());
            SetLabel(header.GetComponentInChildren<TextMeshProUGUI>(true), "Shop Luck");

            var tips = new Dictionary<Option, ToolTipObject>();
            foreach (var option in All)
            {
                var row = UnityEngine.Object.Instantiate(__instance.sliderPrefab, parent);
                row.name = "ShopLuck." + option.Key;
                var native = row.GetComponent<SliderSetting>();
                SetLabel(native.settingName, option.Label);
                SetLabel(native.t_disabledText, "Locked");
                var slider = native.slider;
                var input = native.valueText;
                UnityEngine.Object.Destroy(native);

                tips[option] = AddTooltip(row.transform.Find("Content/Left"));
                AddTooltip(row.transform);

                slider.onValueChanged = new Slider.SliderEvent();
                slider.wholeNumbers = true;
                slider.minValue = option.Min;
                slider.maxValue = option.Max;
                input.contentType = TMP_InputField.ContentType.IntegerNumber;
                input.onEndEdit = new TMP_InputField.SubmitEvent();

                void Sync()
                {
                    slider.SetValueWithoutNotify(option.Value);
                    input.SetTextWithoutNotify(option.Value.ToString());
                }

                void SetValue(int value)
                {
                    if (GetLockReason() != null)
                    {
                        Sync();
                        return;
                    }

                    var previous = option.Value;
                    option.Value = value;
                    Sync();
                    if (previous == option.Value)
                        return;

                    _changed = true;
                    UpdateDescriptions(tips);
                }

                Sync();
                slider.onValueChanged.AddListener(new Action<float>(value => SetValue((int)value)));
                input.onEndEdit.AddListener(new Action<string>(text =>
                {
                    if (int.TryParse(text, out var value))
                        SetValue(value);
                    else
                        Sync();
                }));
            }
            UpdateDescriptions(tips);
            RefreshLock(__instance);
        }

        [HarmonyPostfix, HarmonyPatch(nameof(Settings.OnEnable))]
        static void RefreshLock(Settings __instance)
        {
            var parent = __instance.otherContent;
            if (parent == null || parent.Find("ShopLuck") == null)
                return;

            var reason = GetLockReason();
            var locked = reason != null;
            foreach (var option in All)
            {
                var row = parent.Find("ShopLuck." + option.Key);
                row.gameObject.GetComponentInChildren<Slider>(true).interactable = !locked;
                row.gameObject.GetComponentInChildren<TMP_InputField>(true).interactable = !locked;
                row.Find("Content/Right/DisabledOverlay").gameObject.SetActive(locked);
                var tooltip = row.Find("TooltipHitbox").GetComponent<ToolTipObject>();
                tooltip.text = reason;
                tooltip.gameObject.SetActive(locked);
            }
        }

        [HarmonyPostfix, HarmonyPatch(nameof(Settings.OnDisable))]
        static void ApplySettings()
        {
            if (!_changed)
                return;

            LuckUpgrade.Refresh();
            if (SaveData.TrySave())
                _changed = false;
        }

        static void UpdateDescriptions(Dictionary<Option, ToolTipObject> tips)
        {
            var perLevel = $"+{LuckUpgrade.BonusPercent(1):0.##}% Luck per level";
            tips[Levels].text = $"Split the maximum bonus evenly across the upgrades. Refund all Luck levels before changing settings.\n{perLevel}";
            tips[Maximum].text = $"The full bonus stacks with your character's starting Luck. Changes apply on your next run.\n{perLevel}";

            var item = LuckUpgrade.PrepareItem();
            var preview = $"One upgrade costs {item.price} silver.";
            if (item.maxLevel > 1)
            {
                var prices = new List<int>();
                var count = item.maxLevel <= 7 ? item.maxLevel : 6;
                for (var i = 0; i < count; i++)
                    prices.Add(item.GetLevelPrice(i));

                preview = "Silver per level\n" + string.Join(", ", prices);
                if (item.maxLevel > count)
                    preview += $" ... {item.GetLevelPrice(item.maxLevel - 1)}";
            }

            tips[Price].text = $"Set the cost of the first upgrade. Set both increases to zero for a fixed price.\n{preview}";
            tips[Increase].text = $"Add this much silver for each level you already own. This part never multiplies.\n{preview}";
            tips[Growth].text = Growth.Value == 0
                ? $"At 0%, only extra silver can raise the price.\n{preview}"
                : $"Multiply the base price by {item.exponentialMultiplier:0.00} each level, then add the extra silver.\n{preview}";
        }

        static string GetLockReason()
        {
            var data = SaveData.Current;
            if (data == null)
                return "ShopLuck could not load its data.";

            if (data.Purchases.Values.Any(level => level > 0))
                return "Refund all Luck upgrades in the shop on every profile to change these settings.";

            return null;
        }

        static ToolTipObject AddTooltip(Transform parent)
        {
            var hitbox = new GameObject("TooltipHitbox");
            var rect = hitbox.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            hitbox.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = hitbox.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            var tip = hitbox.AddComponent<ToolTipObject>();
            tip.hoverTimeForShow = 0.25f;
            return tip;
        }

        static void SetLabel(TextMeshProUGUI label, string text)
        {
            var localization = label.GetComponent<LocalizeStringEvent>();
            if (localization != null)
                localization.enabled = false;
            label.text = text;
        }
    }

    internal sealed class Option
    {
        int _value;

        internal string Key { get; }
        internal string Label { get; }
        internal int Min { get; }
        internal int Max { get; }

        internal int Value
        {
            get { return _value; }
            set { _value = Math.Clamp(value, Min, Max); }
        }

        internal Option(string key, string label, int min, int max, int initial)
        {
            Key = key;
            Label = label;
            Min = min;
            Max = max;
            Value = initial;
        }
    }
}