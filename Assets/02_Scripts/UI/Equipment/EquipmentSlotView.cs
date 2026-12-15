using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentSlotView : MonoBehaviour
{
    // 아이콘
    [SerializeField] private Image _icon;
    // 순위
    [SerializeField] private Image _rank;
    // 문구
    [SerializeField] private TextMeshProUGUI _label;
    // 장착된 Badge
    [SerializeField] private GameObject _equippedBadge;
    // special Badge
    [SerializeField] private GameObject _specialBadge;
    // 선택 문구
    [SerializeField] private TextMeshProUGUI _selectionLabel;

    private EquipmentWindow _window;
    private EquipmentInstanceData _item;

    internal void BindClick(EquipmentWindow window, EquipmentInstanceData item)
    {
        _window = window;
        _item = item;
    }

    public void ClickEquipment()
    {
        if (_item != null)
        {
            _window.SelectEquipment(_item);
        }
    }

    /// <summary>
    /// 장비 슬롯 표시 객체 그리기
    /// </summary>
    /// <param name="icon">
    /// 아이콘 스프라이트
    /// </param>
    /// <param name="rank">
    /// 순위 스프라이트
    /// </param>
    /// <param name="label">
    /// 문구
    /// </param>
    /// <param name="isEquipped">
    /// 장착된 여부
    /// </param>
    /// <param name="isSpecial">
    /// 특수 여부
    /// </param>
    /// <param name="selection">
    /// 선택
    /// </param>
    internal void Render(Sprite icon, Sprite rank, string label, bool isEquipped, bool isSpecial, string selection)
    {
        // 스프라이트 설정
        SetSprite(_icon, icon);
        // 스프라이트 설정
        SetSprite(_rank, rank);
        // 문구 다름 빈 참조 확인
        if (_label != null)
        {
            // 문구 문구에 아이콘 같음 빈 참조에 따라 값 선택 설정
            _label.text = icon == null ? label : "";
        }
        // 장착된 Badge 다름 빈 참조 확인
        if (_equippedBadge != null)
        {
            // 장착된 Badge 활성 상태 설정
            _equippedBadge.SetActive(isEquipped);
        }
        // special Badge 다름 빈 참조 확인
        if (_specialBadge != null)
        {
            // special Badge 활성 상태 설정
            _specialBadge.SetActive(isSpecial);
        }
        // 선택 문구 다름 빈 참조 확인
        if (_selectionLabel != null)
        {
            // 선택 문구 문구에 선택 설정
            _selectionLabel.text = selection;
            // 게임 객체 활성 상태 설정
            _selectionLabel.transform.parent.gameObject.SetActive(selection.Length > 0);
        }
    }

    /// <summary>
    /// 스프라이트 설정
    /// </summary>
    /// <param name="image">
    /// 이미지
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    private static void SetSprite(Image image, Sprite sprite)
    {
        if (image != null)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
    }
}
