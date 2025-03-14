using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    private Animator animator;
    
    public static readonly string ANIM_GROUNDED = "Grounded";
    public static readonly string ANIM_HIT = "Hit";
    public static readonly string ANIM_JUMP = "Jump";
    public static readonly string ANIM_JUMP_START = "JumpStart";
    public static readonly string ANIM_IS_WALKING = "IsWalking";
    public static readonly string ANIM_CANCEL_JUMP_CHARGE = "CancelJumpCharge";
    public static readonly string ANIM_TONGUE_UP = "TongueUp";
    public static readonly string ANIM_TONGUE = "Tongue";
    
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
    
    public void SetTongueUp(bool isTongueUp)
    {
        animator.SetBool(ANIM_TONGUE_UP, isTongueUp);
    }
    
    public void SetTongue(bool isTongue)
    {
        animator.SetBool(ANIM_TONGUE, isTongue);
    }
    
    public void TriggerJump()
    {
        ResetJumpStartTrigger();
        ResetCancelJumpChargeTrigger();
        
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
    
    public void ResetAllTriggers()
    {
        animator.ResetTrigger(ANIM_JUMP_START);
        animator.ResetTrigger(ANIM_JUMP);
        animator.ResetTrigger(ANIM_CANCEL_JUMP_CHARGE);
    }
}