using System;

namespace Game.Settings
{
    public enum SubtitleSize { Small, Normal, Large }

    public enum InputMode { Voice, Typing }

    /// <summary>설정값을 컴퓨터에 남기는 곳. 값은 정수 하나씩 이름으로 넣고 꺼낸다.</summary>
    public interface ISettingsStore
    {
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        void Flush();
    }

    /// <summary>
    /// A22 설정값. 값을 보관하고 범위를 지킨다. 값을 쓰는 쪽(소리, 자막, 시점)이 읽어 간다.
    /// 값을 고르게 하는 설정 화면은 여기에 없다.
    /// </summary>
    public sealed class GameSettings
    {
        public const int Step = 10;
        public const int MaxVolume = 100;
        public const int MaxSensitivity = 200;

        int masterVolume = 100;
        int voiceVolume = 100;
        int officeVolume = 100;
        int mouseSensitivity = 100;
        int workHoursIndex;

        /// <param name="fullscreenNow">화면 줄의 기본값은 "지금 상태"라서 만들 때 넣어 준다.</param>
        public GameSettings(bool fullscreenNow = true)
        {
            Fullscreen = fullscreenNow;
        }

        /// <summary>전체 볼륨. 0~100, 10 단위.</summary>
        public int MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Snap(value, MaxVolume);
        }

        /// <summary>상대 목소리. 0~100, 10 단위. 통화 음성 재생(C5)에 넣어 준다.</summary>
        public int VoiceVolume
        {
            get => voiceVolume;
            set => voiceVolume = Snap(value, MaxVolume);
        }

        /// <summary>사무실 소리. 0~100, 10 단위.</summary>
        public int OfficeVolume
        {
            get => officeVolume;
            set => officeVolume = Snap(value, MaxVolume);
        }

        public bool Subtitles { get; set; } = true;

        public SubtitleSize SubtitleSize { get; set; } = SubtitleSize.Normal;

        public InputMode InputMode { get; set; } = InputMode.Voice;

        /// <summary>마우스 감도. 0~200, 10 단위.</summary>
        public int MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Snap(value, MaxSensitivity);
        }

        public bool Fullscreen { get; set; }

        /// <summary>
        /// 근무 시간 선택지의 순번(0부터). 0이 기본값이다. 선택지와 속도는 게임 데이터(H1)에 있다.
        /// 순번을 시계 속도(A1)로 바꿔 넣는 일은 게임을 시작하는 곳이 한다.
        /// </summary>
        public int WorkHoursIndex
        {
            get => workHoursIndex;
            set => workHoursIndex = Math.Max(0, value);
        }

        public float MasterVolume01 => masterVolume / 100f;
        public float VoiceVolume01 => voiceVolume / 100f;
        public float OfficeVolume01 => officeVolume / 100f;
        public float MouseSensitivityScale => mouseSensitivity / 100f;

        /// <summary>자막 글자 크기(px). 작게 26, 보통 34, 크게 44.</summary>
        public int SubtitlePixels
        {
            get
            {
                switch (SubtitleSize)
                {
                    case SubtitleSize.Small: return 26;
                    case SubtitleSize.Large: return 44;
                    default: return 34;
                }
            }
        }

        /// <summary>남겨 둔 값을 읽는다. 없는 값과 범위를 벗어난 값은 지금 값을 그대로 둔다.</summary>
        public void Load(ISettingsStore store)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));

            MasterVolume = store.GetInt(Keys.MasterVolume, masterVolume);
            VoiceVolume = store.GetInt(Keys.VoiceVolume, voiceVolume);
            OfficeVolume = store.GetInt(Keys.OfficeVolume, officeVolume);
            Subtitles = store.GetInt(Keys.Subtitles, Subtitles ? 1 : 0) != 0;
            SubtitleSize = ReadEnum(store, Keys.SubtitleSize, SubtitleSize);
            InputMode = ReadEnum(store, Keys.InputMode, InputMode);
            MouseSensitivity = store.GetInt(Keys.MouseSensitivity, mouseSensitivity);
            Fullscreen = store.GetInt(Keys.Fullscreen, Fullscreen ? 1 : 0) != 0;
            int hours = store.GetInt(Keys.WorkHours, workHoursIndex);
            if (hours >= 0) workHoursIndex = hours;
        }

        /// <summary>지금 값을 남긴다. 값을 바꿀 때마다 부르면 다음 실행에도 유지된다.</summary>
        public void Save(ISettingsStore store)
        {
            if (store == null) throw new ArgumentNullException(nameof(store));

            store.SetInt(Keys.MasterVolume, masterVolume);
            store.SetInt(Keys.VoiceVolume, voiceVolume);
            store.SetInt(Keys.OfficeVolume, officeVolume);
            store.SetInt(Keys.Subtitles, Subtitles ? 1 : 0);
            store.SetInt(Keys.SubtitleSize, (int)SubtitleSize);
            store.SetInt(Keys.InputMode, (int)InputMode);
            store.SetInt(Keys.MouseSensitivity, mouseSensitivity);
            store.SetInt(Keys.Fullscreen, Fullscreen ? 1 : 0);
            store.SetInt(Keys.WorkHours, workHoursIndex);
            store.Flush();
        }

        static int Snap(int value, int max)
        {
            int clamped = Math.Clamp(value, 0, max);
            return (clamped + Step / 2) / Step * Step;
        }

        static T ReadEnum<T>(ISettingsStore store, string key, T current) where T : struct, Enum
        {
            int raw = store.GetInt(key, Convert.ToInt32(current));
            return Enum.IsDefined(typeof(T), raw) ? (T)Enum.ToObject(typeof(T), raw) : current;
        }

        static class Keys
        {
            public const string MasterVolume = "settings.masterVolume";
            public const string VoiceVolume = "settings.voiceVolume";
            public const string OfficeVolume = "settings.officeVolume";
            public const string Subtitles = "settings.subtitles";
            public const string SubtitleSize = "settings.subtitleSize";
            public const string InputMode = "settings.inputMode";
            public const string MouseSensitivity = "settings.mouseSensitivity";
            public const string Fullscreen = "settings.fullscreen";
            public const string WorkHours = "settings.workHours";
        }
    }
}
