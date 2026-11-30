using UnityEngine;
using Screen = UnityEngine.Device.Screen;

[RequireComponent(typeof(RectTransform))]
public sealed class SafeAreaLayout : MonoBehaviour
{
    // 위 레터박스
    [SerializeField] private RectTransform _topLetterbox;
    // 아래 레터박스
    [SerializeField] private RectTransform _bottomLetterbox;
    // 왼쪽 레터박스
    [SerializeField] private RectTransform _leftLetterbox;
    // 오른쪽 레터박스
    [SerializeField] private RectTransform _rightLetterbox;

    // 배치
    private RectTransform _layout;
    // 화면 크기
    private Vector2Int _screenSize;
    // 안전영역
    private Rect _safeArea;
    // 캔버스 크기
    private Vector2 _canvasSize;

    // 안전 영역 배치 활성화 처리
    private void OnEnable()
    {
        _layout = GetComponent<RectTransform>();
        _screenSize = Vector2Int.zero;
        UpdateLayout();
    }

    // 안전 영역 배치 프레임 후반 갱신
    private void LateUpdate()
    {
        UpdateLayout();
    }

    // 배치 갱신
    private void UpdateLayout()
    {
        // 크기
        Vector2Int size = new(Screen.width, Screen.height);
        // 영역
        Rect area = Screen.safeArea;
        // 캔버스 크기
        Vector2 canvasSize = ((RectTransform)_layout.parent).rect.size;
        // 계산값 또는 계산값 또는 계산값 이하 계산값 또는
        // 계산값 그리고 계산값 확인
        if (size.x <= 0 || size.y <= 0 || area.width <= 0 || area.height <= 0
            // 계산값 그리고 계산값 그리고 계산값 같음 계산값도
            // 대안으로 검사
            || (size == _screenSize && area == _safeArea && canvasSize == _canvasSize))
        {
            // 함수 실행 종료
            return;
        }

        // 중앙 고정 앵커를 유지하고 Canvas 단위의 위치와
        // 크기만 계산한다.
        // fitted 영역
        Rect fittedArea = GetContentRect(size, area);
        // 비율 벡터
        Vector2 scale = new(canvasSize.x / size.x, canvasSize.y / size.y);
        // 배치 크기 프레임경과시간에 비율 벡터 2 설정
        _layout.sizeDelta = Vector2.Scale(fittedArea.size, scale);
        // 배치 anchored 위치에 비율 벡터 2 설정
        _layout.anchoredPosition = Vector2.Scale(fittedArea.center - (Vector2)size * 0.5f, scale);

        // 위
        float top = (size.y - fittedArea.yMax) * scale.y;
        // 아래
        float bottom = fittedArea.yMin * scale.y;
        // 왼쪽
        float left = fittedArea.xMin * scale.x;
        // 오른쪽
        float right = (size.x - fittedArea.xMax) * scale.x;
        // 추가 너비
        float extraWidth = canvasSize.x - _layout.sizeDelta.x;
        // 레터박스 설정
        SetLetterbox(_topLetterbox, new Vector2(-_layout.anchoredPosition.x, top * 0.5f), new Vector2(extraWidth, top));
        // 레터박스 설정
        SetLetterbox(_bottomLetterbox, new Vector2(-_layout.anchoredPosition.x, -bottom * 0.5f), new Vector2(extraWidth, bottom));
        // 레터박스 설정
        SetLetterbox(_leftLetterbox, new Vector2(-left * 0.5f, 0f), new Vector2(left, 0f));
        // 레터박스 설정
        SetLetterbox(_rightLetterbox, new Vector2(right * 0.5f, 0f), new Vector2(right, 0f));

        // 화면 크기에 크기 설정
        _screenSize = size;
        // 안전영역에 영역 설정
        _safeArea = area;
        // 캔버스 크기에 캔버스 크기 설정
        _canvasSize = canvasSize;
    }

    /// <summary>
    /// 콘텐츠 사각영역 조회
    /// </summary>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="safeArea">
    /// 안전영역
    /// </param>
    /// <returns>
    /// 콘텐츠 사각영역
    /// </returns>
    private static Rect GetContentRect(Vector2Int size, Rect safeArea)
    {
        // REFERENCE 화면비
        const float REFERENCE_ASPECT = 1080f / 1920f;
        // 너비
        float width = Mathf.Min(safeArea.width, safeArea.height * REFERENCE_ASPECT);
        // 높이
        float height = Mathf.Min(safeArea.height, safeArea.width / REFERENCE_ASPECT);
        // 왼쪽
        float left = Mathf.Clamp((size.x - width) * 0.5f, safeArea.xMin, safeArea.xMax - width);
        // 아래
        float bottom = Mathf.Clamp((size.y - height) * 0.5f, safeArea.yMin, safeArea.yMax - height);
        // 사각영역 생성 반환
        return new Rect(left, bottom, width, height);
    }

    /// <summary>
    /// 레터박스 설정
    /// </summary>
    /// <param name="strip">
    /// strip
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    private static void SetLetterbox(RectTransform strip, Vector2 position, Vector2 size)
    {
        if (strip == null)
        {
            return;
        }

        strip.anchoredPosition = position;
        strip.sizeDelta = size;
    }
}
