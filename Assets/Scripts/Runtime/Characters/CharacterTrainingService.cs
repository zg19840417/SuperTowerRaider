using System;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Characters
{
    public sealed class CharacterTrainingService
    {
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator calculator;

        public CharacterTrainingService(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            calculator = new CharacterAttributeCalculator(store);
        }

        public CharacterTrainingResult TrainOneLevel(PlayerRuntimeState state, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("小人不存在");
            }

            var maxLevel = GetCharacterLevelCap(state);
            if (character.Level >= maxLevel)
            {
                return Fail("已达等级上限");
            }

            var cost = GetUpgradeGoldCost(character.Level);
            if (cost <= 0)
            {
                return Fail("缺少升级消耗");
            }

            if (state.Gold < cost)
            {
                return Fail("金币不足");
            }

            state.Gold -= cost;
            character.Level++;
            character.Exp = 0;
            CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            calculator.RefreshRating(character);
            return new CharacterTrainingResult
            {
                Success = true,
                GoldCost = cost,
                NewLevel = character.Level,
                LevelCap = maxLevel,
            };
        }

        public CharacterTrainingResult ResetLevel(PlayerRuntimeState state, string characterInstanceId)
        {
            if (state == null)
            {
                return Fail("玩家状态为空");
            }

            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("小人不存在");
            }

            if (character.Level <= 1)
            {
                return Fail("已经是1级");
            }

            var refund = GetResetGoldRefund(character.Level);
            state.Gold += refund;
            character.Level = 1;
            character.Exp = 0;
            CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            calculator.RefreshRating(character);
            return new CharacterTrainingResult
            {
                Success = true,
                GoldRefund = refund,
                NewLevel = character.Level,
                LevelCap = GetCharacterLevelCap(state),
            };
        }

        public int GetCharacterLevelCap(PlayerRuntimeState state)
        {
            var accountCap = Math.Max(1, state == null ? 1 : state.AccountLevel);
            return Math.Min(GetMaxCharacterLevel(), accountCap);
        }

        public int GetUpgradeGoldCost(int currentLevel)
        {
            if (!store.CharacterExpByLevel.TryGetValue(Math.Max(1, currentLevel), out var record))
            {
                return 0;
            }

            return Math.Max(0, record.ExpToNext);
        }

        public int GetResetGoldRefund(int currentLevel)
        {
            var refund = 0;
            for (var level = 1; level < Math.Max(1, currentLevel); level++)
            {
                refund += GetUpgradeGoldCost(level);
            }

            return refund;
        }

        private CharacterInstance FindCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            if (string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return null;
            }

            foreach (var character in state.Characters)
            {
                if (character.InstanceId == characterInstanceId)
                {
                    return character;
                }
            }

            return null;
        }

        private int GetMaxCharacterLevel()
        {
            if (!store.TryGetConfigInt("MaxCharacterLevel", out var value) || value <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: MaxCharacterLevel");
            }

            return value;
        }

        private static CharacterTrainingResult Fail(string reason)
        {
            return new CharacterTrainingResult { Success = false, Reason = reason };
        }
    }

    public sealed class CharacterTrainingResult
    {
        public bool Success;
        public string Reason;
        public int GoldCost;
        public int GoldRefund;
        public int NewLevel;
        public int LevelCap;
    }
}

