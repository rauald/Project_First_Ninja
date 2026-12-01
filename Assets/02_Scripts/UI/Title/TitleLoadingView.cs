using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TitleLoadingView : MonoBehaviour
{
    // 실패 안내 문구
    [SerializeField] private TextMeshProUGUI _status;
    // PC 시작 안내
    [SerializeField] private GameObject _desktopPrompt;
    // 모바일 시작 안내
    [SerializeField] private GameObject _mobilePrompt;
    // 진행률 막대 이미지
    [SerializeField] private Image _fill;
    // 진행률 수치 문구
    [SerializeField] private TextMeshProUGUI _percentage;
    // 현재 플랫폼의 시작 안내
    private GameObject _prompt;

    // 시작 안내와 진행률을 숨긴다.
    public void ResetView()
    {
        // 실패 문구를 숨긴다.
        _status.gameObject.SetActive(false);
        // PC 안내를 숨긴다.
        _desktopPrompt.SetActive(false);
        // 모바일 안내를 숨긴다.
        _mobilePrompt.SetActive(false);
        // 현재 플랫폼용 안내를 저장한다.
        _prompt = Application.isMobilePlatform ? _mobilePrompt : _desktopPrompt;
        // 진행률 막대를 숨긴다.
        gameObject.SetActive(false);
    }

    // 시작 안내를 표시한다.
    public void ShowPrompt() => _prompt.SetActive(true);

    /// <summary>
    /// 로딩 진행률을 표시한다.
    /// </summary>
    /// <param name="progress">로딩 진행 비율</param>
    public void SetProgress(float progress)
    {
        // 실패 문구를 숨긴다.
        _status.gameObject.SetActive(false);
        // 시작 안내를 숨긴다.
        _prompt.SetActive(false);
        // 진행률 막대를 켠다.
        gameObject.SetActive(true);
        // 비율의 상하한을 제한한다.
        float clampedProgress = Mathf.Clamp01(progress);
        // 막대 채움 비율을 적용한다.
        _fill.fillAmount = clampedProgress;
        // 진행률을 백분율로 표시한다.
        _percentage.text = $"{Mathf.RoundToInt(clampedProgress * 100f)}%";
    }

    // 실패 문구와 재시작 안내를 표시한다.
    public void ShowRetry()
    {
        _status.text = "Loading failed. Click or tap to retry.";
        _status.gameObject.SetActive(true);
        gameObject.SetActive(false);
        ShowPrompt();
    }
}
