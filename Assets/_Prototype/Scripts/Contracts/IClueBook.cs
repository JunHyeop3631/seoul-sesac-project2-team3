using System;

namespace Game.Prototype
{
    // 찾은 단서와 메모장 내용.
    public interface IClueBook
    {
        string NoteText { get; }
        event Action<string, string> ClueAdded; // personaId, clueId
        event Action NoteChanged;
        event Action<string> Searched;   // 첫 안내(메인 6-11)가 듣는다
        bool Knows(string clueId);
        bool AddClue(Persona p, Clue c);
        void AddNote(string line);
        void SetNote(string text);
        void ReportSearch(string query);
    }
}
