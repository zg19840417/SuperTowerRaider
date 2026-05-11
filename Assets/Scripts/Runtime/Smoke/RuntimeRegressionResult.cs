using System;
using System.Collections.Generic;

namespace SuperTower.Runtime.Smoke
{
    [Serializable]
    public sealed class RuntimeRegressionResult
    {
        public bool Success = true;
        public List<string> Passed = new List<string>();
        public List<string> Failed = new List<string>();

        public void Pass(string message)
        {
            Passed.Add(message);
        }

        public void Fail(string message)
        {
            Success = false;
            Failed.Add(message);
        }
    }
}
