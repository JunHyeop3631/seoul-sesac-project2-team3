using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 최하위 처분 연출(기획서 1984 감시 설정: 초반 동료 사망): 총소리, 섬광, 쓰러짐, 귀 먹먹함.
    // 코루틴은 runner(DayCycle) 위에서 돈다.
    public class CullScene
    {
        readonly MonoBehaviour runner;
        readonly IScoreboard scores;
        readonly IBossVoice boss;
        readonly ICoworkerSeats seats;
        readonly ICallLine calls;
        readonly GameOverScreen gameOver;
        readonly IDeskCamera view;
        string gunshotClip;
        Func<bool> leaving;

        public CullScene(MonoBehaviour runner, IScoreboard scores, IBossVoice boss, ICoworkerSeats seats, ICallLine calls, GameOverScreen gameOver, IDeskCamera view)
        {
            this.runner = runner;
            this.scores = scores;
            this.boss = boss;
            this.seats = seats;
            this.calls = calls;
            this.gameOver = gameOver;
            this.view = view;
        }

        // 처분된 사람이 플레이어였는지
        public bool PlayerKilled { get; private set; }

        // gunshotClip: 총성 소리의 Resources 경로. leaving: 씬을 떠나는 중이면 소리 크기를 더 건드리지 않는다
        public IEnumerator Run(string gunshotClip, Func<bool> leaving)
        {
            this.gunshotClip = gunshotClip;
            this.leaving = leaving;
            var ranked = scores.Ranked();
            if (ranked.Count == 0) yield break;
            var last = ranked[ranked.Count - 1];

            boss?.Cull();
            yield return new WaitForSeconds(3f);

            if (last.isPlayer)
            {
                PlayerKilled = true;
                yield return PlayerShot();
                yield break;
            }

            var head = seats.Head(last.name);
            Vector3 p = head != null ? head.position
                : view != null ? view.Seat.position + view.Seat.right * 3f + view.Seat.forward * 1.5f : Vector3.zero;

            Gunshot(p, false);
            runner.StartCoroutine(Muzzle(p));
            runner.StartCoroutine(ScreenFlash(0.4f, 0.35f, false));
            view?.Kick(1f);   // 맞는 동료 쪽으로 카메라를 돌리지 않음(소리와 빛, 흔들림으로만 전달)
            if (head != null) runner.StartCoroutine(Slump(head.parent));
            runner.StartCoroutine(Deafen(0.22f, 5f));

            yield return new WaitForSeconds(1.8f);
            scores.RemoveAgent(last);
            yield return new WaitForSeconds(3f);
        }

        // 플레이어가 최하위: 바로 뒤에서 총성, 하얗게 번쩍인 뒤 암전
        IEnumerator PlayerShot()
        {
            calls?.HangUp();
            Gunshot(Vector3.zero, true);
            view?.Kick(1.6f);
            runner.StartCoroutine(ScreenFlash(1f, 0.12f, true));
            yield return new WaitForSeconds(0.1f);
            runner.StartCoroutine(gameOver.Show(true));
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
            // 귀 먹먹함(Deafen)이 0.15초 뒤 전체 소리를 22%로 줄여도 총성 자체는 끝까지 크게 들려야 한다.
            // 그래서 리스너 볼륨을 따르지 않게 하고, 설정의 전체 볼륨만 직접 곱한다
            s.ignoreListenerVolume = true;
            s.volume = ProtoSettings.Master;
            s.Play();
            Object.Destroy(go, clip.length + 0.5f);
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
            Object.Destroy(go);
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
            if (!keep) Object.Destroy(go);
            else Object.Destroy(go, 1f);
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
            while (t < recover && !leaving())
            {
                t += Time.unscaledDeltaTime;
                AudioListener.volume = Mathf.Lerp(low, 1f, Mathf.SmoothStep(0f, 1f, t / recover));
                yield return null;
            }
            if (!leaving()) AudioListener.volume = ProtoSettings.Master;
        }
    }
}
