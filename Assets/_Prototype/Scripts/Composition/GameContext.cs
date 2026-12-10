namespace Game.Prototype
{
    // 조립 결과. 조립 지점(Composition)과 Editor 검증 도구만 쓴다.
    public class GameContext
    {
        public ProtoDatabase Db;
        public IWorkClock Clock;
        public IScoreboard Scores;
        public ICoworkerSim Coworkers;
        public IClueBook Clues;
        public ITransferDesk Transfers;
    }
}
