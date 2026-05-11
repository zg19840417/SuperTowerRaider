using UnityEngine;

namespace SuperTower.Runtime.Data
{
    public sealed class GameDataBootstrap : MonoBehaviour
    {
        [SerializeField] private bool loadFromResources = true;
        [SerializeField] private string resourcesRoot = "GameData/MVP";
        [SerializeField] private GameDataJsonFiles jsonFiles;

        public GameDataStore Store { get; private set; }
        public LanguageService Language { get; private set; }
        public GameRuntimeFacade Runtime { get; private set; }

        private void Awake()
        {
            var files = loadFromResources ? ResourcesGameDataLoader.Load(resourcesRoot) : jsonFiles;
            Store = GameDataStore.Load(files);
            Language = new LanguageService(Store);
            Runtime = new GameRuntimeFacade(Store);
        }
    }
}
