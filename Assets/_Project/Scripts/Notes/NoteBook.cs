using System;

namespace Game.Notes
{
    /// <summary>D2 메모. 메모장 내용을 보관한다. 화면(F10)과 단서 수집(D1)이 이것을 쓴다.</summary>
    public sealed class NoteBook
    {
        public string Text { get; private set; } = "";

        /// <summary>한 줄이 더해졌다. 값은 더해진 줄이다. 통째로 바꿀 때는 나가지 않는다.</summary>
        public event Action<string> NoteChanged;

        /// <summary>끝에 한 줄을 더한다. 빈 줄은 더하지 않는다.</summary>
        public void AppendLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return;

            bool needsBreak = Text.Length > 0 && !Text.EndsWith("\n", StringComparison.Ordinal);
            Text = needsBreak ? Text + "\n" + line : Text + line;
            NoteChanged?.Invoke(line);
        }

        /// <summary>플레이어가 직접 고친 내용으로 통째로 바꾼다.</summary>
        public void Replace(string text)
        {
            Text = text ?? "";
        }
    }
}
