using System.Linq;
using Mass.Application.Managers;
using Matrix.Core.Java;

namespace Matrix.Core.Managers;

public static class ShadowJavaGameManager
{
    public static ShadowJavaGame? GetByConnection(Connection connection)
        => GetByName(connection.PlayerName);

    public static ShadowJavaGame? GetByName(string playerName)
    {
        return (from g in GameInstanceManager.GetAll()
                where g is ShadowJavaGame
                select g).Cast<ShadowJavaGame>().FirstOrDefault(g => g.Name == playerName);
    }
}
