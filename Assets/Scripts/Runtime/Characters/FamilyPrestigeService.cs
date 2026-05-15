using System;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Characters
{
    public sealed class FamilyPrestigeUpgradeResult
    {
        public bool Success;
        public string Reason;
        public string FamilyId;
        public int NewLevel;
        public int PrestigeCost;
        public int RemainingPrestige;
    }

    public static class FamilyPrestigeService
    {
        public const int MaxLevel = 30;

        public static string GetFamilyId(string modelId)
        {
            if (string.IsNullOrWhiteSpace(modelId))
            {
                return string.Empty;
            }

            var value = modelId;
            const string prefix = "char_sw_";
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                value = value.Substring(prefix.Length);
            }

            foreach (var element in RuntimeGameRules.ElementIdPrefixes)
            {
                if (value.StartsWith(element, StringComparison.Ordinal))
                {
                    value = value.Substring(element.Length);
                    break;
                }
            }

            return value;
        }

        public static bool IsPrestigeQuality(CharacterQuality quality)
        {
            switch (quality)
            {
                case CharacterQuality.R:
                case CharacterQuality.SR:
                case CharacterQuality.SSR:
                case CharacterQuality.UR:
                case CharacterQuality.LE:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsPrestigeQuality(string qualityId)
        {
            return Enum.TryParse(qualityId, out CharacterQuality quality) && IsPrestigeQuality(quality);
        }

        public static int GetPrestige(PlayerRuntimeState state, string familyId)
        {
            var entry = FindPrestige(state, familyId);
            return entry == null ? 0 : Math.Max(0, entry.Prestige);
        }

        public static int GetSeasonPrestige(PlayerRuntimeState state, string familyId)
        {
            var entry = FindPrestige(state, familyId);
            return entry == null ? 0 : Math.Max(0, entry.SeasonPrestige);
        }

        public static int GetLevel(PlayerRuntimeState state, string familyId)
        {
            var entry = FindPrestige(state, familyId);
            return entry == null ? 0 : Math.Max(0, Math.Min(MaxLevel, entry.Level));
        }

        public static int GetNextLevelCost(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxLevel)
            {
                return 0;
            }

            return 50 + currentLevel * 50;
        }

        public static float GetStatMultiplier(PlayerRuntimeState state, string familyId)
        {
            return 1f + GetLevel(state, familyId) * 0.01f;
        }

        public static int GetPrestigeGain(GameDataStore store, CharacterQuality quality)
        {
            return GetConfiguredPrestige(store, "FamilyPrestigeDuplicate", quality, GetFallbackPrestigeGain(quality));
        }

        public static void ClearSeasonPrestige(PlayerRuntimeState state)
        {
            if (state == null || state.FamilyPrestiges == null)
            {
                return;
            }

            foreach (var entry in state.FamilyPrestiges)
            {
                if (entry != null)
                {
                    entry.SeasonPrestige = 0;
                }
            }
        }

        public static FamilyPrestigeUpgradeResult Upgrade(PlayerRuntimeState state, string familyId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            if (string.IsNullOrWhiteSpace(familyId))
            {
                return Fail("家族不存在");
            }

            var entry = EnsurePrestige(state, familyId);
            entry.Level = Math.Max(0, Math.Min(MaxLevel, entry.Level));
            entry.Prestige = Math.Max(0, entry.Prestige);
            if (entry.Level >= MaxLevel)
            {
                return Fail("家族之力已满级");
            }

            var cost = GetNextLevelCost(entry.Level);
            if (entry.Prestige < cost)
            {
                return Fail("家族之力不足");
            }

            entry.Prestige -= cost;
            entry.Level++;
            return new FamilyPrestigeUpgradeResult
            {
                Success = true,
                FamilyId = familyId,
                NewLevel = entry.Level,
                PrestigeCost = cost,
                RemainingPrestige = entry.Prestige,
            };
        }

        public static int AddDuplicatePrestigeOrConvertToDiamond(
            PlayerRuntimeState state,
            string familyId,
            int amount,
            out int prestigeAdded)
        {
            return AddDuplicatePrestigeOrConvertToDiamond(state, familyId, amount, out prestigeAdded, out _);
        }

        public static int AddDuplicatePrestigeOrConvertToDiamond(
            PlayerRuntimeState state,
            string familyId,
            int amount,
            out int prestigeAdded,
            out int seasonPrestigeAdded)
        {
            prestigeAdded = 0;
            seasonPrestigeAdded = 0;
            if (state == null || string.IsNullOrWhiteSpace(familyId) || amount <= 0)
            {
                return 0;
            }

            var entry = EnsurePrestige(state, familyId);
            entry.Level = Math.Max(0, Math.Min(MaxLevel, entry.Level));
            entry.Prestige = Math.Max(0, entry.Prestige);
            entry.SeasonPrestige = Math.Max(0, entry.SeasonPrestige);
            if (entry.Level >= MaxLevel)
            {
                entry.SeasonPrestige += amount;
                seasonPrestigeAdded = amount;
                return 0;
            }

            entry.Prestige += amount;
            prestigeAdded = amount;
            return 0;
        }

        private static FamilyPrestigeState EnsurePrestige(PlayerRuntimeState state, string familyId)
        {
            state.FamilyPrestiges = state.FamilyPrestiges ?? new System.Collections.Generic.List<FamilyPrestigeState>();
            var entry = FindPrestige(state, familyId);
            if (entry != null)
            {
                return entry;
            }

            entry = new FamilyPrestigeState { FamilyId = familyId, Level = 0, Prestige = 0, SeasonPrestige = 0 };
            state.FamilyPrestiges.Add(entry);
            return entry;
        }

        private static FamilyPrestigeState FindPrestige(PlayerRuntimeState state, string familyId)
        {
            if (state == null || state.FamilyPrestiges == null)
            {
                return null;
            }

            foreach (var entry in state.FamilyPrestiges)
            {
                if (entry != null && entry.FamilyId == familyId)
                {
                    return entry;
                }
            }

            return null;
        }

        private static int GetConfiguredPrestige(GameDataStore store, string prefix, CharacterQuality quality, int fallback)
        {
            if (store != null && store.TryGetConfigInt(prefix + quality, out var value) && value >= 0)
            {
                return value;
            }

            return fallback;
        }

        private static int GetFallbackPrestigeGain(CharacterQuality quality)
        {
            switch (quality)
            {
                case CharacterQuality.SP:
                    return 0;
                case CharacterQuality.LE:
                    return 6400;
                case CharacterQuality.UR:
                    return 1600;
                case CharacterQuality.SSR:
                    return 200;
                case CharacterQuality.SR:
                    return 40;
                case CharacterQuality.R:
                    return 10;
                default:
                    return 0;
            }
        }

        private static FamilyPrestigeUpgradeResult Fail(string reason)
        {
            return new FamilyPrestigeUpgradeResult { Success = false, Reason = reason };
        }
    }
}
