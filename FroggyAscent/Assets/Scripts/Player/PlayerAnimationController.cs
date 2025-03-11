using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    private Animator animator;
    
    // Animation parameters - centralized here
    public static readonly string ANIM_GROUNDED = "Grounded";
    public static readonly string ANIM_HIT = "Hit";
    public static readonly string ANIM_JUMP = "Jump";
    public static readonly string ANIM_JUMP_START = "JumpStart";
    public static readonly string ANIM_IS_WALKING = "IsWalking";
    public static readonly string ANIM_CANCEL_JUMP_CHARGE = "CancelJumpCharge";
    
    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    
    // State setters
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
    
    // Trigger methods
    public void TriggerJump()
    {
        // Reset other triggers first to avoid conflicts
        ResetJumpStartTrigger();
        ResetCancelJumpChargeTrigger();
        
        animator.SetTrigger(ANIM_JUMP);
    }
    
    public void TriggerJumpStart()
    {
        // Reset other triggers first to avoid conflicts
        ResetCancelJumpChargeTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_JUMP_START);
    }
    
    public void TriggerCancelJumpCharge()
    {
        // Reset other triggers first to avoid conflicts
        ResetJumpStartTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
    
    // Explicit reset methods
    public void ResetJumpStartTrigger()
    {
        animator.ResetTrigger(ANIM_JUMP_START);
    }
    
    public void ResetCancelJumpChargeTrigger()
    {
        animator.ResetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
    
    public void ResetAllTriggers()
    {
        animator.ResetTrigger(ANIM_JUMP_START);
        animator.ResetTrigger(ANIM_JUMP);
        animator.ResetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
}