using System;
using System.Text.RegularExpressions;
using SuperTower.Runtime.Data;
using UnityEngine;

namespace SuperTower.Runtime.UI
{
    internal static class GameUiTextRules
    {
        public static string StripRichText(string text)
        {
            return string.IsNullOrWhiteSpace(text)
                ? string.Empty
                : Regex.Replace(text, "<.*?>", string.Empty);
        }

        public static string FormatSignedValue(int value, string suffix)
        {
            return (value >= 0 ? "+" : "") + value + suffix;
        }

        public static string ToRomanSkillLevel(int level)
        {
            switch (Mathf.Clamp(level, 1, 4))
            {
                case 4:
                    return "IV";
                case 3:
                    return "III";
                case 2:
                    return "II";
                default:
                    return "I";
            }
        }

        public static string ColorizeEffectName(string name, SkillEffectRecord effect)
        {
            return "<color=" + EffectNameColor(effect) + ">" + name + "</color>";
        }

        public static string ColorizeSkillAttributeKeywords(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            text = Regex.Replace(text, @"(?<![#\w])\d+(?:\.\d+)?%(?=ATK)", "<color=#FF5A4A>$0</color>");
            text = Regex.Replace(text, @"(?<![#\w])\d+(?:\.\d+)?%(?=MaxHP)", "<color=#55D86A>$0</color>");

            return Regex.Replace(text, "ATK|MaxHP|攻击力|最大生命|目标生命|自身生命|生命|速度", match =>
            {
                switch (match.Value)
                {
                    case "ATK":
                        return "<color=#FF5A4A>ATK</color>";
                    case "MaxHP":
                        return "<color=#55D86A>MaxHP</color>";
                    case "攻击力":
                        return "<color=#FF5A4A>攻击力</color>";
                    case "最大生命":
                        return "最大<color=#55D86A>生命</color>";
                    case "目标生命":
                        return "目标<color=#55D86A>生命</color>";
                    case "自身生命":
                        return "自身<color=#55D86A>生命</color>";
                    case "生命":
                        return "<color=#55D86A>生命</color>";
                    case "速度":
                        return "<color=#F0B13A>速度</color>";
                    default:
                        return match.Value;
                }
            });
        }

        public static string EffectNameColor(SkillEffectRecord effect)
        {
            return effect != null && effect.EffectKind == "Debuff" ? "#B26DFF" : "#58A6FF";
        }

        public static string FormatEffectKind(SkillEffectRecord effect)
        {
            return effect.EffectKind == "Debuff" ? "减益" : effect.EffectKind == "Buff" ? "增益" : "效果";
        }

        public static bool IsInstantSkillEffectForDescription(SkillEffectRecord effect)
        {
            if (effect == null)
            {
                return false;
            }

            return effect.EffectType == "ActionGaugePercent"
                || effect.EffectType == "Cleanse"
                || effect.EffectType == "DispelBuff"
                || effect.EffectType == "ReduceCooldown"
                || effect.EffectType == "TeamUp";
        }

        public static string FormatEffectDetail(SkillEffectRecord effect)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            var value = FormatAbsPercent(effect.Value);
            if (effect.EffectType == "FinalDamageTakenPercent")
            {
                return effect.Value < 0f ? "受到最终伤害降低" + value : "受到最终伤害提升" + value;
            }

            if (effect.EffectType == "Vulnerable")
            {
                return effect.Value < 0f ? "受到最终伤害降低" + value : "受到最终伤害提升" + value;
            }

            if (effect.EffectType == "AtkPercent")
            {
                return "攻击" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "SpdPercent")
            {
                return "速度" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "CritRate")
            {
                return "暴击几率" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "RegenPercent")
            {
                return "每次行动恢复最大生命" + value;
            }

            if (effect.EffectType == "Invincible")
            {
                return "不受任何伤害，且不会被施加新的减益";
            }

            if (effect.EffectType == "NoCrit")
            {
                return "无法暴击";
            }

            if (effect.EffectType == "Guard")
            {
                return "成为最高优先级攻击目标，受到直接伤害降低" + value;
            }

            if (effect.EffectType == "Endure")
            {
                return "受到致命伤害时保留1点生命";
            }

            if (effect.EffectType == "ShieldHp")
            {
                return "获得最大生命" + value + "的护盾，不叠加，高值覆盖低值";
            }

            if (effect.EffectType == "PoisonPercent" || effect.EffectType == "BleedPercent")
            {
                return "每层中毒每次行动损失最大生命" + value + "，最多9层";
            }

            if (IsInstantSkillEffectForDescription(effect))
            {
                return string.Empty;
            }

            if (effect.EffectType == "Stun")
            {
                return "无法行动";
            }

            if (effect.EffectType == "SkillBlock")
            {
                return "无法释放主动技能";
            }

            if (effect.EffectType == "HealBlock")
            {
                return "受到治疗降低";
            }

            return FormatEffectKind(effect) + FormatEffectValue(effect);
        }

        public static string GetEffectDescriptionKey(SkillEffectRecord effect, string displayName)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            var name = string.IsNullOrWhiteSpace(displayName) ? effect.Id : displayName.Trim();
            return name + "|" + FormatEffectDetail(effect);
        }

        public static string FormatSignedPercentSymbol(float value)
        {
            return value < 0f ? "-" : "+";
        }

        public static string FormatEffectValue(SkillEffectRecord effect)
        {
            if (effect == null || Math.Abs(effect.Value) < 0.0001f)
            {
                return string.Empty;
            }

            var prefix = effect.Value > 0f ? "+" : "";
            return prefix + FormatPercent(effect.Value);
        }

        public static string FormatAbsPercent(float value)
        {
            return FormatPercent(Math.Abs(value));
        }

        public static string FormatPercent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}
