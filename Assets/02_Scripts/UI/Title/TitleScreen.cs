using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public sealed class TitleScreen : MonoBehaviour, IWindowable
{
    // status
    [SerializeField] private TextMeshProUGUI _status;
    // desktop Prompt
    [SerializeField] private GameObject _desktopPrompt;
    // 모바일 Prompt
    [SerializeField] private GameObject _mobilePrompt;
    // 로딩 막대
    [SerializeField] private GameObject _loadingBar;
    // fill
    [SerializeField] private Image _fill;
    // percentage
    [SerializeField] private TextMeshProUGUI _percentage;
    // 페이드
    [SerializeField] private CanvasGroup _fade;
    // 페이드 애니메이터
    [SerializeField] private Animator _fadeAnimator;
    // intro 애니메이터
    [SerializeField] private Animator _introAnimator;

    // prompt
    private GameObject _prompt;

    // 시작 여부
    public bool CanStart { get; private set; }
    // Intro 완료 여부
    public bool IsIntroComplete { get; private set; }

    // 화면 초기화
    public void ResetUI()
    {
        // 여부 Intro 완료에 거짓 설정
        IsIntroComplete = false;
        // 가능 시작에 거짓 설정
        CanStart = false;
        // 게임 객체 비활성화
        _status.gameObject.SetActive(false);
        // desktop Prompt 비활성화
        _desktopPrompt.SetActive(false);
        // 모바일 Prompt 비활성화
        _mobilePrompt.SetActive(false);
        // prompt에 Application 여부 모바일
        // 플랫폼에 따라 값 선택 설정
        _prompt = Application.isMobilePlatform ? _mobilePrompt : _desktopPrompt;
        // 로딩 막대 비활성화
        _loadingBar.SetActive(false);
        // 페이드 불투명도에 0 설정
        _fade.alpha = 0f;
        // intro 애니메이터 재생
        _introAnimator.Play("Intro", 0, 0f);
        // intro 애니메이터 갱신
        _introAnimator.Update(0f);
    }

    // 제목 화면 매 프레임 갱신
    private void Update()
    {
        // 계산값 존재 시 계산값 다름 참 그리고 계산값 존재 시
        // 계산값 다름 참 확인
        if (Mouse.current?.leftButton.wasPressedThisFrame != true
            // Touchscreen도 검사
            && Touchscreen.current?.primaryTouch.press.wasPressedThisFrame != true)
        {
            // 함수 실행 종료
            return;
        }

        // 반대 여부 Intro 완료 확인
        if (!IsIntroComplete)
        {
            // Skip Intro
            SkipIntro();
            // 함수 실행 종료
            return;
        }

        // 가능 시작 확인
        if (CanStart)
        {
            // 비동기 로드 시작
            GameManager.Instance.StartAsyncLoad(SceneType.Lobby);
        }
    }

    // 완료 Intro
    public void CompleteIntro()
    {
        if (IsIntroComplete)
        {
            return;
        }

        IsIntroComplete = true;
        CanStart = true;
        _prompt.SetActive(true);
    }

    // Skip Intro
    public void SkipIntro()
    {
        if (IsIntroComplete)
        {
            return;
        }

        // Animator를 클립 끝으로 이동시켜 마지막 프레임과
        // 알파를 즉시 적용한다.
        _introAnimator.Play("Intro", 0, 1f);
        _introAnimator.Update(0f);
        CompleteIntro();
    }

    /// <summary>
    /// 진행도 설정
    /// </summary>
    /// <param name="progress">
    /// 진행도
    /// </param>
    public void SetProgress(float progress)
    {
        // 가능 시작에 거짓 설정
        CanStart = false;
        // 게임 객체 비활성화
        _status.gameObject.SetActive(false);
        // prompt 비활성화
        _prompt.SetActive(false);
        // 로딩 막대 활성화
        _loadingBar.SetActive(true);
        // fill fill 수량에 01 제한 설정
        _fill.fillAmount = Mathf.Clamp01(progress);
        // percentage 문구에 식의 값 설정
        _percentage.text = $"{Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f)}%";
    }

    // 재시도 표시
    public void ShowRetry()
    {
        _status.text = "Loading failed. Click or tap to retry.";
        _status.gameObject.SetActive(true);
        _loadingBar.SetActive(false);
        _prompt.SetActive(true);
        CanStart = true;
    }

    /// <summary>
    /// 페이드 끝
    /// </summary>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    public IEnumerator FadeTo(float alpha)
    {
        // As 마지막 Sibling 설정
        _fade.transform.SetAsLastSibling();
        // 상태
        int state = Animator.StringToHash(alpha >= 1f ? "FadeOut" : "FadeIn");
        // 페이드 애니메이터 재생
        _fadeAnimator.Play(state, 0, 0f);
        // 빈 참조까지 대기
        yield return null;
        // short 이름 해시 다름 상태 또는 정규화 시간 미만
        // 1 동안 반복
        while (_fadeAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash != state
            // 페이드 애니메이터도 대안으로 검사
            || _fadeAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            // 빈 참조까지 대기
            yield return null;
        }
    }

}
