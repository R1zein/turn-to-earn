using UnityEngine;

public class Enemy : NPCFacade
{
    // Barricades leave the NavMesh whole, so the way to any target may lead through one.
    protected override Targetable FindBarrier()
    {
        Collider ahead = motor.ObstacleAhead(EngageDistance, LayerMask.GetMask(Barricade.Layer));
        return ahead != null ? ahead.GetComponentInParent<Targetable>() : null;
    }
}
