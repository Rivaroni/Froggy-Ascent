using UnityEngine;
using DG.Tweening;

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
    
    [Header("Squash & Stretch Settings")]
    [SerializeField] private bool enableSquashAndStretch = true;
    [SerializeField] private Transform spriteTransform;
    [SerializeField] private SpriteRenderer spriteRenderer;
    
    [Header("Landing Animation")]
    [SerializeField] private GameObject landingDustPrefab;
    [SerializeField] private Transform landingSpawnPoint;
    private GameObject landingDustInstance;
    [SerializeField] private Vector2 landingSquash = new Vector2(1.3f, 0.7f);
    [SerializeField] private float landingSquashDuration = 0.1f;
    [SerializeField] private float landingRecoverDuration = 0.2f;
    [SerializeField] private Ease landingSquashEase = Ease.OutQuad;
    [SerializeField] private Ease landingRecoverEase = Ease.OutBack;
    
    [Header("Jump Start Animation")]
    [SerializeField] private Vector2 jumpStartSquash = new Vector2(0.8f, 1.2f);
    [SerializeField] private float jumpStartSquashDuration = 0.15f;
    [SerializeField] private float jumpStartRecoverDuration = 0.1f;
    [SerializeField] private Ease jumpStartSquashEase = Ease.InQuad;
    
    [Header("Jump Launch Animation")]
    [SerializeField] private Vector2 jumpLaunchStretch = new Vector2(0.7f, 1.4f);
    [SerializeField] private float jumpLaunchStretchDuration = 0.1f;
    [SerializeField] private float jumpLaunchRecoverDuration = 0.3f;
    [SerializeField] private Ease jumpLaunchEase = Ease.OutQuad;
    
    [Header("Walking Bounce")]
    [SerializeField] private bool enableWalkingBounce = true;
    [SerializeField] private Vector2 walkBounceScale = new Vector2(1.05f, 0.95f);
    [SerializeField] private float walkBounceDuration = 0.15f;
    [SerializeField] private Ease walkBounceEase = Ease.InOutSine;
    
    [Header("Hit Impact")]
    [SerializeField] private Vector2 hitSquash = new Vector2(1.2f, 0.8f);
    [SerializeField] private float hitSquashDuration = 0.08f;
    [SerializeField] private float hitRecoverDuration = 0.2f;
    [SerializeField] private int hitShakeCount = 3;
    [SerializeField] private float hitShakeStrength = 0.1f;
    
    [Header("Charge Animation")]
    [SerializeField] private Vector2 chargeSquashMin = new Vector2(0.95f, 1.05f);
    [SerializeField] private Vector2 chargeSquashMax = new Vector2(0.85f, 1.15f);
    [SerializeField] private float chargePulseDuration = 0.5f;
    [SerializeField] private Ease chargePulseEase = Ease.InOutSine;
    
    [Header("Grapple Animations")]
    [SerializeField] private Vector2 tongueShootStretch = new Vector2(0.9f, 1.15f);
    [SerializeField] private float tongueShootDuration = 0.1f;
    [SerializeField] private float tongueShootRecoverDuration = 0.15f;
    
    private Vector3 originalScale;
    private Color originalColor;
    private Sequence currentSequence;
    private Tween walkBounceTween;
    private bool isWalking = false;
    private bool wasGrounded = true;
    
    private void Awake()
    {
        animator = GetComponent<Animator>();
        
        if (spriteTransform == null)
        {
            spriteTransform = transform.Find("Sprite");
            if (spriteTransform == null)
            {
                spriteTransform = transform;
            }
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = spriteTransform.GetComponent<SpriteRenderer>();
        }
        
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        if (landingDustPrefab != null)
        {
            landingDustInstance = Instantiate(landingDustPrefab);
            landingDustInstance.SetActive(false);
        }
        
        originalScale = spriteTransform.localScale;
    }
    
    private void OnDestroy()
    {
        // Clean up any active tweens
        KillAllTweens();
    }
    
    private void KillAllTweens()
    {
        currentSequence?.Kill();
        walkBounceTween?.Kill();
        spriteTransform.DOKill();
    }
    
    public void SetGrounded(bool isGrounded)
    {
        animator.SetBool(ANIM_GROUNDED, isGrounded);
        
        // Landing animation - when transitioning from air to ground
        if (isGrounded && !wasGrounded)
        {
            PlayLandingAnimation();
            
            // Reset hit animation when landing
            animator.SetBool(ANIM_HIT, false);
        }
        
        wasGrounded = isGrounded;
    }
    
    public void SetHit(bool isHit)
    {
        animator.SetBool(ANIM_HIT, isHit);
        
        if (isHit)
        {
            PlayHitAnimation();
        }
    }
        
    public void SetWalking(bool isWalking)
    {
        animator.SetBool(ANIM_IS_WALKING, isWalking);
        
        // Reset hit animation when starting to walk
        if (isWalking)
        {
            animator.SetBool(ANIM_HIT, false);
        }
    }

    public void SetTongueUp(bool isTongueUp)
    {
        animator.SetBool(ANIM_TONGUE_UP, isTongueUp);
        
        if (isTongueUp)
        {
            PlayTongueShootAnimation();
        }
    }
    
    public void SetTongue(bool isTongue)
    {
        animator.SetBool(ANIM_TONGUE, isTongue);
        
        if (isTongue)
        {
            PlayTongueShootAnimation();
        }
    }
    
    public void TriggerJump()
    {
        ResetJumpStartTrigger();
        ResetCancelJumpChargeTrigger();
        
        animator.SetTrigger(ANIM_JUMP);
        
        PlayJumpLaunchAnimation();
    }
    
    public void TriggerJumpStart()
    {
        ResetCancelJumpChargeTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_JUMP_START);
        
        PlayJumpStartAnimation();
    }
    
    public void TriggerCancelJumpCharge()
    {
        ResetJumpStartTrigger();
        animator.ResetTrigger(ANIM_JUMP);
        
        animator.SetTrigger(ANIM_CANCEL_JUMP_CHARGE);
        
        // Quick return to normal
        PlayCancelChargeAnimation();
    }
    
    public void StartChargeAnimation()
    {
        PlayChargePulseAnimation();
    }
    
    public void UpdateChargeAnimation(float chargePercent)
    {
        if (!enableSquashAndStretch) return;
        
        // Optionally scale the squash based on charge amount
        // This is called externally if you want dynamic charge feedback
        float t = Mathf.Clamp01(chargePercent);
        Vector2 targetSquash = Vector2.Lerp(chargeSquashMin, chargeSquashMax, t);
        
        // This can override the pulse if you want direct control
        // Uncomment if you prefer charge-based scaling over pulsing
        // spriteTransform.localScale = new Vector3(
        //     originalScale.x * targetSquash.x,
        //     originalScale.y * targetSquash.y,
        //     originalScale.z);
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
    
    // ====== SQUASH & STRETCH ANIMATIONS ======
    
    private void PlayLandingAnimation()
    {
        if (landingDustInstance != null && landingSpawnPoint != null)
        {
            LandingDustAnimation dust = landingDustInstance.GetComponent<LandingDustAnimation>();
            if (dust != null)
            {
                bool shouldFlip = transform.localScale.x < 0;
                dust.PlayAt(landingSpawnPoint.position, shouldFlip);
            }
        }

        if (!enableSquashAndStretch) return;

        KillAllTweens();
        
        currentSequence = DOTween.Sequence();

        // Squash on impact
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * landingSquash.x, originalScale.y * landingSquash.y, originalScale.z),
                landingSquashDuration
            ).SetEase(landingSquashEase)
        );
        
        // Bounce back to normal with overshoot
        currentSequence.Append(
            spriteTransform.DOScale(originalScale, landingRecoverDuration)
                .SetEase(landingRecoverEase)
        );
    }
    
    private void PlayJumpStartAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        KillAllTweens();
        
        currentSequence = DOTween.Sequence();
        
        // Squash down (anticipation)
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * jumpStartSquash.x, originalScale.y * jumpStartSquash.y, originalScale.z),
                jumpStartSquashDuration
            ).SetEase(jumpStartSquashEase)
        );
        
        // Start charge pulse animation
        currentSequence.AppendCallback(() => PlayChargePulseAnimation());
    }
    
    private void PlayJumpLaunchAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        KillAllTweens();
        
        currentSequence = DOTween.Sequence();
        
        // Stretch upward on launch
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * jumpLaunchStretch.x, originalScale.y * jumpLaunchStretch.y, originalScale.z),
                jumpLaunchStretchDuration
            ).SetEase(jumpLaunchEase)
        );
        
        // Return to normal
        currentSequence.Append(
            spriteTransform.DOScale(originalScale, jumpLaunchRecoverDuration)
                .SetEase(Ease.OutQuad)
        );
    }
    
    private void PlayChargePulseAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        KillAllTweens();
        
        // Pulsing animation while charging
        currentSequence = DOTween.Sequence();
        
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * chargeSquashMax.x, originalScale.y * chargeSquashMax.y, originalScale.z),
                chargePulseDuration
            ).SetEase(chargePulseEase)
        );
        
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * chargeSquashMin.x, originalScale.y * chargeSquashMin.y, originalScale.z),
                chargePulseDuration
            ).SetEase(chargePulseEase)
        );
        
        currentSequence.SetLoops(-1, LoopType.Restart);
    }
    
    private void PlayCancelChargeAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        KillAllTweens();
        
        // Quick snap back to normal
        spriteTransform.DOScale(originalScale, 0.15f).SetEase(Ease.OutBack);
    }
    
    private void PlayHitAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        KillAllTweens();
        
        currentSequence = DOTween.Sequence();
        
        // Squash horizontally on hit (wall splat effect!)
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * hitSquash.x, originalScale.y * hitSquash.y, originalScale.z),
                hitSquashDuration
            ).SetEase(Ease.OutQuad)
        );
        
        // Flash bright white at the same time
        if (spriteRenderer != null)
        {
            currentSequence.Join(
                spriteRenderer.DOColor(Color.red, hitSquashDuration * 0.5f)
            );
        }
        
        // Recover with elastic bounce
        currentSequence.Append(
            spriteTransform.DOScale(originalScale, hitRecoverDuration)
                .SetEase(Ease.OutElastic)
        );
        
        // Fade back to original color
        if (spriteRenderer != null)
        {
            currentSequence.Join(
                spriteRenderer.DOColor(originalColor, hitRecoverDuration)
            );
        }
    }
    
    private void PlayTongueShootAnimation()
    {
        if (!enableSquashAndStretch) return;
        
        // Quick stretch when shooting tongue
        KillAllTweens();
        
        currentSequence = DOTween.Sequence();
        
        currentSequence.Append(
            spriteTransform.DOScale(
                new Vector3(originalScale.x * tongueShootStretch.x, originalScale.y * tongueShootStretch.y, originalScale.z),
                tongueShootDuration
            ).SetEase(Ease.OutQuad)
        );
        
        currentSequence.Append(
            spriteTransform.DOScale(originalScale, tongueShootRecoverDuration)
                .SetEase(Ease.OutBack)
        );
    }
    
    private void StartWalkingBounce()
    {
        if (!enableSquashAndStretch) return;
        
        walkBounceTween?.Kill();
        
        // Subtle bounce while walking
        walkBounceTween = spriteTransform.DOScale(
            new Vector3(originalScale.x * walkBounceScale.x, originalScale.y * walkBounceScale.y, originalScale.z),
            walkBounceDuration
        ).SetEase(walkBounceEase)
         .SetLoops(-1, LoopType.Yoyo);
    }
    
    private void StopWalkingBounce()
    {
        if (!enableSquashAndStretch) return;
        
        walkBounceTween?.Kill();
        spriteTransform.DOScale(originalScale, 0.1f);
    }
    
    // Public method to reset to original scale (useful for debugging or forced resets)
    public void ResetScale()
    {
        KillAllTweens();
        spriteTransform.localScale = originalScale;
    }
}