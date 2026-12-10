using System;

namespace Game.Prototype
{
    [Serializable]
    public class NewsItem
    {
        public string title;
        public string body;
        public string[] keywords;    // 통화 중 이 낱말을 말하면 뉴스를 녹인 것으로 봄
        public float bonus = 8f;
    }
}
