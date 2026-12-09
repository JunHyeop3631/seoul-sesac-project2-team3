using UnityEngine;

namespace Game.Settings
{
    /// <summary>설정값을 PlayerPrefs에 남긴다.</summary>
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);

        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);

        public void Flush() => PlayerPrefs.Save();
    }
}
