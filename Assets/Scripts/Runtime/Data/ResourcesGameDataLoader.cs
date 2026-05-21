using System;
using UnityEngine;

namespace SuperTower.Runtime.Data
{
    public static class ResourcesGameDataLoader
    {
        public static GameDataJsonFiles Load(string root = "GameData/MVP")
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                root = "GameData/MVP";
            }

            return new GameDataJsonFiles
            {
                LanguageText = LoadAsset(root, "language_text"),
                GlobalConfig = LoadAsset(root, "global_config"),
                CharacterModel = LoadAsset(root, "character_model"),
                CharacterInitRange = LoadAsset(root, "character_init_range"),
                CharacterAptitudeRange = LoadAsset(root, "character_aptitude_range"),
                CharacterRatingWeight = LoadAsset(root, "character_rating_weight"),
                CharacterExp = LoadAsset(root, "character_exp"),
                Skill = LoadAsset(root, "skill"),
                SkillEffect = LoadAsset(root, "skill_effect"),
                InscriptionBookQuality = LoadAsset(root, "inscription_book_quality"),
                InscriptionBook = LoadAsset(root, "inscription_book"),
                InscriptionResonance = LoadAsset(root, "inscription_resonance"),
                StackableItemDefinition = LoadAsset(root, "stackable_item_definition"),
                AutoTowerDefinition = LoadAsset(root, "auto_tower_definition"),
                TowerStage = LoadAsset(root, "tower_stage"),
                TowerPowerTarget = LoadAsset(root, "tower_power_target"),
                TowerSubStage = LoadAsset(root, "tower_sub_stage"),
                TowerBossCharacterReward = LoadAsset(root, "tower_boss_character_reward"),
                TowerEnemyPool = LoadAsset(root, "tower_enemy_pool"),
                BossGroup = LoadAsset(root, "boss_group"),
                DungeonDefinition = LoadAsset(root, "dungeon_definition"),
                DungeonStage = LoadAsset(root, "dungeon_stage"),
                DungeonEncounter = LoadAsset(root, "dungeon_encounter"),
                DungeonEnemyGroup = LoadAsset(root, "dungeon_enemy_group"),
                TerritoryDefinition = LoadAsset(root, "territory_definition"),
                DropTable = LoadAsset(root, "drop_table"),
                InitialPlayerData = LoadAsset(root, "initial_player_data"),
            };
        }

        private static TextAsset LoadAsset(string root, string fileName)
        {
            var path = root.TrimEnd('/') + "/" + fileName;
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("缺少 Resources 数据：" + path);
            }

            return asset;
        }
    }
}

