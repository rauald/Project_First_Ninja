using System.Collections;
using UnityEngine;

public sealed class TitleScreen : MonoBehaviour, IWindowable
{
    // 시작 입력 컴포넌트
    [SerializeField] private TitleStartInput _startInput;
    // 인트로 제어 컴포넌트
    [SerializeField] private TitleIntro _intro;
    // 진행률과 시작 안내
    [SerializeField] private TitleLoadingView _loading;
    // 화면 페이드 컴포넌트
    [SerializeField] private TitleFade _titleFade;

    // 로비 진입 요청 가능 상태
    public bool CanStart { get; private set; }
    // 타이틀 인트로 완료 상태
    public bool IsIntroComplete => _intro.IsComplete;

    // 입력과 인트로 완료를 연결한다.
    private void Awake()
    {
        _startInput.Pressed += OnStartPressed;
        _intro.Completed += OnIntroCompleted;
    }

    // 입력과 인트로 구독을 해제한다.
    private void OnDestroy()
    {
        _startInput.Pressed -= OnStartPressed;
        _intro.Completed -= OnIntroCompleted;
    }

    // 타이틀 초기 상태를 적용한다.
    public void ResetUI()
    {
        CanStart = false;
        _loading.ResetView();
        _titleFade.ResetFade();
        _intro.Play();
    }

    // 시작 입력에 따라 타이틀을 진행한다.
    private void OnStartPressed()
    {
        // 인트로 중에는 건너뛴다.
        if (!IsIntroComplete)
        {
            // 인트로의 마지막 상태를 적용한다.
            SkipIntro();
            // 같은 입력으로 로비에 진입하지 않는다.
            return;
        }

        // 로딩 중에는 요청을 막는다.
        if (CanStart)
        {
            // 로비 씬 로딩을 요청한다.
            GameManager.Instance.StartAsyncLoad(SceneType.Lobby);
        }
    }

    public void SkipIntro() => _intro.SkipIntro();

    // 인트로가 끝나면 로비 진입을 허용한다.
    private void OnIntroCompleted()
    {
        CanStart = true;
        _loading.ShowPrompt();
    }

    /// <summary>
    /// 로딩 중 시작 입력을 막고 진행률을 표시한다.
    /// </summary>
    /// <param name="progress">로딩 진행 비율</param>
    public void SetProgress(float progress)
    {
        CanStart = false;
        _loading.SetProgress(progress);
    }

    // 로딩 실패 후 다시 시작할 수 있게 한다.
    public void ShowRetry()
    {
        _loading.ShowRetry();
        CanStart = true;
    }

    /// <summary>
    /// 페이드 연출을 요청한다.
    /// </summary>
    /// <param name="alpha">목표 불투명도</param>
    /// <returns>페이드 완료를 기다리는 코루틴</returns>
    public IEnumerator FadeTo(float alpha) => _titleFade.FadeTo(alpha);
}
