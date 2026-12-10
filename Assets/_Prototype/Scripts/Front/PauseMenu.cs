using System;
using TMPro;
using UnityEngine;

namespace Game.Prototype
{
    // 일시정지(Esc): 근무 시계가 멈추고 메뉴(계속, 설정, 처음 화면으로, 종료)가 뜬다.
    public class PauseMenu
    {
        readonly FrontCanvas canvas;
        readonly IGamePause pause;
        readonly ISceneReloader reloader;
        readonly SettingsPanel settings;
        readonly Action<bool> block;   // 멈춘 동안 근무 시계를 멈춘다
        readonly Action quit;
        GameObject pauseMenu;

        public PauseMenu(FrontCanvas canvas, IGamePause pause, ISceneReloader reloader, SettingsPanel settings, Action<bool> block, Action quit)
        {
            this.canvas = canvas;
            this.pause = pause;
            this.reloader = reloader;
            this.settings = settings;
            this.block = block;
            this.quit = quit;
        }

        public bool Paused { get; private set; }

        public void Set(bool on)
        {
            Paused = on;
            pause.Set(on);
            block(on);
            if (on)
            {
                if (pauseMenu == null)
                {
                    pauseMenu = new GameObject("Pause", typeof(RectTransform));
                    pauseMenu.transform.SetParent(canvas.Root, false);
                    ((RectTransform)pauseMenu.transform).Fill();
                    FrontCanvas.Black(pauseMenu.transform, 0.6f);
                    var body = FrontCanvas.Window(pauseMenu.transform, "일시정지", new Vector2(300, 250));
                    FrontCanvas.Big(body, "계속", () => Set(false), 0);
                    FrontCanvas.Big(body, "설정", settings.Open, 42);
                    FrontCanvas.Big(body, "처음 화면으로", ToTitle, 84);
                    FrontCanvas.Big(body, "종료", quit, 126);
                    var n = Win98.Label(body, "근무 중에는 저장되지 않습니다. 저장은 퇴근 때 자동.", 12, Win98.Hex(0x404040), false, TextAlignmentOptions.Center, true);
                    n.rectTransform.TopBand(166, 34);
                }
                pauseMenu.SetActive(true);
                pauseMenu.transform.SetAsLastSibling();
            }
            else if (pauseMenu != null) pauseMenu.SetActive(false);
            if (!on) settings.Hide();
        }

        void ToTitle()
        {
            Paused = false;
            pause.Set(false);
            DayRecord.Booted = false;
            reloader.Reload();
        }
    }
}
