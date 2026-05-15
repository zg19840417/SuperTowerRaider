using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Tower;
using UnityEditor;
using UnityEngine;

namespace SuperTower.Editor
{
    public static class CharacterBattleAuditTool
    {
        private static readonly int[] KeyAuditLevels = { 1, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60 };
        private static readonly int[] DefaultAuditStages = { 50, 100, 150, 200, 250, 300 };
        private static readonly int[] QuickAuditLevels = { 20, 40, 60 };
        private static readonly int[] QuickAuditStages = { 50, 100, 200, 300 };
        private static readonly int[] DefaultSeeds = { 1001, 1002, 1003 };
        private static readonly int[] QuickSeeds = { 1001 };
        private static readonly string[] LegacySuspectCharacters =
        {
            "char_sw_water_fairy",
            "char_sw_wind_magical_archer",
            "char_sw_fire_magical_archer",
            "char_sw_water_magical_archer",
            "char_sw_wind_ninja",
            "char_sw_fire_vampire",
            "char_sw_fire_serpent",
            "char_sw_dark_living_armor",
        };

        [MenuItem("SuperTower/Balance Audit/Run Full Character Battle Audit")]
        public static void RunFullMenu()
        {
            var path = Run(new AuditOptions());
            Debug.Log("Full character battle audit complete: " + path);
        }

        [MenuItem("SuperTower/Balance Audit/Run Quick Character Battle Audit")]
        public static void RunQuickMenu()
        {
            var path = Run(new AuditOptions
            {
                Quick = true,
                MaxCharacters = 20,
            });
            Debug.Log("Quick character battle audit complete: " + path);
        }

        [MenuItem("SuperTower/Balance Audit/Run Legacy Suspect Character Battle Audit")]
        public static void RunMenu()
        {
            var path = Run(new AuditOptions
            {
                LegacySuspectsOnly = true,
                Levels = QuickAuditLevels,
                Stages = QuickAuditStages,
                Seeds = DefaultSeeds,
            });
            Debug.Log("Character battle audit complete: " + path);
        }

        public static void RunBatch()
        {
            var path = Run(ParseCommandLineOptions());
            Debug.Log("Character battle audit batch complete: " + path);
        }

        public static string Run()
        {
            return Run(ParseCommandLineOptions());
        }

        public static string Run(AuditOptions options)
        {
            options = options ?? new AuditOptions();
            options.Normalize();
            Debug.Log("Character battle audit paths: cwd=" + Directory.GetCurrentDirectory() + ", dataPath=" + Application.dataPath);
            var store = GameDataStore.Load(ResourcesGameDataLoader.Load());
            var rows = new List<AuditRow>();
            var characterIds = options.LegacySuspectsOnly
                ? new List<string>(LegacySuspectCharacters)
                : BuildAuditCharacterIds(store, options.CharacterOffset, options.MaxCharacters);

            foreach (var level in options.Levels)
            {
                foreach (var characterId in characterIds)
                {
                    if (!store.CharacterModelById.TryGetValue(characterId, out var model) || !IsAuditablePlayerModel(model))
                    {
                        continue;
                    }

                    foreach (var stage in options.Stages)
                    {
                        if (!store.TowerStageById.ContainsKey(stage))
                        {
                            continue;
                        }

                        RunCharacterStageAudit(store, rows, characterId, level, stage, options.Seeds);
                    }
                }
            }

            var output = GetOutputPath(options.OutputPath);
            var outputDirectory = Path.GetDirectoryName(output);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            WriteCsv(output, rows);
            var fileInfo = new FileInfo(output);
            Debug.Log("Character battle audit write check: path=" + output + ", characters=" + characterIds.Count.ToString(CultureInfo.InvariantCulture) + ", rows=" + rows.Count.ToString(CultureInfo.InvariantCulture) + ", exists=" + fileInfo.Exists + ", length=" + (fileInfo.Exists ? fileInfo.Length.ToString(CultureInfo.InvariantCulture) : "0"));
            return output;
        }

        private static AuditOptions ParseCommandLineOptions()
        {
            var options = new AuditOptions();
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (string.Equals(arg, "-characterBattleAuditOutput", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    options.OutputPath = args[++i];
                }
                else if (string.Equals(arg, "-characterBattleAuditMode", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    var mode = args[++i];
                    options.Quick = string.Equals(mode, "quick", StringComparison.OrdinalIgnoreCase);
                    options.LegacySuspectsOnly = string.Equals(mode, "legacy", StringComparison.OrdinalIgnoreCase);
                }
                else if (string.Equals(arg, "-characterBattleAuditMaxCharacters", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    if (int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxCharacters))
                    {
                        options.MaxCharacters = maxCharacters;
                    }
                }
                else if (string.Equals(arg, "-characterBattleAuditOffset", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    if (int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset))
                    {
                        options.CharacterOffset = offset;
                    }
                }
                else if (string.Equals(arg, "-characterBattleAuditStages", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    options.Stages = ParseIntList(args[++i], DefaultAuditStages);
                }
                else if (string.Equals(arg, "-characterBattleAuditLevels", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    options.Levels = ParseIntList(args[++i], KeyAuditLevels);
                }
                else if (string.Equals(arg, "-characterBattleAuditSeeds", StringComparison.OrdinalIgnoreCase) && i < args.Length - 1)
                {
                    options.Seeds = ParseIntList(args[++i], DefaultSeeds);
                }
            }

            return options;
        }

        private static int[] ParseIntList(string value, int[] fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            var result = new List<int>();
            foreach (var part in value.Split(','))
            {
                if (int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var item))
                {
                    result.Add(item);
                }
            }

            return result.Count == 0 ? fallback : result.ToArray();
        }

        private static string GetOutputPath(string explicitOutputPath)
        {
            if (!string.IsNullOrWhiteSpace(explicitOutputPath))
            {
                return Path.GetFullPath(explicitOutputPath);
            }

            var outputDirectory = Environment.GetEnvironmentVariable("TERRITORY_AUDIT_OUTPUT_DIR");
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                return Path.GetFullPath(Path.Combine(outputDirectory, "character_battle_audit.csv"));
            }

            var projectRoot = @"D:\77-myProject";
            var directory = Directory.Exists(projectRoot)
                ? Path.Combine(projectRoot, "audit_outputs")
                : Path.Combine(Path.GetTempPath(), "SuperTowerRaiderAudit");
            return Path.GetFullPath(Path.Combine(directory, "character_battle_audit.csv"));
        }

        private static List<string> BuildAuditCharacterIds(GameDataStore store, int characterOffset, int maxCharacters)
        {
            var models = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (IsAuditablePlayerModel(model))
                {
                    models.Add(model);
                }
            }

            models.Sort((left, right) =>
            {
                var order = left.ReleaseOrderId.CompareTo(right.ReleaseOrderId);
                if (order != 0)
                {
                    return order;
                }

                order = string.Compare(left.QualityId, right.QualityId, StringComparison.Ordinal);
                return order != 0 ? order : string.Compare(left.Id, right.Id, StringComparison.Ordinal);
            });

            var result = new List<string>();
            for (var i = Math.Max(0, characterOffset); i < models.Count; i++)
            {
                var model = models[i];
                result.Add(model.Id);
                if (maxCharacters > 0 && result.Count >= maxCharacters)
                {
                    break;
                }
            }

            return result;
        }

        private static bool IsAuditablePlayerModel(CharacterModelRecord model)
        {
            return model != null && model.Enabled && model.PlayerObtainable && !model.IsMonster;
        }

        private static void RunCharacterStageAudit(GameDataStore store, List<AuditRow> rows, string characterId, int level, int stage, int[] seeds)
        {
            var subStageCount = TowerStageRoute.GetSubStageCount(stage);
            for (var subStage = 1; subStage <= subStageCount; subStage++)
            {
                foreach (var seed in seeds)
                {
                    var team = CreateAuditTeam(store, characterId, level, seed);
                    if (team.Count == 0)
                    {
                        continue;
                    }

                    var auditInstanceId = team[0].InstanceId;
                    var setup = CreateSetup(store, stage, subStage, team, seed);
                    var battle = new TowerBattleFactory(store, seed).Simulate(setup);
                    rows.Add(BuildRow(store, battle, setup, characterId, auditInstanceId, level, seed, team));
                }
            }
        }

        private static TowerBattleSetup CreateSetup(GameDataStore store, int stage, int subStage, List<CharacterInstance> team, int seed)
        {
            var factory = new TowerBattleFactory(store, seed);
            var completedSubStages = Math.Max(0, subStage - 1);
            var encounterType = TowerStageRoute.GetEncounterType(stage, completedSubStages);
            return encounterType == TowerStageRoute.EncounterBoss
                ? factory.CreateBossBattle(stage, completedSubStages, team)
                : factory.CreateMonsterBattle(stage, completedSubStages, team);
        }

        private static List<CharacterInstance> CreateAuditTeam(GameDataStore store, string characterId, int level, int seed)
        {
            var factory = new CharacterInstanceFactory(store, seed);
            var model = store.CharacterModelById[characterId];
            var members = new List<CharacterInstance>
            {
                CreateMember(store, factory, characterId, level, 1, PreferredRow(model), 2),
            };

            foreach (var teammateId in SelectTeammates(store, characterId))
            {
                if (!store.CharacterModelById.TryGetValue(teammateId, out var teammate) || !IsAuditablePlayerModel(teammate))
                {
                    continue;
                }

                var slot = members.Count + 1;
                members.Add(CreateMember(store, factory, teammateId, level, slot, PreferredRow(teammate), PreferredColumn(slot)));
                if (members.Count >= 5)
                {
                    break;
                }
            }

            return members;
        }

        private static CharacterInstance CreateMember(
            GameDataStore store,
            CharacterInstanceFactory factory,
            string modelId,
            int level,
            int teamSlot,
            string row,
            int column)
        {
            var member = factory.CreateBattleCharacter(modelId, level, row, column, 1f);
            member.TeamSlot = teamSlot;
            member.Row = row;
            member.Column = column;
            ApplyRecommendedInscriptionProfile(store, member, level);
            return member;
        }

        private static List<string> SelectTeammates(GameDataStore store, string characterId)
        {
            var result = new List<string>();
            var used = new HashSet<string>(StringComparer.Ordinal) { characterId };
            if (!store.CharacterModelById.TryGetValue(characterId, out var model))
            {
                return result;
            }

            AddFirstByProfession(store, result, used, RuntimeGameRules.ProfessionDefense, model.Element, 1);
            AddFirstByProfession(store, result, used, RuntimeGameRules.ProfessionSupport, model.Element, 1);
            AddFirstByProfession(store, result, used, RuntimeGameRules.ProfessionAttack, model.Element, 1);
            AddFirstByElement(store, result, used, CounteredByElement(model.Element), 1);
            AddFirstByProfession(store, result, used, string.Empty, string.Empty, 4);
            return result;
        }

        private static void AddFirstByProfession(
            GameDataStore store,
            List<string> result,
            HashSet<string> used,
            string profession,
            string preferredElement,
            int count)
        {
            foreach (var model in SortedPlayerModels(store))
            {
                if (result.Count >= 4 || count <= 0)
                {
                    return;
                }

                if (used.Contains(model.Id))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(profession) && model.Profession != profession)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(preferredElement) && model.Element != preferredElement)
                {
                    continue;
                }

                result.Add(model.Id);
                used.Add(model.Id);
                count--;
            }
        }

        private static void AddFirstByElement(GameDataStore store, List<string> result, HashSet<string> used, string element, int count)
        {
            foreach (var model in SortedPlayerModels(store))
            {
                if (result.Count >= 4 || count <= 0)
                {
                    return;
                }

                if (used.Contains(model.Id) || model.Element != element)
                {
                    continue;
                }

                result.Add(model.Id);
                used.Add(model.Id);
                count--;
            }
        }

        private static List<CharacterModelRecord> SortedPlayerModels(GameDataStore store)
        {
            var models = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (IsAuditablePlayerModel(model))
                {
                    models.Add(model);
                }
            }

            models.Sort((left, right) =>
            {
                var professionScore = ProfessionSortScore(left.Profession).CompareTo(ProfessionSortScore(right.Profession));
                if (professionScore != 0)
                {
                    return professionScore;
                }

                var qualityScore = QualitySortScore(right.QualityId).CompareTo(QualitySortScore(left.QualityId));
                if (qualityScore != 0)
                {
                    return qualityScore;
                }

                var order = left.ReleaseOrderId.CompareTo(right.ReleaseOrderId);
                return order != 0 ? order : string.Compare(left.Id, right.Id, StringComparison.Ordinal);
            });
            return models;
        }

        private static int ProfessionSortScore(string profession)
        {
            if (profession == RuntimeGameRules.ProfessionDefense)
            {
                return 0;
            }

            if (profession == RuntimeGameRules.ProfessionSupport)
            {
                return 1;
            }

            return 2;
        }

        private static int QualitySortScore(string qualityId)
        {
            switch (qualityId)
            {
                case "LE": return 5;
                case "UR": return 4;
                case "SSR": return 3;
                case "SR": return 2;
                case "R": return 1;
                default: return 0;
            }
        }

        private static string CounteredByElement(string element)
        {
            switch (element)
            {
                case "Water": return "Wind";
                case "Fire": return "Water";
                case "Wind": return "Fire";
                default: return element;
            }
        }

        private static string PreferredRow(CharacterModelRecord model)
        {
            if (!string.IsNullOrWhiteSpace(model.DefaultRow))
            {
                return model.DefaultRow;
            }

            return model.Profession == RuntimeGameRules.ProfessionDefense ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack;
        }

        private static int PreferredColumn(int slot)
        {
            switch (slot)
            {
                case 2:
                    return 1;
                case 3:
                    return 3;
                case 4:
                    return 1;
                default:
                    return 3;
            }
        }

        private static void ApplyRecommendedInscriptionProfile(GameDataStore store, CharacterInstance member, int level)
        {
            CharacterSkillService.RefreshInscriptionSlotStates(member);
            var quality = ResolveInscriptionQuality(level);
            var value = ResolveInscriptionValue(quality);
            var stats = ResolveRecommendedStats(store, member);
            foreach (var slot in member.InscriptionSlots)
            {
                if (slot == null || !slot.Unlocked)
                {
                    continue;
                }

                slot.InscriptionInstanceId = member.InstanceId + "_audit_inscription_" + slot.SlotIndex.ToString(CultureInfo.InvariantCulture);
                slot.TemplateId = "audit_" + quality.ToLowerInvariant();
                slot.FamilyId = ResolveInscriptionFamily(member, quality, slot.SlotIndex);
                slot.InscriptionType = string.IsNullOrWhiteSpace(slot.SlotType) ? "Universal" : slot.SlotType;
                slot.QualityId = quality;
                slot.MainStat = stats[0];
                slot.MainValue = value;
                slot.SubStat1 = stats[1];
                slot.SubValue1 = value;
                slot.SubStat2 = stats[2];
                slot.SubValue2 = value;
            }
        }

        private static string ResolveInscriptionQuality(int level)
        {
            if (level >= 45)
            {
                return "SSR";
            }

            if (level >= 25)
            {
                return "SR";
            }

            return "R";
        }

        private static float ResolveInscriptionValue(string quality)
        {
            switch (quality)
            {
                case "SSR":
                case "UR":
                    return 0.096f;
                case "SR":
                    return 0.108f;
                default:
                    return 0.144f;
            }
        }

        private static string[] ResolveRecommendedStats(GameDataStore store, CharacterInstance member)
        {
            if (store.CharacterModelById.TryGetValue(member.ModelId, out var model)
                && !string.IsNullOrWhiteSpace(model.RecommendedInscriptionStats))
            {
                var parts = model.RecommendedInscriptionStats.Split(',');
                if (parts.Length >= 3)
                {
                    return new[] { NormalizeStat(parts[0], member), NormalizeStat(parts[1], member), NormalizeStat(parts[2], member) };
                }
            }

            if (member.Profession == RuntimeGameRules.ProfessionDefense)
            {
                return new[] { "HpPercent", "Resistance", "Accuracy" };
            }

            if (member.Profession == RuntimeGameRules.ProfessionSupport)
            {
                return new[] { "SpdFlat", "Accuracy", "Resistance" };
            }

            return new[] { "AtkPercent", "CritRate", "CritDamage" };
        }

        private static string NormalizeStat(string stat, CharacterInstance member)
        {
            stat = string.IsNullOrWhiteSpace(stat) ? string.Empty : stat.Trim();
            switch (stat)
            {
                case "HpPercent":
                case "AtkPercent":
                case "SpdFlat":
                case "CritRate":
                case "CritDamage":
                case "Accuracy":
                case "Resistance":
                    return stat;
                default:
                    return member.Profession == RuntimeGameRules.ProfessionDefense ? "HpPercent" : "AtkPercent";
            }
        }

        private static string ResolveInscriptionFamily(CharacterInstance member, string quality, int slotIndex)
        {
            if (quality == "R")
            {
                return "audit_no_set";
            }

            if (member.Profession == RuntimeGameRules.ProfessionDefense)
            {
                return slotIndex <= 4 ? "guard" : "endure";
            }

            if (member.Profession == RuntimeGameRules.ProfessionSupport)
            {
                return slotIndex <= 4 ? "swift" : "focus";
            }

            return slotIndex <= 4 ? "fatal" : "blade";
        }

        private static AuditRow BuildRow(
            GameDataStore store,
            BattleResult battle,
            TowerBattleSetup setup,
            string characterId,
            string auditInstanceId,
            int level,
            int seed,
            List<CharacterInstance> team)
        {
            var playerDamage = 0;
            var playerHealing = 0;
            var playerDamageTaken = 0;
            var controlled = 0;
            var auditCharacterActions = 0;
            var auditCharacterDamage = 0;
            var auditCharacterHealing = 0;
            var auditCharacterDamageTaken = 0;
            foreach (var log in battle.Logs)
            {
                var isAuditActor = !string.IsNullOrWhiteSpace(auditInstanceId)
                    && string.Equals(log.ActorId, "player:" + auditInstanceId, StringComparison.Ordinal);
                if (isAuditActor)
                {
                    auditCharacterActions++;
                }

                foreach (var change in log.TargetChanges)
                {
                    if (change.TargetId == null)
                    {
                        continue;
                    }

                    var value = Math.Abs(change.Value);
                    if (change.DisplayKind == "Heal")
                    {
                        if (change.TargetId.StartsWith("player:", StringComparison.Ordinal))
                        {
                            playerHealing += value;
                        }

                        if (isAuditActor)
                        {
                            auditCharacterHealing += value;
                        }
                    }
                    else if (change.TargetId.StartsWith("enemy:", StringComparison.Ordinal) && change.AfterHp < change.BeforeHp)
                    {
                        playerDamage += value;
                        if (isAuditActor)
                        {
                            auditCharacterDamage += value;
                        }
                    }
                    else if (change.TargetId.StartsWith("player:", StringComparison.Ordinal) && change.AfterHp < change.BeforeHp)
                    {
                        playerDamageTaken += value;
                        if (string.Equals(change.TargetId, "player:" + auditInstanceId, StringComparison.Ordinal))
                        {
                            auditCharacterDamageTaken += value;
                        }
                    }

                    if (change.DisplayEffectId != null
                        && store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var effect)
                        && IsControlEffect(effect))
                    {
                        controlled++;
                    }
                }
            }

            return new AuditRow
            {
                CharacterId = characterId,
                Level = level,
                Stage = setup.Stage.StageId,
                SubStage = setup.SubStageIndex,
                EncounterType = setup.EncounterType,
                Seed = seed,
                Status = battle.Status.ToString(),
                Rounds = battle.Rounds,
                PlayerAlive = CountAlive(battle, BattleSide.Player),
                EnemyAlive = CountAlive(battle, BattleSide.Enemy),
                PlayerDamage = playerDamage,
                PlayerHealing = playerHealing,
                PlayerDamageTaken = playerDamageTaken,
                ControlApplications = controlled,
                AuditCharacterActions = auditCharacterActions,
                AuditCharacterDamage = auditCharacterDamage,
                AuditCharacterHealing = auditCharacterHealing,
                AuditCharacterDamageTaken = auditCharacterDamageTaken,
                DamageContribution = Ratio(auditCharacterDamage, playerDamage),
                HealingContribution = Ratio(auditCharacterHealing, playerHealing),
                DamageTakenShare = Ratio(auditCharacterDamageTaken, playerDamageTaken),
                Team = JoinModelIds(team),
                EnemyTeam = JoinModelIds(setup.Enemies),
                InscriptionQuality = ResolveInscriptionQuality(level),
                UnlockedInscriptionSlots = CharacterSkillService.GetUnlockedInscriptionSlots(level),
            };
        }

        private static bool IsControlEffect(SkillEffectRecord effect)
        {
            return effect.EffectType == "Stun"
                || effect.EffectType == "SkillBlock"
                || effect.EffectType == "HealBlock"
                || effect.EffectType == "Glancing";
        }

        private static float Ratio(int value, int total)
        {
            return total <= 0 ? 0f : value / (float)total;
        }

        private static int CountAlive(BattleResult battle, BattleSide side)
        {
            var count = 0;
            foreach (var unit in battle.FinalUnits)
            {
                if (unit.Side == side && unit.CurrentHp > 0)
                {
                    count++;
                }
            }

            return count;
        }

        private static string JoinModelIds(List<CharacterInstance> characters)
        {
            var builder = new StringBuilder();
            foreach (var character in characters)
            {
                if (builder.Length > 0)
                {
                    builder.Append('|');
                }

                builder.Append(character.ModelId);
            }

            return builder.ToString();
        }

        private static void WriteCsv(string path, List<AuditRow> rows)
        {
            var builder = new StringBuilder();
            builder.AppendLine("character_id,level,stage,substage,encounter_type,seed,status,rounds,player_alive,enemy_alive,player_damage,player_healing,player_damage_taken,control_applications,audit_character_actions,audit_character_damage,audit_character_healing,audit_character_damage_taken,damage_contribution,healing_contribution,damage_taken_share,unlocked_inscription_slots,inscription_quality,team,enemy_team");
            foreach (var row in rows)
            {
                builder.Append(row.CharacterId).Append(',')
                    .Append(row.Level).Append(',')
                    .Append(row.Stage).Append(',')
                    .Append(row.SubStage).Append(',')
                    .Append(row.EncounterType).Append(',')
                    .Append(row.Seed).Append(',')
                    .Append(row.Status).Append(',')
                    .Append(row.Rounds).Append(',')
                    .Append(row.PlayerAlive).Append(',')
                    .Append(row.EnemyAlive).Append(',')
                    .Append(row.PlayerDamage).Append(',')
                    .Append(row.PlayerHealing).Append(',')
                    .Append(row.PlayerDamageTaken).Append(',')
                    .Append(row.ControlApplications).Append(',')
                    .Append(row.AuditCharacterActions).Append(',')
                    .Append(row.AuditCharacterDamage).Append(',')
                    .Append(row.AuditCharacterHealing).Append(',')
                    .Append(row.AuditCharacterDamageTaken).Append(',')
                    .Append(row.DamageContribution.ToString("0.####", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.HealingContribution.ToString("0.####", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.DamageTakenShare.ToString("0.####", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.UnlockedInscriptionSlots).Append(',')
                    .Append(row.InscriptionQuality).Append(',')
                    .Append(Escape(row.Team)).Append(',')
                    .Append(Escape(row.EnemyTeam))
                    .AppendLine();
            }

            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public sealed class AuditOptions
        {
            public bool Quick;
            public bool LegacySuspectsOnly;
            public int CharacterOffset;
            public int MaxCharacters;
            public string OutputPath;
            public int[] Levels;
            public int[] Stages;
            public int[] Seeds;

            public void Normalize()
            {
                if (Levels == null || Levels.Length == 0)
                {
                    Levels = Quick ? QuickAuditLevels : KeyAuditLevels;
                }

                if (Stages == null || Stages.Length == 0)
                {
                    Stages = Quick ? QuickAuditStages : DefaultAuditStages;
                }

                if (Seeds == null || Seeds.Length == 0)
                {
                    Seeds = Quick ? QuickSeeds : DefaultSeeds;
                }
            }
        }

        private sealed class AuditRow
        {
            public string CharacterId;
            public int Level;
            public int Stage;
            public int SubStage;
            public string EncounterType;
            public int Seed;
            public string Status;
            public int Rounds;
            public int PlayerAlive;
            public int EnemyAlive;
            public int PlayerDamage;
            public int PlayerHealing;
            public int PlayerDamageTaken;
            public int ControlApplications;
            public int AuditCharacterActions;
            public int AuditCharacterDamage;
            public int AuditCharacterHealing;
            public int AuditCharacterDamageTaken;
            public float DamageContribution;
            public float HealingContribution;
            public float DamageTakenShare;
            public int UnlockedInscriptionSlots;
            public string InscriptionQuality;
            public string Team;
            public string EnemyTeam;
        }
    }
}
