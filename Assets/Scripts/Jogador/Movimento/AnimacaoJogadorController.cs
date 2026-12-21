using UnityEngine;

public class AnimacaoJogadorController : MonoBehaviour
{
    public Animator jogadorAnimator;

    public void PlayAnimation(string animationName)
    {
        jogadorAnimator.Play(animationName);
    }
}
