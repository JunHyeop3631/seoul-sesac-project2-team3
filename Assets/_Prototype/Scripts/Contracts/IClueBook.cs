using System;

namespace Game.Prototype
{
    // 찾은 단서와 메모장 내용.
    public interface IClueBook
    {
        string NoteText { get; }
        event Action<string, string> ClueAdded; // personaId, clueId
        event Action NoteChanged;
        bool Knows(string clueId);
        bool AddClue(Persona p, Clue c);
        void AddNote(string line);
        void SetNote(string text);
    }
}
