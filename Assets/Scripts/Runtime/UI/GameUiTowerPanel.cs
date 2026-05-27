using SuperTower.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildTowerPanel(RectTransform parent)
        {
            var stage = runtime.GetCurrentAutoTowerStage();
            var splitRoot = CreateUiSurfacePanel(parent, "TowerSplitRoot", PanelColor);
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var battleArea = CreateContainer(splitRoot, "TowerBattleHalf");
            battleArea.anchorMin = new Vector2(0f, 0.5f);
            battleArea.anchorMax = new Vector2(1f, 1f);
            battleArea.offsetMin = new Vector2(0f, 1f);
            battleArea.offsetMax = Vector2.zero;

            var bottomArea = CreateContainer(splitRoot, "TowerBottomHalf");
            bottomArea.anchorMin = Vector2.zero;
            bottomArea.anchorMax = new Vector2(1f, 0.5f);
            bottomArea.offsetMin = Vector2.zero;
            bottomArea.offsetMax = new Vector2(0f, -1f);

            BuildBattleModule(battleArea, stage);
            BuildTowerBottomModule(bottomArea);
            TryShowEntryStory(stage);
        }

        private void BuildTowerBottomModule(RectTransform parent)
        {
            var module = CreateUiSurfacePanel(parent, "TowerBottomModule", PanelColor);
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);

            battleStatsPanelHost = module;
            if (battleStatsPanelVisible)
            {
                BuildBattleStatsPanel(battleStatsPanelHost);
            }
            else if (!TryBuildBattleCharacterDetailPanel(battleStatsPanelHost) && ShouldShowTowerBottomWorldMap())
            {
                var stage = runtime.GetCurrentAutoTowerStage();
                BuildWorldMapModule(battleStatsPanelHost, stage);
            }

            AddMainSectionFrame(module);
        }

        internal bool ShouldShowTowerBottomWorldMap()
        {
            return EnableMainWorldMap
                && towerBottomDefaultContent == TowerBottomDefaultContent.WorldMap;
        }
    }
}
