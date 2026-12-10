using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 메모장: SNS에서 옮긴 단서가 쌓이고, 직접 적을 수도 있다.
    public class NotepadApp : ProtoApp
    {
        public override string Id => "notepad";
        public override string Title => "메모장";
        public override string IconKey => "notepad";
        public override Vector2 DefaultSize => new Vector2(318, 250);
        public override Vector2 DefaultPosition => new Vector2(470, 300);

        TMP_InputField field;

        public override void Build(RectTransform body)
        {
            string[] menu = { "파일(F)", "편집(E)", "검색(S)", "도움말(H)" };
            float x = 4;
            foreach (var m in menu)
            {
                var t = Win98.Label(body, m);
                t.rectTransform.TL(x, 2, 60, 14);
                x += 58;
            }
            field = Win98.Input(body, "", true);
            field.GetComponent<RectTransform>().Fill(0, 20, 0, 0);
            field.text = ProtoGame.I.Context.Clues.NoteText;
            field.onValueChanged.AddListener(v => ProtoGame.I.Context.Clues.SetNote(v));
            ProtoGame.I.Context.Clues.NoteChanged += OnNote;
        }

        void OnNote()
        {
            field.SetTextWithoutNotify(ProtoGame.I.Context.Clues.NoteText);
            field.MoveTextEnd(false);
            RequestAttention();
        }

        public override void Dispose()
        {
            if (ProtoGame.I != null) ProtoGame.I.Context.Clues.NoteChanged -= OnNote;
        }
    }
}
