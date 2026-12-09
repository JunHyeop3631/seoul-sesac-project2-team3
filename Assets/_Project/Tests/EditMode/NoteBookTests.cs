using System.Collections.Generic;
using Game.Notes;
using NUnit.Framework;

namespace Game.Tests
{
    public class NoteBookTests
    {
        [Test]
        public void AppendLineJoinsWithNewlineAndNotifies()
        {
            var note = new NoteBook();
            var added = new List<string>();
            note.NoteChanged += added.Add;

            note.AppendLine("- [박영숙] 아들 군 복무");
            note.AppendLine("- [박영숙] 성가대");
            note.AppendLine("");

            Assert.AreEqual("- [박영숙] 아들 군 복무\n- [박영숙] 성가대", note.Text);
            CollectionAssert.AreEqual(new[] { "- [박영숙] 아들 군 복무", "- [박영숙] 성가대" }, added);
        }

        [Test]
        public void ReplaceChangesTextWithoutNotifying()
        {
            var note = new NoteBook();
            int added = 0;
            note.NoteChanged += _ => added++;

            note.Replace("직접 쓴 메모\n");
            note.AppendLine("다음 줄");
            Assert.AreEqual("직접 쓴 메모\n다음 줄", note.Text);
            Assert.AreEqual(1, added);

            note.Replace(null);
            Assert.AreEqual("", note.Text);
        }
    }
}
