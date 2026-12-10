using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Prototype
{
    // 18시가 되면 진행 중인 통화를 마저 끝내게 두고, 평가 후 근무 종료 창이나 해고 화면을 띄운다.
    public class DayCycle : MonoBehaviour, IDayClose
    {
        public float evalDelay = 1.5f;
        public float resultDelay = 2.5f;
        public int[] cullDays = { 1 };          // 이 날 퇴근 때 순위표 최하위 한 명을 처분한다
        public string gunshotClip = "Proto/Audio/gunshot";

        bool ended, awaitingNext, gameOver, leaving, playerKilled;
        CanvasGroup overFade;

        void Start()
        {
            AudioListener.volume = ProtoSettings.Master;
            ProtoGame.I.Context.Clock.DayEnded += OnDayEnded;
            ProtoGame.I.Context.Scores.Success += OnSuccess;
            // 전날 처분된 자리는 비워 둔다(의자만 남음)
            foreach (var name in DayRecord.Removed) HideSeat(name);
        }

        void OnDestroy()
        {
            if (ProtoGame.I != null) { ProtoGame.I.Context.Clock.DayEnded -= OnDayEnded; ProtoGame.I.Context.Scores.Success -= OnSuccess; }
        }

        void Update()
        {
            var kb = Keyboard.current;
            // 개발용: 17:58 로 건너뛰기
            if (kb != null && kb.f9Key.wasPressedThisFrame && !ended) ProtoGame.I.Context.Clock.SkipTo(17 * 60 + 58);
            // 개발용: F10 다음 날로 바로(평가 없이), F11 위험도 +20
            if (kb != null && kb.f10Key.wasPressedThisFrame && !leaving && DayRecord.Day < DayRecord.LastDay) { DayRecord.Day++; ReloadScene(); }
            if (kb != null && kb.f11Key.wasPressedThisFrame) ProtoGame.I.Context.Risk.AddRisk(20f, "개발용");

            // 근무 종료 창을 닫아 버려도 다음 날로 넘어갈 길이 남도록 다시 연다
            if (awaitingNext && !leaving && Win98Desktop.I != null)
            {
                var app = Win98Desktop.I.Get<DayEndApp>();
                if (app != null && app.Window != null && !app.Window.IsOpen) Win98Desktop.I.Open(app.Id);
            }

            if (gameOver && !leaving && overFade != null && overFade.alpha >= 0.99f)
            {
                bool any = (kb != null && kb.anyKey.wasPressedThisFrame) ||
                           (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
                if (any)
                {
                    DayRecord.Reset();
                    Reload();
                }
            }
        }

        // 할당량을 넘긴 송금이 들어오면 퇴근 창을 띄운다(통화가 끝난 뒤)
        void OnSuccess(Agent a, long amount)
        {
            var g = ProtoGame.I.Context;
            if (!a.isPlayer || ended || g.Clock.DayOver || g.Scores.Player.amount < g.Scores.Quota) return;
            StartCoroutine(OfferLeave());
        }

        IEnumerator OfferLeave()
        {
            yield return new WaitForSeconds(1.5f);
            var call = CallController.I;
            while (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall)) yield return null;
            if (ended || ProtoGame.I.Context.Clock.DayOver) yield break;
            Win98Desktop.I?.Open<LeaveApp>();
        }

        void OnDayEnded()
        {
            if (ended) return;
            ended = true;
            StartCoroutine(EndRoutine());
        }

        IEnumerator EndRoutine()
        {
            var call = CallController.I;
            if (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall))
            {
                CallEvents.RaiseLine(false, "[18:00 퇴근 시간. 지금 통화는 끝까지 할 수 있음]");
                while (call != null && (call.Phase == CallPhase.Ringing || call.Phase == CallPhase.InCall)) yield return null;
            }
            yield return new WaitForSeconds(evalDelay);

            if (System.Array.IndexOf(cullDays, DayRecord.Day) >= 0)
            {
                yield return CullRoutine();
                if (playerKilled) yield break;
            }

            var g = ProtoGame.I.Context;
            // 대포통장에 남은 돈은 밤사이 지급정지로 묶임(서브 7장)
            LostTonight = MuleAccount.I != null ? MuleAccount.I.FreezeLeftovers() : 0;
            bool met = g.Scores.Player.amount >= g.Scores.Quota;
            DayRecord.LastMet = met;
            if (!met) DayRecord.Warnings++;
            if (g.Scores.Player.amount >= g.Scores.Quota * 12 / 10) DayRecord.OverDays++;   // 충성 엔딩 조건(서브 6장)
            BossScript.I?.DayEnd(met, DayRecord.Warnings);
            if (met && g.Scores.Ranked().IndexOf(g.Scores.Player) < 3) BossScript.I?.PostLine(b => b.perk);   // 상위권 특권(서브 8장)
            ProtoGame.I.Context.Risk.AddRisk(-10f, "하루 끝");
            if (DayEvaluation.CheckGraduation(DayRecord.Total + g.Scores.Player.amount)) BossScript.I?.PostLine(b => b.gradRaise);
            Watch.Log($"퇴근. 실적 {Money.Won(g.Scores.Player.amount)} / {Money.Won(g.Scores.Quota)}");

            yield return new WaitForSeconds(resultDelay);
            if (DayRecord.Warnings >= DayRecord.MaxWarnings)
            {
                Endings.Trigger(Endings.Disposal);
                yield break;
            }
            if (DayRecord.Day >= DayRecord.LastDay)
            {
                // 5일차 퇴근 뒤 마지막 선택(서브 1장)
                BossScript.I?.PostLine(b => b.day5);
                yield return new WaitForSeconds(2f);
                Win98Desktop.I?.Open<ChoiceApp>();
                yield break;
            }
            awaitingNext = true;
            DayRecord.Save(DayRecord.Day + 1, DayRecord.Total + g.Scores.Player.amount);
            Win98Desktop.I?.Open<DayEndApp>();
            // 장비 주문은 퇴근 뒤 실장님 메신저로만(서브 10장)
            if (DayRecord.Day >= 1)
            {
                BossScript.I?.PostLine(b => b.shopOpen);
                Win98Desktop.I?.Open<ShopApp>();
            }
        }

        public static long LostTonight;
        long IDayClose.LostTonight => LostTonight;

        public void NextDay()
        {
            if (leaving) return;
            DayRecord.Day++;
            DayRecord.Total += ProtoGame.I.Context.Scores.Player.amount;
            Reload();
        }

        void Reload()
        {
            leaving = true;
            ReloadScene();
        }

        public static void ReloadScene()
        {
            Pause.Set(false);
            AudioListener.volume = ProtoSettings.Master;
            CallEvents.ResetStatics();
            CallController.PlayerComposing = false;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        // ---- 최하위 처분(기획서 1984 감시 설정: 초반 동료 사망) ----

        IEnumerator CullRoutine()
        {
            var g = ProtoGame.I.Context;
            var ranked = g.Scores.Ranked();
            if (ranked.Count == 0) yield break;
            var last = ranked[ranked.Count - 1];

            BossScript.I?.Cull();
            yield return new WaitForSeconds(3f);

            if (last.isPlayer)
            {
                playerKilled = true;
                yield return PlayerShot();
                yield break;
            }

            var head = CoworkerHead(last.name);
            var view = DeskView.I;
            Vector3 p = head != null ? head.position
                : view != null ? view.transform.position + view.transform.right * 3f + view.transform.forward * 1.5f : Vector3.zero;

            Gunshot(p, false);
            StartCoroutine(Muzzle(p));
            StartCoroutine(ScreenFlash(0.4f, 0.35f, false));
            view?.Kick(1f);   // 맞는 동료 쪽으로 카메라를 돌리지 않음(소리와 빛, 흔들림으로만 전달)
            if (head != null) StartCoroutine(Slump(head.parent));
            StartCoroutine(Deafen(0.22f, 5f));

            yield return new WaitForSeconds(1.8f);
            g.Scores.RemoveAgent(last);
            yield return new WaitForSeconds(3f);
        }

        // 플레이어가 최하위: 바로 뒤에서 총성, 하얗게 번쩍인 뒤 암전
        IEnumerator PlayerShot()
        {
            CallController.I?.HangUp();
            Gunshot(Vector3.zero, true);
            DeskView.I?.Kick(1.6f);
            StartCoroutine(ScreenFlash(1f, 0.12f, true));
            yield return new WaitForSeconds(0.1f);
            StartCoroutine(GameOverRoutine(true));
        }

        void Gunshot(Vector3 at, bool close)
        {
            var clip = Resources.Load<AudioClip>(gunshotClip);
            if (clip == null) { Debug.LogWarning("[DayCycle] 총성 소리 없음: Resources/" + gunshotClip); return; }
            var go = new GameObject("Gunshot");
            var s = go.AddComponent<AudioSource>();
            if (close)
            {
                s.spatialBlend = 0f;
            }
            else
            {
                go.transform.position = at;
                s.spatialBlend = 0.8f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 3f;
                s.maxDistance = 40f;
                s.dopplerLevel = 0f;
            }
            s.clip = clip;
            s.Play();
            Destroy(go, clip.length + 0.5f);
        }

        // 총구 섬광: 아주 짧게 방 전체를 비추는 점광원
        IEnumerator Muzzle(Vector3 p)
        {
            var go = new GameObject("MuzzleFlash");
            go.transform.position = p + Vector3.up * 0.05f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.86f, 0.62f);
            l.range = 9f;
            l.shadows = LightShadows.None;
            float t = 0f;
            while (t < 0.16f)
            {
                t += Time.unscaledDeltaTime;
                l.intensity = t < 0.04f ? 14f : Mathf.Lerp(14f, 0f, (t - 0.04f) / 0.12f);
                yield return null;
            }
            Destroy(go);
        }

        // 화면 전체를 덮는 하얀 번쩍임
        IEnumerator ScreenFlash(float peak, float fade, bool keep)
        {
            var go = new GameObject("Flash", typeof(Canvas));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 999;
            var img = new GameObject("White", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(go.transform, false);
            ((RectTransform)img.transform).Fill();
            var im = img.GetComponent<Image>();
            im.raycastTarget = false;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                im.color = new Color(1f, 0.97f, 0.92f, peak * (1f - t / fade));
                yield return null;
            }
            if (!keep) Destroy(go);
            else Destroy(go, 1f);
        }

        // 총에 맞은 동료가 책상 쪽으로 고꾸라진다
        IEnumerator Slump(Transform body)
        {
            if (body == null) yield break;
            var idle = body.GetComponent<CoworkerIdle>();
            if (idle != null) idle.enabled = false;
            var pivot = body.position + Vector3.up * 0.6f;
            float roll = Random.Range(-14f, 14f);
            float done = 0f, t = 0f;
            yield return new WaitForSeconds(0.05f);
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                float target = k * k;   // 처음엔 느리게, 갈수록 빨리 무너짐
                float step = target - done;
                done = target;
                body.RotateAround(pivot, body.right, 48f * step);
                body.RotateAround(pivot, body.forward, roll * step);
                yield return null;
            }
        }

        // 귀가 먹먹해진 것처럼 전체 소리를 줄였다가 천천히 되돌린다
        IEnumerator Deafen(float low, float recover)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            float t = 0f;
            while (t < recover && !leaving)
            {
                t += Time.unscaledDeltaTime;
                AudioListener.volume = Mathf.Lerp(low, 1f, Mathf.SmoothStep(0f, 1f, t / recover));
                yield return null;
            }
            if (!leaving) AudioListener.volume = ProtoSettings.Master;
        }

        // 처분되거나 사라진 동료의 자리를 비운다
        public static void HideSeat(string name)
        {
            var head = CoworkerHead(name);
            if (head != null && head.parent != null && head.parent.parent != null) head.parent.parent.gameObject.SetActive(false);
        }

        // 데이터의 동료 순서와 씬의 동료 자리 순서를 맞춰 머리 위치를 찾는다
        static Transform CoworkerHead(string name)
        {
            var db = ProtoGame.I != null ? ProtoGame.I.Context.Db : null;
            var spots = ProtoAudio.I != null ? ProtoAudio.I.coworkerSpots : null;
            if (db?.coworkers == null || spots == null) return null;
            for (int i = 0; i < db.coworkers.Length && i < spots.Length; i++)
                if (db.coworkers[i].name == name) return spots[i];
            return null;
        }

        // 경고 2번째(또는 처분): 화면이 어두워지고 기록만 남는다. 아무 키나 누르면 처음부터.
        IEnumerator GameOverRoutine(bool instant = false)
        {
            gameOver = true;
            var go = new GameObject("GameOver", typeof(Canvas), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            overFade = go.GetComponent<CanvasGroup>();
            overFade.alpha = 0f;
            overFade.blocksRaycasts = true;

            var bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<Image>().color = Color.black;
            ((RectTransform)bg.transform).Fill();

            var g = ProtoGame.I.Context;
            long total = DayRecord.Total + g.Scores.Player.amount;
            Text(go.transform, "근무 기록 종료", 44, new Color(0.78f, 0.78f, 0.78f), 40);
            Text(go.transform, $"{DayRecord.Day}일 근무   누적 실적 {Money.Won(total)}", 24, new Color(0.5f, 0.5f, 0.5f), -30);
            var hint = Text(go.transform, "아무 키나 누르면 처음부터", 20, new Color(0.35f, 0.35f, 0.35f), -160);

            CallController.I?.HangUp();
            if (instant)
            {
                // 암전 후 소리가 빠져나가고, 잠시 뒤 기록이 뜬다
                var texts = go.GetComponentsInChildren<TextMeshProUGUI>();
                foreach (var x in texts) x.alpha = 0f;
                overFade.alpha = 1f;
                float s = 0f;
                float startVol = AudioListener.volume;
                while (s < 2.5f)
                {
                    s += Time.unscaledDeltaTime;
                    AudioListener.volume = Mathf.Lerp(startVol, 0f, s / 1.5f);
                    yield return null;
                }
                foreach (var x in texts) if (x != hint) x.alpha = 1f;
                yield return new WaitForSecondsRealtime(1.5f);
                hint.alpha = 1f;
                yield break;
            }
            float t = 0f;
            while (t < 2.5f)
            {
                t += Time.unscaledDeltaTime;
                overFade.alpha = Mathf.SmoothStep(0f, 1f, t / 2.5f);
                hint.alpha = 0f;
                yield return null;
            }
            overFade.alpha = 1f;
            yield return new WaitForSecondsRealtime(1f);
            hint.alpha = 1f;
        }

        static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, float y)
        {
            var o = new GameObject("Text", typeof(RectTransform));
            o.transform.SetParent(parent, false);
            var t = o.AddComponent<TextMeshProUGUI>();
            if (Win98.Font) t.font = Win98.Font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            var rt = (RectTransform)o.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(0f, size * 2f);
            rt.anchoredPosition = new Vector2(0f, y);
            return t;
        }
    }
}
