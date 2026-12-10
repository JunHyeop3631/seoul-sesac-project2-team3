using System;
using System.Collections.Generic;

namespace Game.Prototype
{
    // 찾은 단서와 메모장 내용.
    public class ClueBook : IClueBook
    {
        readonly HashSet<string> clues = new HashSet<string>();

        public string NoteText { get; private set; }
        public event Action<string, string> ClueAdded; // personaId, clueId
        public event Action NoteChanged;

        public ClueBook(string noteText)
        {
            NoteText = noteText;
        }

        public bool Knows(string clueId) => clues.Contains(clueId);

        public bool AddClue(Persona p, Clue c)
        {
            if (c == null || !clues.Add(c.id)) return false;
            AddNote($"- [{p.name}] {c.note}");
            ClueAdded?.Invoke(p.id, c.id);
            return true;
        }

        public void AddNote(string line)
        {
            if (NoteText.Length > 0 && !NoteText.EndsWith("\n")) NoteText += "\n";
            NoteText += line;
            NoteChanged?.Invoke();
        }

        // 메모장에서 직접 고친 내용
        public void SetNote(string text)
        {
            NoteText = text ?? "";
        }
    }
}
