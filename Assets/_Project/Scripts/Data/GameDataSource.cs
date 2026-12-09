using System;
using UnityEngine;

namespace Game.Data
{
    public interface IGameDataSource
    {
        GameData Load();
    }

    /// <summary>게임 데이터 JSON을 읽는다.</summary>
    public static class GameDataJson
    {
        public static GameData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("게임 데이터가 비어 있다.", nameof(json));
            return JsonUtility.FromJson<GameData>(json) ?? throw new ArgumentException("게임 데이터를 읽지 못했다.", nameof(json));
        }
    }

    /// <summary>Resources 폴더의 파일 하나에서 게임 데이터를 읽는다.</summary>
    public sealed class ResourcesGameDataSource : IGameDataSource
    {
        /// <summary>Resources 아래 경로. 확장자는 적지 않는다.</summary>
        public const string DefaultPath = "Game/game_data";

        readonly string resourcePath;

        public ResourcesGameDataSource(string resourcePath = DefaultPath)
        {
            this.resourcePath = resourcePath ?? throw new ArgumentNullException(nameof(resourcePath));
        }

        public GameData Load()
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) throw new InvalidOperationException("게임 데이터 파일이 없다: Resources/" + resourcePath);
            return GameDataJson.Parse(asset.text);
        }
    }
}
