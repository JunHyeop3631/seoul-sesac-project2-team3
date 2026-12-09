using System;
using UnityEngine;

namespace Game.Desktop.Programs
{
    // F5 프로그램 규약. 모니터 속 프로그램이 갖춰야 할 모양을 정한다.
    // 모든 프로그램이 IProgram을 따른다. 나머지는 필요한 프로그램만 따른다.
    //   열림·닫힘 때 할 일이 있으면 IProgramOpenClose
    //   매 프레임 할 일이 있으면 IProgramTick
    //   열리는 조건을 스스로 정하면 IProgramUnlock
    //   정리할 것이 있으면 IDisposable

    /// <summary>프로그램 하나.</summary>
    public interface IProgram
    {
        ProgramInfo Info { get; }

        /// <summary>화면을 만든다. 프로그램마다 한 번 불린다.</summary>
        void Build(IProgramHost host);
    }

    /// <summary>프로그램이 자기 창에 대해 쓸 수 있는 것.</summary>
    public interface IProgramHost
    {
        /// <summary>창의 본문. 프로그램은 이 아래에 화면을 만든다.</summary>
        RectTransform Body { get; }

        /// <summary>주의를 요청한다. 창이 가려져 있으면 작업 표시줄 버튼이 깜빡인다.</summary>
        void RequestAttention();
    }

    public interface IProgramOpenClose
    {
        void OnOpened();
        void OnClosed();
    }

    public interface IProgramTick
    {
        /// <summary>창이 닫혀 있어도 불린다.</summary>
        void Tick(float deltaSeconds);
    }

    /// <summary>열리는 조건을 스스로 정하는 프로그램(새 폴더, 감시 로그).</summary>
    public interface IProgramUnlock
    {
        bool Unlocked { get; }
    }

    public static class ProgramRules
    {
        /// <summary>
        /// 지금 열렸는지. 조건을 스스로 정하는 프로그램은 그 값을 따른다.
        /// 목록에 나오지 않는 프로그램은 늘 열려 있다. 나머지는 날짜에 따라 열린다.
        /// </summary>
        /// <param name="unlockedByDay">식별자를 받아 오늘까지 열렸는지 준다. 바탕화면이 넣어 준다.</param>
        public static bool IsUnlocked(IProgram program, Func<string, bool> unlockedByDay)
        {
            if (program == null) throw new ArgumentNullException(nameof(program));
            if (unlockedByDay == null) throw new ArgumentNullException(nameof(unlockedByDay));

            if (program is IProgramUnlock own) return own.Unlocked;
            if (!program.Info.Listed) return true;
            return unlockedByDay(program.Info.Id);
        }
    }
}
