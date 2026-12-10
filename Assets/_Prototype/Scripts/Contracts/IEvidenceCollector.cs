namespace Game.Prototype
{
    // 내부고발 증거를 모으는 곳(서브 6장).
    public interface IEvidenceCollector
    {
        // 증거 하나 저장. 이미 있으면 false
        bool Collect(string id, string label);
    }
}
