using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct GrowthMaterialRow
{
    // 아이콘
    [SerializeField] private Image _icon;
    // 수량
    [SerializeField] private TextMeshProUGUI _amount;

    /// <summary>
    /// 성장 머티리얼 행 초기화
    /// </summary>
    /// <param name="icon">
    /// 아이콘
    /// </param>
    /// <param name="amount">
    /// 수량
    /// </param>
    public GrowthMaterialRow(Image icon, TextMeshProUGUI amount)
    {
        _icon = icon;
        _amount = amount;
    }

    /// <summary>
    /// 성장 머티리얼 행 표시
    /// </summary>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="owned">
    /// 보유
    /// </param>
    /// <param name="required">
    /// 필요
    /// </param>
    /// <param name="isCurrency">
    /// 재화 여부
    /// </param>
    public void Show(Sprite sprite, long owned, long required, bool isCurrency = false)
    {
        // 아이콘 스프라이트에 스프라이트 설정
        _icon.sprite = sprite;
        // 게임 객체 활성 상태 설정
        _icon.gameObject.SetActive(sprite != null);
        // 수량 문구에 여부 재화에 따라 값 선택 설정
        _amount.text = isCurrency
            // 조건이 참일 때 사용할 값
            ? $"{CurrencyFormatter.Format(owned)} / {CurrencyFormatter.Format(required)}"
            // 조건이 거짓일 때 사용할 값
            : $"{owned:N0} / {required:N0}";
        // 수량 색상에 보유 이상 필요에 따라 값 선택 설정
        _amount.color = owned >= required ? Color.white : new Color(1f, .3f, .3f);
        // 게임 객체 활성화
        _amount.gameObject.SetActive(true);
    }

    // 성장 머티리얼 행 숨기기
    public void Hide()
    {
        _icon.gameObject.SetActive(false);
        _amount.gameObject.SetActive(false);
    }
}
