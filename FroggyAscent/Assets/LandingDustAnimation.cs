using UnityEngine;

public class LandingDustAnimation : MonoBehaviour
{
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    
    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }
    
    public void PlayAt(Vector3 position, bool flipX = false)
    {
        transform.position = position;
        spriteRenderer.flipX = flipX;
        gameObject.SetActive(true);
        animator.Play("landingParticle", 0, 0f);
        

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips.Length > 0)
        {
            Invoke(nameof(Deactivate), clips[0].length);
        }
    }
    
    private void Deactivate()
    {
        gameObject.SetActive(false);
    }
}