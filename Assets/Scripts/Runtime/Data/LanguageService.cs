using System;

namespace SuperTower.Runtime.Data
{
    public enum LanguageCode
    {
        ZhCN,
        EnUS
    }

    public sealed class LanguageService
    {
        private readonly GameDataStore store;
        private readonly LanguageCode defaultLanguage;

        public LanguageService(GameDataStore store, LanguageCode defaultLanguage = LanguageCode.ZhCN)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.defaultLanguage = defaultLanguage;
        }

        public string Get(string textId, params object[] args)
        {
            return Get(textId, defaultLanguage, args);
        }

        public string Get(string textId, LanguageCode language, params object[] args)
        {
            if (string.IsNullOrWhiteSpace(textId))
            {
                throw new InvalidOperationException("Missing language text id.");
            }

            if (!store.LanguageTextById.TryGetValue(textId, out var record))
            {
                throw new InvalidOperationException("Missing language text: " + textId);
            }

            var text = SelectText(record, language);
            if (string.IsNullOrEmpty(text))
            {
                throw new InvalidOperationException("Missing language content: " + textId + " " + language);
            }

            return args == null || args.Length == 0 ? text : string.Format(text, args);
        }

        private static string SelectText(LanguageTextRecord record, LanguageCode language)
        {
            switch (language)
            {
                case LanguageCode.EnUS:
                    return record.EnUS;
                case LanguageCode.ZhCN:
                default:
                    return record.ZhCN;
            }
        }
    }
}
