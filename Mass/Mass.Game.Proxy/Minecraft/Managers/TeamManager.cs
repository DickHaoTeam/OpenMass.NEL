using System.Collections.Generic;
using System.Linq;

namespace Mass.Game.Proxy.Minecraft.Managers;

public class TeamManager
{
    private readonly Dictionary<string, HashSet<string>> _teams = [];

    public bool CreateTeam(string name, HashSet<string> players)
    {
        var hashSet = players.ToHashSet();
        var flag = _teams.TryAdd(name, hashSet);
        if (flag) CheckTeam(name, hashSet);
        return flag;
    }

    public bool RemoveTeam(string name)
        => _teams.Remove(name);

    public bool AddPlayers(string name, HashSet<string> players)
    {
        var players2 = GetPlayers(name);
        if (players2 != null)
        {
            foreach (var player in players)
                if (players2.Contains(player))
                    return false;

            CheckTeam(name, players);
            foreach (var player2 in players) players2.Add(player2);
            return true;
        }

        return false;
    }

    public bool RemovePlayers(string name, HashSet<string> players)
    {
        var players2 = GetPlayers(name);
        if (players2 != null)
        {
            foreach (var player in players)
                if (!players2.Contains(player))
                    return false;

            foreach (var player2 in players) players2.Remove(player2);
            return true;
        }

        return false;
    }

    public HashSet<string>? GetPlayers(string name)
        => _teams.GetValueOrDefault(name);

    public void Clear() => _teams.Clear();

    private void CheckTeam(object name, HashSet<string> players)
    {
        foreach (var team in _teams)
        {
            if (team.Key == (string?)name) continue;
            foreach (var player in players) team.Value.Remove(player);
        }
    }

    private HashSet<string> Copy(HashSet<string> set)
        => [.. set];
}
