using System;

namespace Game.Notes
{
    /// <summary>D2. 메모. 메모장 내용을 보관한다.</summary>
    public sealed class NoteBook
    {
        public string Text { get; private set; } = "";

        /// <summary>한 줄이 끝에 더해졌다. 더해진 줄을 넘긴다.</summary>
        public event Action<string> LineAdded;

        /// <summary>한 줄을 끝에 더하고 알린다.</summary>
        public void AppendLine(string line)
        {
            line = line ?? "";
            if (Text.Length > 0 && !Text.EndsWith("\n", StringComparison.Ordinal)) Text += "\n";
            Text += line;
            LineAdded?.Invoke(line);
        }

        /// <summary>플레이어가 직접 고친 내용으로 통째로 바꾼다. 알리지 않는다.</summary>
        public void Replace(string text)
        {
            Text = text ?? "";
        }
    }
}
