using System;
using System.Collections.Generic;

namespace Game.Records
{
    /// <summary>A8 "엔딩 조건" 묶음.</summary>
    public sealed class EndingRecord
    {
        /// <summary>할당량의 120% 이상을 채운 날 수.</summary>
        public int OverachievedDays { get; set; }

        /// <summary>찾은 휴지통 파일 이름.</summary>
        public HashSet<string> TrashFilesFound { get; } = new HashSet<string>();

        /// <summary>압축 파일을 풀었는지.</summary>
        public bool ZipOpened { get; set; }

        /// <summary>증거 파일 id(`call_{인물}`, `acct_{일}`, `watch_{일}`).</summary>
        public HashSet<string> Evidence { get; } = new HashSet<string>();

        /// <summary>순찰 적발 횟수.</summary>
        public int PatrolCaught { get; set; }

        /// <summary>후일담용 피해자 기록. 입금 순서대로 쌓인다.</summary>
        public List<VictimRecord> Victims { get; } = new List<VictimRecord>();

        /// <summary>읽은 메일 id.</summary>
        public HashSet<string> ReadMails { get; } = new HashSet<string>();

        /// <summary>id가 이 접두어로 시작하는 증거의 수. 예: "call_".</summary>
        public int CountEvidence(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return Evidence.Count;
            int n = 0;
            foreach (var id in Evidence)
                if (id.StartsWith(prefix, StringComparison.Ordinal)) n++;
            return n;
        }

        public void Reset()
        {
            OverachievedDays = 0;
            TrashFilesFound.Clear();
            ZipOpened = false;
            Evidence.Clear();
            PatrolCaught = 0;
            Victims.Clear();
            ReadMails.Clear();
        }
    }
}
