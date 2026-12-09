using System;
using UnityEngine;

namespace Game.Desktop.Programs
{
    /// <summary>프로그램이 밝히는 값. 바탕화면과 창이 이것을 보고 아이콘과 창을 만든다.</summary>
    public sealed class ProgramInfo
    {
        public ProgramInfo(string id, string title, string iconId, Vector2 defaultSize, Vector2 defaultPosition,
            bool listed = true, bool work = true)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("식별자가 비어 있다.", nameof(id));
            if (defaultSize.x <= 0f || defaultSize.y <= 0f) throw new ArgumentOutOfRangeException(nameof(defaultSize));

            Id = id;
            Title = title ?? "";
            IconId = string.IsNullOrEmpty(iconId) ? id : iconId;
            DefaultSize = defaultSize;
            DefaultPosition = defaultPosition;
            Listed = listed;
            Work = work;
        }

        /// <summary>식별자. 예: "account", "mail".</summary>
        public string Id { get; }

        public string Title { get; }

        /// <summary>아이콘 그림의 이름. 따로 정하지 않으면 식별자와 같다.</summary>
        public string IconId { get; }

        /// <summary>창의 기본 크기. 800×600 화면 좌표다.</summary>
        public Vector2 DefaultSize { get; }

        /// <summary>창의 기본 위치. 800×600 화면 좌표다.</summary>
        public Vector2 DefaultPosition { get; }

        /// <summary>바탕화면 아이콘과 시작 메뉴에 나오는지. 나오지 않는 프로그램은 게임이 연다.</summary>
        public bool Listed { get; }

        /// <summary>업무용인지. 순찰과 딴짓 감시가 이 값을 본다.</summary>
        public bool Work { get; }
    }
}
