using UnityEngine;

namespace Game.Prototype
{
    // 동료 자리: 데이터의 동료 순서와 씬의 동료 자리 순서를 맞춰 찾는다.
    public class CoworkerSeats : ICoworkerSeats
    {
        readonly ProtoDatabase db;
        readonly ProtoAudio audio;   // 동료 자리 목록(coworkerSpots)을 들고 있다

        public CoworkerSeats(ProtoDatabase db, ProtoAudio audio)
        {
            this.db = db;
            this.audio = audio;
        }

        // 처분되거나 사라진 동료의 자리를 비운다
        public void HideSeat(string name)
        {
            var head = Head(name);
            if (head != null && head.parent != null && head.parent.parent != null) head.parent.parent.gameObject.SetActive(false);
        }

        // 데이터의 동료 순서와 씬의 동료 자리 순서를 맞춰 머리 위치를 찾는다
        public Transform Head(string name)
        {
            var spots = audio != null ? audio.coworkerSpots : null;
            if (db?.coworkers == null || spots == null) return null;
            for (int i = 0; i < db.coworkers.Length && i < spots.Length; i++)
                if (db.coworkers[i].name == name) return spots[i];
            return null;
        }
    }
}
