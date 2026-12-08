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
            int added = 0;
            note.LineAdded += _ => added++;
            note.AppendLine("- [박영숙] 아들 군 복무");
            note.AppendLine("- [박영숙] 성가대");
            Assert.AreEqual("- [박영숙] 아들 군 복무\n- [박영숙] 성가대", note.Text);
            Assert.AreEqual(2, added);
        }

        [Test]
        public void ReplaceChangesTextWithoutNotifying()
        {
            var note = new NoteBook();
            int added = 0;
            note.LineAdded += _ => added++;
            note.Replace("직접 쓴 메모\n");
            note.AppendLine("다음 줄");
            Assert.AreEqual("직접 쓴 메모\n다음 줄", note.Text);
            Assert.AreEqual(1, added);
            note.Replace(null);
            Assert.AreEqual("", note.Text);
        }
    }
}
