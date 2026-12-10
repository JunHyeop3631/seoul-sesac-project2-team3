using System.Collections.Generic;

namespace Game.Prototype
{
    // 오늘 명단.
    public interface IRoster
    {
        List<Persona> Roster();
        bool OnRoster(Persona p);
    }
}
