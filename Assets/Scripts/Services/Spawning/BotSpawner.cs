using UnityEngine;
using Zenject;

// The one place helper bots are born, so that they go through the container and get
// the level of their kind.
public class BotSpawner
{
    [Inject] private DiContainer container;
    [Inject] private BotUpgrades upgrades;

    public NPCFacade Spawn(NPCFacade prefab, Vector3 position)
    {
        var bot = container.InstantiatePrefabForComponent<NPCFacade>(prefab, position, Quaternion.identity, null);
        upgrades.Add(bot);
        return bot;
    }
}
