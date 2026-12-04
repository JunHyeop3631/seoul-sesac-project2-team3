using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Prototype
{
    // 동료 실루엣: 숨쉬기, 가끔 고개를 돌리거나 몸을 기울인다.
    public class CoworkerIdle : MonoBehaviour
    {
        public Transform head;
        float seed, nextTurn, turnTarget, turn;
        Vector3 basePos;
        Quaternion headRest;

        void Start()
        {
            seed = Random.value * 100f;
            basePos = transform.localPosition;
            if (head) headRest = head.localRotation;
            nextTurn = Time.time + Random.Range(2f, 8f);
        }

        void Update()
        {
            float t = Time.time + seed;
            transform.localPosition = basePos + new Vector3(Mathf.Sin(t * 0.37f) * 0.01f, Mathf.Sin(t * 1.4f) * 0.004f, 0f);
            if (Time.time > nextTurn)
            {
                nextTurn = Time.time + Random.Range(3f, 9f);
                turnTarget = Random.value < 0.6f ? 0f : Random.Range(-35f, 35f);
            }
            turn = Mathf.Lerp(turn, turnTarget, 1f - Mathf.Exp(-Time.deltaTime * 2f));
            if (head) head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(t * 0.8f) * 3f, turn, 0f);
        }
    }
}
