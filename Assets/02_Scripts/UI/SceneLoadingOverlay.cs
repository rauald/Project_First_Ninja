using UnityEngine;
using UnityEngine.UI;

// 씬 전환 동안 화면을 덮고 실제 시간으로 표시를
// 회전시킨다.
internal sealed class SceneLoadingOverlay : MonoBehaviour
{
    // backdrop
    [SerializeField] private Image _backdrop;
    // spinner
    [SerializeField] private RectTransform _spinner;
    // spinner 이미지
    [SerializeField] private Image _spinnerImage;
    // spinner Spokes
    [SerializeField] private GameObject _spinnerSpokes;

    // 초기 Spinner 회전
    private Quaternion _initialSpinnerRotation;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        _initialSpinnerRotation = _spinner.localRotation;
    }

    /// <summary>
    /// 씬 로딩 오버레이 표시
    /// </summary>
    /// <param name="artwork">
    /// artwork
    /// </param>
    internal void Show(SceneLoadingArtwork artwork)
    {
        // 계산값 같음 계산값 그리고 계산값 다름 계산값 그리고
        // artwork Backdrop 다름 빈 참조 확인
        if (_backdrop.sprite == null && artwork != null && artwork.Backdrop != null)
        {
            // backdrop 스프라이트에 artwork
            // Backdrop 설정
            _backdrop.sprite = artwork.Backdrop;
        }
        // 게임 객체 활성 상태 설정
        _backdrop.gameObject.SetActive(_backdrop.sprite != null);

        // spinner 이미지 스프라이트 같음 빈 참조 그리고
        // artwork 다름 빈 참조 확인
        if (_spinnerImage.sprite == null && artwork != null)
        {
            // spinner 이미지 스프라이트에 artwork
            // Spinner 설정
            _spinnerImage.sprite = artwork.Spinner;
        }

        // Spinner 여부
        bool hasSpinner = _spinnerImage.sprite != null;
        // spinner 이미지 활성화에 보유 Spinner 설정
        _spinnerImage.enabled = hasSpinner;
        // spinner Spokes 활성 상태 설정
        _spinnerSpokes.SetActive(!hasSpinner);
        // 게임 객체 활성화
        gameObject.SetActive(true);
        // spinner 로컬 회전에 초기 Spinner 회전
        // 설정
        _spinner.localRotation = _initialSpinnerRotation;
    }

    // 씬 로딩 오버레이 매 프레임 갱신
    private void Update()
    {
        _spinner.Rotate(0f, 0f, -310f * Time.unscaledDeltaTime);
    }
}
