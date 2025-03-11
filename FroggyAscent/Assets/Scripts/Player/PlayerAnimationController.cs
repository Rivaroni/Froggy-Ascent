using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    private Animator animator;
    
    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";
    private static readonly string ANIM_CANCEL_JUMP_CHARGE = "CancelJumpCharge";
    
    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    
    public void SetGrounded(bool isGrounded)
    {
        animator.SetBool(ANIM_GROUNDED, isGrounded);
    }
    
    public void SetHit(bool isHit)
    {
        animator.SetBool(ANIM_HIT, isHit);
    }
    
    public void SetWalking(bool isWalking)
    {
        animator.SetBool(ANIM_IS_WALKING, isWalking);
    }
    
    public void TriggerJump()
    {
        animator.SetTrigger(ANIM_JUMP);
    }
    
    public void TriggerJumpStart()
    {
        ResetCancelJumpChargeTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_JUMP_START);
    }
    
    public void TriggerCancelJumpCharge()
    {
        ResetJumpStartTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
    
    public void ResetJumpStartTrigger()
    {
        animator.ResetTrigger(ANIM_JUMP_START);
    }
    
    public void ResetCancelJumpChargeTrigger()
    {
        animator.ResetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
}