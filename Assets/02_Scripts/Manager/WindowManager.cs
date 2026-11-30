using System.Collections;
using UnityEngine;

public sealed class WindowManager : MonoBehaviour
{
    // windows 배열
    [SerializeField] private GameObject[] _windows = new GameObject[(int)WindowType.Max];
    // slide 지속시간
    [SerializeField, Min(0f)] private float _slideDuration = 0.35f;
    // 입력 그룹
    [SerializeField] private CanvasGroup _inputGroup;

    // 현재
    private GameObject _current;
    // Sliding 여부
    private bool _isSliding;

    // 로비 준비
    internal void PrepareLobby()
    {
        _windows[(int)WindowType.Equipment].GetComponent<EquipmentWindow>().PrepareInventorySlots();
    }

    /// <summary>
    /// 창 매니저 열기
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    public void Open(WindowType type)
    {
        // 인덱스
        int index = (int)type;
        // 여부 Sliding 또는 계산값 미만 계산값 또는
        // 인덱스 이상 windows 길이 확인
        if (_isSliding || index < 0 || index >= _windows.Length)
        {
            // 함수 실행 종료
            return;
        }

        // 창
        GameObject window = _windows[index];
        // 창 같음 빈 참조 또는 창 같음 현재 확인
        if (window == null || window == _current)
        {
            // 함수 실행 종료
            return;
        }

        // 이전 유형
        WindowType previousType = (WindowType)System.Array.IndexOf(_windows, _current);
        // 항목 방향
        Vector2 entryDirection = GetEntryDirection(previousType, type);
        // 메뉴 인덱스 조회 이상 0 그리고 메뉴 인덱스 조회
        // 이상 0 확인
        if (GetMenuIndex(type) >= 0 && GetMenuIndex(previousType) >= 0)
        {
            // 소리 매니저 인스턴스 존재 시 확인 재생
            SoundManager.Instance?.PlayConfirm();
        }
        // 현재 다름 빈 참조 그리고 항목 방향 다름 벡터 2
        // zero 확인
        if (_current != null && entryDirection != Vector2.zero)
        {
            // Coroutine 시작
            StartCoroutine(SlideToWindow(window, entryDirection));
            // 함수 실행 종료
            return;
        }

        // 현재 다름 빈 참조 확인
        if (_current != null)
        {
            // 현재 비활성화
            _current.SetActive(false);
        }

        // 현재에 창 설정
        _current = window;
        // 현재 활성화
        _current.SetActive(true);
        // 현재 컴포넌트 조회 존재 시 화면 초기화
        _current.GetComponent<IWindowable>()?.ResetUI();
    }

    /// <summary>
    /// 항목 방향 조회
    /// </summary>
    /// <param name="previous">
    /// 이전
    /// </param>
    /// <param name="next">
    /// 다음
    /// </param>
    /// <returns>
    /// 항목 방향
    /// </returns>
    private static Vector2 GetEntryDirection(WindowType previous, WindowType next)
    {
        // 이전 인덱스
        int previousIndex = GetMenuIndex(previous);
        // 다음 인덱스
        int nextIndex = GetMenuIndex(next);
        // 이전 인덱스 미만 0 또는 다음 인덱스 미만 0 확인
        if (previousIndex < 0 || nextIndex < 0)
        {
            // 벡터 2 zero 반환
            return Vector2.zero;
        }

        // 다음 인덱스 다름 이전 인덱스 확인
        if (nextIndex != previousIndex)
        {
            // 다음 인덱스 미만 이전 인덱스에 따라 값 선택 반환
            return nextIndex < previousIndex ? Vector2.left : Vector2.right;
        }

        // 로비와 던전은 같은 중앙 메뉴다. 두 화면 사이에는
        // 세로 전환을 유지한다.
        if (previous == WindowType.Lobby && next == WindowType.StageSelect)
        {
            // 벡터 2 아래 반환
            return Vector2.down;
        }

        // 이전 같음 창 유형 스테이지 Select 그리고 다음
        // 같음 창 유형 로비 확인
        if (previous == WindowType.StageSelect && next == WindowType.Lobby)
        {
            // 벡터 2 위 반환
            return Vector2.up;
        }

        // 벡터 2 zero 반환
        return Vector2.zero;
    }

    /// <summary>
    /// 메뉴 인덱스 조회
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <returns>
    /// 메뉴 인덱스
    /// </returns>
    private static int GetMenuIndex(WindowType type)
    {
        // 유형별 값 선택 반환
        return type switch
        {
            // 0 선택
            WindowType.Shop => 0,
            // 1 선택
            WindowType.Equipment => 1,
            // 2 선택
            WindowType.Lobby or WindowType.StageSelect => 2,
            // 3 선택
            WindowType.Character => 3,
            // 4 선택
            WindowType.Talent => 4,
            // 음수 1 선택
            _ => -1
        // 이어진 식을 마무리
        };
    }

    /// <summary>
    /// Slide 끝 창
    /// </summary>
    /// <param name="window">
    /// 창
    /// </param>
    /// <param name="entryDirection">
    /// 항목 방향
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private IEnumerator SlideToWindow(GameObject window, Vector2 entryDirection)
    {
        // 여부 Sliding에 참 설정
        _isSliding = true;
        // 입력 그룹 blocks Raycasts에 거짓 설정
        _inputGroup.blocksRaycasts = false;
        // 입력 그룹 interactable에 거짓 설정
        _inputGroup.interactable = false;

        // 이전
        RectTransform previous = (RectTransform)_current.transform;
        // 다음
        RectTransform next = (RectTransform)window.transform;
        // 이전 시작점
        Vector2 previousOrigin = previous.anchoredPosition;
        // 다음 시작점
        Vector2 nextOrigin = next.anchoredPosition;
        // 캔버스
        RectTransform canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;

        // 진입 방향에 따라 전체 화면의 너비 또는 높이만큼
        // 이동한다.
        // 경과시간
        float elapsed = 0f;
        // 오프셋
        Vector2 offset = Vector2.Scale(entryDirection, canvas.rect.size);
        // 다음 anchored 위치에 다음 시작점 더하기 오프셋
        // 설정
        next.anchoredPosition = nextOrigin + offset;
        // 창 활성화
        window.SetActive(true);
        // 창 컴포넌트 조회 존재 시 화면 초기화
        window.GetComponent<IWindowable>()?.ResetUI();
        // 경과시간 미만 slide 지속시간 동안 반복
        while (elapsed < _slideDuration)
        {
            // 진행도
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / _slideDuration);
            // 오프셋에 비율 벡터 2 설정
            offset = Vector2.Scale(entryDirection, canvas.rect.size);
            // 이전 anchored 위치에 이전 시작점 빼기 오프셋
            // 곱하기 진행도 설정
            previous.anchoredPosition = previousOrigin - offset * progress;
            // 다음 anchored 위치에 다음 시작점 더하기 오프셋
            // 곱하기 계산값 설정
            next.anchoredPosition = nextOrigin + offset * (1f - progress);
            // 빈 참조까지 대기
            yield return null;
            // 경과시간에 unscaled 프레임경과시간 시간 추가
            elapsed += Time.unscaledDeltaTime;
        }

        // 오프셋에 비율 벡터 2 설정
        offset = Vector2.Scale(entryDirection, canvas.rect.size);
        // 이전 anchored 위치에 이전 시작점 빼기 오프셋
        // 설정
        previous.anchoredPosition = previousOrigin - offset;
        // 다음 anchored 위치에 다음 시작점 설정
        next.anchoredPosition = nextOrigin;
        // 현재 비활성화
        _current.SetActive(false);
        // 이전 anchored 위치에 이전 시작점 설정
        previous.anchoredPosition = previousOrigin;
        // 현재에 창 설정
        _current = window;
        // 입력 그룹 blocks Raycasts에 참 설정
        _inputGroup.blocksRaycasts = true;
        // 입력 그룹 interactable에 참 설정
        _inputGroup.interactable = true;
        // 여부 Sliding에 거짓 설정
        _isSliding = false;
    }
}
