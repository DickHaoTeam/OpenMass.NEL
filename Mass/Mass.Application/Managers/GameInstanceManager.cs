using System.Collections.Generic;
using System.Linq;
using Mass.Application.Models;

namespace Mass.Application.Managers;

public class GameInstanceManager
{
    private static readonly Dictionary<string, Dictionary<string, List<GameInstance>>> Instances = [];

    public static bool IsStarted(string gameId, string characterName)
 => Get(gameId, characterName) != null;

    public static GameInstance? Get(string gameId, string characterName)
    {
        if (!Instances.TryGetValue(gameId, out var value))
        {
            return null;
        }
        return value.GetValueOrDefault(characterName)?.FirstOrDefault((GameInstance g) => g != null && !g.Failed && !g.Complete);
    }

    public static GameInstance? Get(long instanceId)
 => GetAll().FirstOrDefault((GameInstance g) => g.Id == instanceId);

    public static void Remove(GameInstance instance)
    {
        Instances.Values.Select((Dictionary<string, List<GameInstance>> d) => d.Values).SelectMany((Dictionary<string, List<GameInstance>>.ValueCollection v) => v).ToList()
            .ForEach((List<GameInstance> i) =>
            {
                i.Remove(instance);
            });
    }

    public static void Append(string gameId, string characterName, GameInstance instance)
    {
        if (!Instances.TryGetValue(gameId, out var value))
        {
            value = [];
        }
        if (!value.TryGetValue(characterName, out var value2))
        {
            value2 = [];
        }
        value2.Add(instance);
        value[characterName] = value2;
        Instances[gameId] = value;
    }

    public static List<GameInstance> GetAll()
    {
        return [.. Instances.Values.Select((Dictionary<string, List<GameInstance>> d) => d.Values).SelectMany((Dictionary<string, List<GameInstance>>.ValueCollection v) => v).SelectMany((List<GameInstance> v) => v)];
    }
}
