using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Prototype.Voice
{
    public enum VoiceMode { Mock, A }

    // API 키와 AI 설정.
    // 키는 레포 밖 %USERPROFILE%\.config\sogang2\keys.env 에서만 읽는다. 레포나 빌드에 절대 넣지 않는다.
    // 모델, 목소리, 인물 시트는 Resources/Proto/ai_config.json.
    public static class AiSettings
    {
        static Dictionary<string, string> keys;
        static Dictionary<string, object> config;

        public static string KeysPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "sogang2", "keys.env");

        // 빌드한 exe 에서는 exe 와 같은 폴더의 keys.env 도 읽는다. 이 파일은 실행하는 사람이 직접 만든다.
        public static string LocalKeysPath =>
            Application.isEditor ? null : Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", "keys.env");

        public static string KeysHint => LocalKeysPath ?? KeysPath;

        static void Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (!File.Exists(path)) return;
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var v = line.Substring(eq + 1).Trim().Trim('"');
                    if (v.Length > 0) keys[line.Substring(0, eq).Trim()] = v;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Voice] keys.env 읽기 실패: " + e.Message); }
        }

        public static string Key(string name)
        {
            if (keys == null)
            {
                keys = new Dictionary<string, string>();
                Load(KeysPath);
                Load(LocalKeysPath);
            }
            return keys.TryGetValue(name, out var k) ? k : null;
        }

        public static bool HasKeys(VoiceMode m) => MissingKeys(m).Length == 0;

        public static string MissingKeys(VoiceMode m)
        {
            if (m != VoiceMode.A) return "";
            var miss = new List<string>();
            if (Key("ANTHROPIC_API_KEY") == null) miss.Add("ANTHROPIC_API_KEY");
            if (Key("ELEVENLABS_API_KEY") == null) miss.Add("ELEVENLABS_API_KEY");
            return string.Join(", ", miss);
        }

        public static Dictionary<string, object> Config
        {
            get
            {
                if (config == null)
                {
                    var asset = Resources.Load<TextAsset>("Proto/ai_config");
                    config = asset != null ? MiniJson.Obj(asset.text) : new Dictionary<string, object>();
                }
                return config;
            }
        }

        public static string Str(string key, string fallback)
        {
            return Config.TryGetValue(key, out var v) && v is string s && s.Length > 0 ? s : fallback;
        }

        public static bool Bool(string key, bool fallback)
        {
            return Config.TryGetValue(key, out var v) && v is bool b ? b : fallback;
        }

        public static float Num(string key, float fallback)
        {
            if (!Config.TryGetValue(key, out var v)) return fallback;
            if (v is long l) return l;
            if (v is double d) return (float)d;
            return fallback;
        }

        public static Dictionary<string, object> PersonaConfig(string id)
        {
            if (Config.TryGetValue("personas", out var list) && list is List<object> l)
                foreach (var o in l)
                    if (MiniJson.S(o, "id") == id) return (Dictionary<string, object>)o;
            return new Dictionary<string, object>();
        }

        // 인물마다 정해 둔 ElevenLabs 목소리
        public static string VoiceId(string personaId) => MiniJson.S(PersonaConfig(personaId), "voice");

        public static string ModeLabel(VoiceMode m) => m == VoiceMode.A ? "A Claude" : "가짜";

        public static VoiceMode DefaultMode
        {
            get
            {
                return Str("mode", "A") == "Mock" ? VoiceMode.Mock : VoiceMode.A;
            }
        }
    }
}
