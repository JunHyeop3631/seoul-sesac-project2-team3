namespace Game.Prototype
{
    // 앱 창을 열고 찾는다.
    public interface IAppLauncher
    {
        ProtoApp Open(string id);
        ProtoApp Find(string id);
        T Open<T>() where T : ProtoApp;
        T Get<T>() where T : ProtoApp;
    }
}
