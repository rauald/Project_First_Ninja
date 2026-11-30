using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageCardView : MonoBehaviour
{
    // 버튼
    [SerializeField] private Button _button;
    // 번호
    [SerializeField] private TextMeshProUGUI _number;
    // 스테이지 이름
    [SerializeField] private TextMeshProUGUI _stageName;
    // 전장 Preview
    [SerializeField] private Image _mapPreview;
    // 비우기 Badge
    [SerializeField] private GameObject _clearBadge;
    // 잠금 오버레이
    [SerializeField] private GameObject _lockedOverlay;

    // 스테이지 ID
    private int _stageId;
    // 시점 Select 콜백
    private Action<int> _onSelect;

    /// <summary>
    /// 스테이지 카드 표시 객체 연결
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="stageName">
    /// 스테이지 이름
    /// </param>
    /// <param name="preview">
    /// 미리보기 스프라이트
    /// </param>
    /// <param name="canEnter">
    /// 입장 여부
    /// </param>
    /// <param name="hasCleared">
    /// 완료된 여부
    /// </param>
    /// <param name="onSelect">
    /// 시점 선택 콜백
    /// </param>
    public void Bind(int id, string stageName, Sprite preview, bool canEnter, bool hasCleared, Action<int> onSelect)
    {
        // 스테이지 ID에 ID 설정
        _stageId = id;
        // 시점 Select에 시점 Select 설정
        _onSelect = onSelect;
        // 번호 문구에 문자열 변환 설정
        _number.text = id.ToString();
        // 스테이지 이름 문구에 스테이지 이름 설정
        _stageName.text = stageName;
        // 전장 Preview 스프라이트에 preview 설정
        _mapPreview.sprite = preview;
        // 전장 Preview 활성화에 preview 다름 빈
        // 참조 설정
        _mapPreview.enabled = preview != null;
        // 버튼 interactable에 가능 Enter 설정
        _button.interactable = canEnter;
        // 비우기 Badge 활성 상태 설정
        _clearBadge.SetActive(hasCleared);
        // 잠금 오버레이 활성 상태 설정
        _lockedOverlay.SetActive(!canEnter);
    }

    // 스테이지 변환
    public void SelectStage() => _onSelect?.Invoke(_stageId);
}
