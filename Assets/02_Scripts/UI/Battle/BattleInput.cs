using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public sealed class BattleInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    // 키보드와 게임패드 이동 바인딩 원본이다.
    // actions
    [SerializeField] private InputActionAsset _actions;
    // 터치 시작 지점에 나타나는 조이스틱 배경이다.
    // pad
    [SerializeField] private RectTransform _pad;
    // 이동 방향과 강도를 표시하는 손잡이다.
    // handle
    [SerializeField] private RectTransform _handle;

    // 전투 화면이 활성화된 동안 사용하는 이동 액션이다.
    // 이동
    private InputAction _move;
    // 조이스틱을 처음 누른 포인터만 추적한다.
    // 포인터
    private int? _pointer;
    // 조이스틱 반경을 기준으로 정규화한 이동 방향이다.
    // 터치 벡터
    private Vector2 _touch;

    // 터치와 물리 입력을 합치고 최대 이동 강도를 제한한다.
    // 방향
    public Vector2 Direction => Vector2.ClampMagnitude(_touch + (_move?.ReadValue<Vector2>() ?? Vector2.zero), 1f);

    // 화면을 열면 물리 입력을 활성화하고 조이스틱을 숨긴다.
    // 전투 입력 활성화 처리
    private void OnEnable()
    {
        _move = _actions == null ? CreateMoveAction() : _actions.FindAction("Player/Move", true).Clone();
        _move.Enable();
        ResetStick();
    }

    // 바인딩 에셋이 없을 때 방향키와 게임패드로 이동할 수
    // 있게 한다.
    /// <summary>
    /// 이동 동작 생성
    /// </summary>
    /// <returns>
    /// 이동 동작
    /// </returns>
    private static InputAction CreateMoveAction()
    {
        // 이동
        InputAction move = new("Move");
        // With
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow")
            // With 처리
            .With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow")
            // With 처리
            .With("Right", "<Keyboard>/rightArrow");
        // Binding 추가
        move.AddBinding("<Gamepad>/leftStick");
        // 이동 반환
        return move;
    }

    // 화면이 닫힐 때 복제한 입력과 터치 상태를 해제한다.
    // 전투 입력 비활성화 처리
    private void OnDisable()
    {
        _move?.Dispose();
        _move = null;
        ResetStick();
    }

    // 터치가 취소되는 포커스 전환에서는 포인터 상태를
    // 초기화한다.
    /// <summary>
    /// 앱 포커스 이벤트 처리
    /// </summary>
    /// <param name="hasFocus">
    /// 포커스 여부
    /// </param>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            ResetStick();
        }
    }

    // 짧게 움직여도 가상 조이스틱이 즉시 반응한다.
    /// <summary>
    /// 초기화 준비단계 드래그 이벤트 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    // 첫 터치 위치를 조이스틱의 중심으로 잡는다.
    /// <summary>
    /// 포인터 누름 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnPointerDown(PointerEventData eventData)
    {
        // 포인터 보유 값 또는 계산값 다름 계산값 또는 계산값
        // 그리고 계산값 확인
        if (_pointer.HasValue || eventData.button != PointerEventData.InputButton.Left
            // 계산값 그리고 계산값 그리고 계산값 다름 계산값도
            // 대안으로 검사
            // 입력 추출 값
            || (!Application.isEditor && eventData is ExtendedPointerEventData input
                // 입력도 검사
                && input.pointerType != UIPointerType.Touch))
        {
            // 함수 실행 종료
            return;
        }

        // 안전 영역의 부모 좌표계에서 터치 위치를 구한다.
        // 부모
        RectTransform parent = (RectTransform)_pad.parent;
        // 반대 화면 지점 끝 로컬 지점 안쪽 Rectangle
        // 확인
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
            // 이벤트 데이터 누름 이벤트 카메라 인수 전달
            // 중심 추출 값
            eventData.pressEventCamera, out Vector2 center))
        {
            // 함수 실행 종료
            return;
        }

        // 손을 댄 순간은 중립 입력이며 이후 드래그만 이동을
        // 발생시킨다.
        _pointer = eventData.pointerId;
        // pad 로컬 위치에 벡터 3 생성 설정
        _pad.localPosition = new Vector3(center.x, center.y, _pad.localPosition.z);
        // 게임 객체 활성화
        _pad.gameObject.SetActive(true);
    }

    // 해당 포인터의 변위를 읽고 조이스틱 반경 안에 손잡이를
    // 배치한다.
    /// <summary>
    /// 포인터 드래그 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnDrag(PointerEventData eventData)
    {
        // 포인터 다름 이벤트 데이터 포인터 ID 또는 반대 화면
        // 지점 끝 로컬 지점 안쪽 Rectangle 확인
        if (_pointer != eventData.pointerId
            // 반대 화면 지점 끝 로컬 지점 안쪽 Rectangle도
            // 대안으로 검사
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_pad, eventData.position,
                // 이벤트 데이터 누름 이벤트 카메라 인수 전달
                // 로컬 추출 값
                eventData.pressEventCamera, out Vector2 local))
        {
            // 함수 실행 종료
            return;
        }

        // 반경
        float radius = Mathf.Min(_pad.rect.width, _pad.rect.height) * .36f;
        // 터치에 길이 제한 설정
        _touch = Vector2.ClampMagnitude(local / Mathf.Max(1f, radius), 1f);
        // handle anchored 위치에 터치 곱하기 반경
        // 설정
        _handle.anchoredPosition = _touch * radius;
    }

    // 조이스틱을 조작 중인 손가락을 떼면 이동을 종료한다.
    /// <summary>
    /// 포인터 뗌 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (_pointer == eventData.pointerId)
        {
            ResetStick();
        }
    }

    // 포인터 소유권과 이동 방향을 초기화하고 조이스틱을
    // 숨긴다.
    // Stick 초기화
    public void ResetStick()
    {
        _pointer = null;
        _touch = Vector2.zero;
        _handle.anchoredPosition = Vector2.zero;
        _pad.gameObject.SetActive(false);
    }
}
