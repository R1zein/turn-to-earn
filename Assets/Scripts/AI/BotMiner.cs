using UnityEngine;

public class BotMiner : NPCFacade
{
    public float mineDistance = 5f;
    public float cooldown;
    private float timer;

    // Times what a node gives per hit; set by BotUpgrades.
    public float Yield { get; set; } = 1f;

    protected override float EngageDistance => mineDistance;

    protected override void NPCAnimationControl(bool engaging)
    {
        timer += Time.deltaTime;
        animator.SetBool("Run", !engaging && motor.IsMoving);
        animator.SetBool("Idle", engaging || !motor.IsMoving);
        // With no room for the resource it stands idle by the node until some is spent.
        if (engaging && timer >= cooldown && Target.TryGetComponent(out ResourceController node) && node.HasRoom)
        {
            timer = 0f;
            node.TakeHit(Yield);
            animator.SetTrigger("Mine");
        }
    }
}
