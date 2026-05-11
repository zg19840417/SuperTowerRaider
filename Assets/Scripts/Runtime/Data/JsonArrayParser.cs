using System;
using UnityEngine;

namespace SuperTower.Runtime.Data
{
    public static class JsonArrayParser
    {
        [Serializable]
        private sealed class ArrayWrapper<T>
        {
            public T[] Items;
        }

        public static T[] FromJsonArray<T>(TextAsset asset)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            return FromJsonArray<T>(asset.text);
        }

        public static T[] FromJsonArray<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Array.Empty<T>();
            }

            var wrapper = JsonUtility.FromJson<ArrayWrapper<T>>("{\"Items\":" + json + "}");
            return wrapper.Items ?? Array.Empty<T>();
        }
    }
}
