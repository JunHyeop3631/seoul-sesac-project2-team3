using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Ai.Settings.Unity
{
    /// <summary>C6. 지금 실행 환경에 맞는 keys.env 후보 경로. 에디터에서는 실행 파일 옆을 보지 않는다.</summary>
    public static class UnityKeyPaths
    {
        public static IReadOnlyList<string> Candidates()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string exeDir = Application.isEditor ? null : Path.GetDirectoryName(Application.dataPath);
            return AiKeyLoader.CandidatePaths(profile, exeDir);
        }
    }
}
