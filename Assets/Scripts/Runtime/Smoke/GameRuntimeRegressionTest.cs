using SuperTower.Runtime.Data;
using UnityEngine;

namespace SuperTower.Runtime.Smoke
{
    public sealed class GameRuntimeRegressionTest : MonoBehaviour
    {
        [SerializeField] private GameDataBootstrap bootstrap;
        [SerializeField] private bool runOnStart = true;

        private void Start()
        {
            if (runOnStart)
            {
                Run();
            }
        }

        public RuntimeRegressionResult Run()
        {
            if (bootstrap == null)
            {
                bootstrap = GetComponent<GameDataBootstrap>();
            }

            if (bootstrap == null || bootstrap.Store == null)
            {
                var missing = new RuntimeRegressionResult();
                missing.Fail("RegressionTest 缺少 GameDataBootstrap 或 Store");
                Debug.LogError("RegressionTest 失败：" + missing.Failed[0]);
                return missing;
            }

            var suite = new GameRuntimeRegressionSuite(bootstrap.Store);
            var result = suite.Run();
            if (result.Success)
            {
                Debug.Log("RegressionTest 通过：Passed=" + result.Passed.Count);
            }
            else
            {
                Debug.LogError("RegressionTest 失败：Failed=" + result.Failed.Count);
                foreach (var item in result.Failed)
                {
                    Debug.LogError(item);
                }
            }

            return result;
        }
    }
}
