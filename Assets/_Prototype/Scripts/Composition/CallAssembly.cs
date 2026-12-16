using Game.Prototype.Voice;

namespace Game.Prototype
{
    // 통화 쪽 조립: 턴 규칙 목록, 판정 조각, 음성 파이프라인 등록 표를 만들어 CallController에 넘긴다.
    // 수법, 규칙, 음성 모드를 더할 때 고치는 곳은 여기 목록이다.
    public static class CallAssembly
    {
        public static void Compose(CallController calls, GameContext c)
        {
            // 적용 순서: 앞 규칙 -> 판정된 수법의 규칙 -> 뒤 규칙
            var rules = new TurnRules(
                new ITurnRule[] { new NewsBonusRule(c.Plan) },
                new ISchemeHandler[] { new CardRelayScheme(c.Db), new FamilyScheme(), new KidnapScheme(c.Kidnap), new RefundScheme() },
                new ITurnRule[] { new VoiceFitRule(), new DecoyRule(), new BaiterRule(c.Risk) });
            var judge = new TurnJudge(c.Clues, c.Risk, c.Transfers, new SchemeTracker(c.Plan), rules);
            var snapshot = new TurnSnapshot(new TurnNotes(c.Plan, c.Kidnap));
            var pipelines = new VoicePipelineTable();
            pipelines.Register(VoiceMode.A, (p, e, o) => new ClaudeElevenPipeline(p, e, o));
            calls.Init(c.Db, c.Scores, c.Plan, c.Roster, c.Risk,
                new DialGate(c.Clock, c.Blackout, c.Risk), judge, snapshot, pipelines, new MockDialogue(c.Clues, c.Plan));
        }
    }
}
