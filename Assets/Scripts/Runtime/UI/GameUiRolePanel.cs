using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildRolePanel(RectTransform parent)
        {
            var characters = new List<CharacterInstance>(runtime.State.Characters);
            characters.Sort(CompareRolePanelCharacters);

            var selected = ResolveSelectedRoleCharacter(characters);
            var splitRoot = CreateUiSurfacePanel(parent, "RoleSplitRoot", RoleNotebookBoardColor());
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var detailModule = CreateContainer(splitRoot, "RoleDetailModule");
            detailModule.anchorMin = new Vector2(0f, 0.5f);
            detailModule.anchorMax = new Vector2(1f, 1f);
            detailModule.offsetMin = new Vector2(0f, 4f);
            detailModule.offsetMax = Vector2.zero;

            var bagModule = CreateContainer(splitRoot, "RoleBagModule");
            bagModule.anchorMin = Vector2.zero;
            bagModule.anchorMax = new Vector2(1f, 0.5f);
            bagModule.offsetMin = Vector2.zero;
            bagModule.offsetMax = new Vector2(0f, -4f);

            BuildRoleSelectedPanel(detailModule, selected);
            BuildRoleBagModule(bagModule, characters, selected);
        }

        private void BuildRoleBagModule(RectTransform parent, List<CharacterInstance> characters, CharacterInstance selected)
        {
            var panel = CreateUiSurfacePanel(parent, "RoleBagPanel", RoleNotebookBoardColor());
            Stretch(panel);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var list = CreateCharacterRosterGrid(panel, "RoleCharacterList");
            AttachRoleRosterScrollKeeper(list);
            foreach (var character in characters)
            {
                BuildRoleCharacterCard(list, character, selected != null && character.InstanceId == selected.InstanceId);
            }
        }

        private void AttachRoleRosterScrollKeeper(RectTransform content)
        {
            roleRosterScrollRect = content == null ? null : content.GetComponentInParent<ScrollRect>();
            if (roleRosterScrollRect == null)
            {
                return;
            }

            roleRosterScrollRect.verticalNormalizedPosition = roleRosterScrollPosition;
            roleRosterScrollRect.onValueChanged.AddListener(delegate(Vector2 value)
            {
                roleRosterScrollPosition = Mathf.Clamp01(value.y);
            });
            StartCoroutine(RestoreRoleRosterScrollNextFrame(roleRosterScrollRect, roleRosterScrollPosition));
        }

        private IEnumerator RestoreRoleRosterScrollNextFrame(ScrollRect scrollRect, float position)
        {
            yield return null;
            if (scrollRect == null)
            {
                yield break;
            }

            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = Mathf.Clamp01(position);
        }
    }
}
