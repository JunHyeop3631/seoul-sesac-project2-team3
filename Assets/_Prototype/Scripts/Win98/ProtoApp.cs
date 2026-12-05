using UnityEngine;

namespace Game.Prototype
{
    // 모니터 속 프로그램 하나. 창이 닫혀도 객체는 남아서 이벤트를 계속 받는다.
    public abstract class ProtoApp
    {
        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string IconKey { get; }
        public virtual Vector2 DefaultSize => new Vector2(360, 260);
        public virtual Vector2 DefaultPosition => new Vector2(110, 30);
        public virtual bool Listed => true;   // 바탕화면 아이콘과 시작 메뉴에 보일지(근무 종료 창처럼 게임이 여는 창은 false)

        public Win98Window Window;
        public Win98Desktop Desktop;

        // 작업 표시줄 버튼을 깜빡이게 한다(메신저 새 메시지 등).
        public bool Attention;

        public abstract void Build(RectTransform body);
        public virtual void OnOpened() { }
        public virtual void OnClosed() { }
        public virtual void Tick() { }
        public virtual void Dispose() { }

        protected void RequestAttention()
        {
            if (Window == null || Desktop == null) return;
            if (!Window.Visible || Desktop.Focused != Window) Attention = true;
        }
    }
}
