using System;
using UnityEngine;

public sealed class TitleIntro : MonoBehaviour
{
    // 타이틀 인트로 애니메이터
    [SerializeField] private Animator _introAnimator;

    // 인트로 완료 상태
    public bool IsComplete { get; private set; }

    // 인트로 종료 알림
    public event Action Completed;

    // 인트로를 처음부터 재생한다.
    public void Play()
    {
        IsComplete = false;
        _introAnimator.Play("Intro", 0, 0f);
        _introAnimator.Update(0f);
    }

    // 애니메이션 이벤트가 완료를 알린다.
    public void CompleteIntro()
    {
        if (IsComplete)
        {
            return;
        }

        IsComplete = true;
        Completed?.Invoke();
    }

    // 인트로 끝으로 이동한다.
    public void SkipIntro()
    {
        if (IsComplete)
        {
            return;
        }

        _introAnimator.Play("Intro", 0, 1f);
        _introAnimator.Update(0f);
        CompleteIntro();
    }
}
