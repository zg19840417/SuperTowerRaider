using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Data;
using UnityEngine;

namespace SuperTower.Runtime.Smoke
{
    public sealed class GameRuntimeSmokeTest : MonoBehaviour
    {
        [SerializeField] private GameDataBootstrap bootstrap;
        [SerializeField] private bool runOnStart = true;
        [SerializeField] private int monsterBattles = 1;

        private void Start()
        {
            if (runOnStart)
            {
                Run();
            }
        }

        public void Run()
        {
            if (bootstrap == null)
            {
                bootstrap = GetComponent<GameDataBootstrap>();
            }

            if (bootstrap == null || bootstrap.Runtime == null)
            {
                Debug.LogError("SmokeTest 缺少 GameDataBootstrap 或 Runtime");
                return;
            }

            var runtime = bootstrap.Runtime;
            runtime.StartNewGame();
            Debug.Log("SmokeTest 新游戏：小人数量=" + runtime.State.Characters.Count + " 金币=" + runtime.State.Gold);

            var count = Mathf.Max(1, monsterBattles);
            for (var i = 0; i < count; i++)
            {
                var run = runtime.RunMonsterBattle();
                Debug.Log("SmokeTest 小怪战：" + run.Battle.Status + " 回合=" + run.Battle.Rounds + " 进度=" + runtime.State.StageProgress);
                if (run.Battle.Status != BattleResultStatus.PlayerWin)
                {
                    break;
                }
            }

            if (runtime.CanChallengeBoss())
            {
                var boss = runtime.RunBossBattle();
                Debug.Log("SmokeTest BOSS战：" + boss.Battle.Status + " 当前层=" + runtime.State.CurrentStage);
            }

            var save = runtime.SaveGame();
            Debug.Log("SmokeTest 保存：" + save.Success + " 路径=" + save.Path);
        }
    }
}
