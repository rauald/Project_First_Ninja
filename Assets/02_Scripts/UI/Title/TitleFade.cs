using System.Collections;
using UnityEngine;

public sealed class TitleFade : MonoBehaviour
{
    // 화면을 덮는 페이드 그룹
    [SerializeField] private CanvasGroup _fade;
    // 페이드 연출 애니메이터
    [SerializeField] private Animator _fadeAnimator;

    // 페이드 화면을 투명하게 초기화한다.
    public void ResetFade() => _fade.alpha = 0f;

    /// <summary>
    /// 화면 페이드를 재생한다.
    /// </summary>
    /// <param name="alpha">목표 불투명도</param>
    /// <returns>페이드 완료를 기다리는 코루틴</returns>
    public IEnumerator FadeTo(float alpha)
    {
        // 페이드를 가장 위에 표시한다.
        _fade.transform.SetAsLastSibling();
        // 목표 알파에 맞는 상태 해시
        int state = Animator.StringToHash(alpha >= 1f ? "FadeOut" : "FadeIn");
        // 선택한 페이드를 재생한다.
        _fadeAnimator.Play(state, 0, 0f);
        // 애니메이터 갱신을 기다린다.
        yield return null;
        // 목표 상태에 진입할 때까지 확인한다.
        while (_fadeAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash != state
            // 선택한 연출의 끝도 확인한다.
            || _fadeAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            // 다음 프레임을 기다린다.
            yield return null;
        }
    }
}
