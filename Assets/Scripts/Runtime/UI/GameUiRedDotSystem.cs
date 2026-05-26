using System;
using SuperTower.Runtime.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const string RedDotRuleCharacterEquipmentSlotUpgradeAvailable = "reddot_character_equipment_slot_upgrade_available";

        private void AddRedDotIfActive(RectTransform parent, string ruleId, CharacterInstance character, int slotIndex)
        {
            if (!ShouldShowRedDot(ruleId, character, slotIndex))
            {
                return;
            }

            AddSmallRedDot(parent);
        }

        private void AddCharacterEquipmentRedDotIfActive(RectTransform parent, CharacterInstance character)
        {
            if (!ShouldShowCharacterEquipmentUpgradeRedDot(character))
            {
                return;
            }

            AddSmallRedDot(parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f));
        }

        private bool ShouldShowCurrentTowerTeamEquipmentRedDot()
        {
            if (runtime == null
                || runtime.State == null
                || runtime.State.Characters == null)
            {
                return false;
            }

            foreach (var character in runtime.State.Characters)
            {
                if (character == null || character.TeamSlot <= 0)
                {
                    continue;
                }

                if (ShouldShowCharacterEquipmentUpgradeRedDot(character))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ShouldShowCharacterEquipmentUpgradeRedDot(CharacterInstance character)
        {
            return IsRedDotRuleEnabled(RedDotRuleCharacterEquipmentSlotUpgradeAvailable)
                && character != null
                && character.Level > 1
                && string.IsNullOrWhiteSpace(character.EnemyType)
                && CanAutoEquipAnyInscription(character);
        }

        private bool ShouldShowRedDot(string ruleId, CharacterInstance character, int slotIndex)
        {
            if (!IsRedDotRuleEnabled(ruleId))
            {
                return false;
            }

            switch (ruleId)
            {
                case RedDotRuleCharacterEquipmentSlotUpgradeAvailable:
                    return ShouldShowEquipmentSlotUpgradeRedDot(character, slotIndex);
                default:
                    return false;
            }
        }

        private bool IsRedDotRuleEnabled(string ruleId)
        {
            return runtime != null
                && runtime.Store != null
                && runtime.Store.RedDotRuleById != null
                && !string.IsNullOrWhiteSpace(ruleId)
                && runtime.Store.RedDotRuleById.TryGetValue(ruleId, out var rule)
                && rule.Enabled;
        }

        private bool ShouldShowEquipmentSlotUpgradeRedDot(CharacterInstance character, int slotIndex)
        {
            if (character == null
                || character.Level <= 1
                || slotIndex < 1
                || slotIndex > 6
                || !string.IsNullOrWhiteSpace(character.EnemyType))
            {
                return false;
            }

            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);
            var slot = FindInscriptionSlot(character, slotIndex);
            if (slot == null || !slot.Unlocked)
            {
                return false;
            }

            slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
            return FindBetterAutoEquipInscription(character, slot) != null;
        }

        private void AddSmallRedDot(RectTransform parent)
        {
            AddSmallRedDot(parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f));
        }

        private void AddSmallRedDot(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition)
        {
            if (parent == null)
            {
                return;
            }

            var dot = CreatePanel(parent, "RedDot", new Color(0.96f, 0.08f, 0.06f, 1f));
            dot.anchorMin = anchorMin;
            dot.anchorMax = anchorMax;
            dot.pivot = new Vector2(0.5f, 0.5f);
            dot.sizeDelta = new Vector2(18f, 18f);
            dot.anchoredPosition = anchoredPosition;
            dot.SetAsLastSibling();

            var image = dot.GetComponent<Image>();
            image.sprite = GameUiSpriteFactory.CreateCircleSprite(
                new Color(0.96f, 0.08f, 0.06f, 1f),
                new Color(1f, 0.86f, 0.40f, 1f));
            image.raycastTarget = false;

            var layout = dot.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }
    }
}
