using UnityEngine;

public sealed class PlayerMeleeHitStateBehaviour : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        PlayerCombat combat = animator.GetComponentInParent<PlayerCombat>();
        if (combat != null)
            combat.DealMeleeDamage();
    }
}
