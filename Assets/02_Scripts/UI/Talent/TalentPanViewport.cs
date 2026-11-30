using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class TalentPanViewport : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // 콘텐츠
    [SerializeField] private RectTransform _content;

    // 최소 벡터
    private Vector2 _minimum;
    // 최대 벡터
    private Vector2 _maximum;
    // 드래그 시작점
    private Vector2 _dragOrigin;
    // 포인터 시작점
    private Vector2 _pointerOrigin;
    // 포인터 ID
    private int? _pointerId;

    /// <summary>
    /// 위치 초기화
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="nodes">
    /// nodes
    /// </param>
    public void ResetPosition(Vector2 center, IReadOnlyList<TalentNodeView> nodes)
    {
        // 최소에 최대 설정값 음수 중심 설정
        _minimum = _maximum = -center;
        // node 순회 항목
        foreach (TalentNodeView node in nodes)
        {
            // 최소에 벡터 2 최솟값 설정
            _minimum = Vector2.Min(_minimum, -node.Position);
            // 최대에 벡터 2 최댓값 설정
            _maximum = Vector2.Max(_maximum, -node.Position);
        }

        // 포인터 ID에 빈 참조 설정
        _pointerId = null;
        // 콘텐츠 anchored 위치에 음수 중심 설정
        _content.anchoredPosition = -center;
    }

    /// <summary>
    /// 시작 드래그 이벤트 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_pointerId.HasValue || eventData.button != PointerEventData.InputButton.Left
            || !TryGetLocalPoint(eventData, eventData.pressPosition, out _pointerOrigin))
        {
            return;
        }

        _pointerId = eventData.pointerId;
        _dragOrigin = _content.anchoredPosition;
    }

    /// <summary>
    /// 포인터 드래그 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnDrag(PointerEventData eventData)
    {
        // 포인터 ID 다름 이벤트 데이터 포인터 ID 또는 반대
        // 로컬 지점 조회 시도 확인
        // 포인터 추출 값
        if (_pointerId != eventData.pointerId || !TryGetLocalPoint(eventData, eventData.position, out Vector2 pointer))
        {
            // 함수 실행 종료
            return;
        }

        // 위치
        Vector2 position = _dragOrigin + pointer - _pointerOrigin;
        // clamped 벡터
        Vector2 clamped = Vector2.Min(Vector2.Max(position, _minimum), _maximum);
        // 콘텐츠 anchored 위치에 clamped 설정
        _content.anchoredPosition = clamped;
        // 드래그 시작점에 clamped 설정
        _dragOrigin = clamped;
        // 포인터 시작점에 포인터 설정
        _pointerOrigin = pointer;
    }

    /// <summary>
    /// 끝 드래그 이벤트 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (_pointerId == eventData.pointerId)
        {
            _pointerId = null;
        }
    }

    /// <summary>
    /// 로컬 지점 조회 시도
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="local">
    /// 로컬 벡터 출력
    /// </param>
    /// <returns>
    /// 조회 로컬 지점 성공 여부
    /// </returns>
    private bool TryGetLocalPoint(PointerEventData eventData, Vector2 position, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, position, eventData.pressEventCamera, out local);
    }
}
