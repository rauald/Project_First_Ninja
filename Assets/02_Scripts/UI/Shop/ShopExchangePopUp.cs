using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopExchangePopUp : MonoBehaviour
{
    // 교환 버튼목록
    [SerializeField] private Button[] _exchangeButtons;
    // 교환 팝업
    [SerializeField] private GameObject _exchangePopup;
    // 교환 Quantity
    [SerializeField] private TextMeshProUGUI _exchangeQuantity;
    // 교환 Summary
    [SerializeField] private TextMeshProUGUI _exchangeSummary;
    // 교환 최소
    [SerializeField] private Button _exchangeMin;
    // 교환 Decrease
    [SerializeField] private Button _exchangeDecrease;
    // 교환 Increase
    [SerializeField] private Button _exchangeIncrease;
    // 교환 최대
    [SerializeField] private Button _exchangeMax;
    // 교환 확인
    [SerializeField] private Button _exchangeConfirm;
    // 교환 Cancel
    [SerializeField] private Button _exchangeCancel;
    // 교환 상품
    private int _exchangeOffer;
    // 교환 Repetitions
    private int _exchangeRepetitions;

    // 현재 상점 데이터 서비스
    private ShopService Shop => GameManager.Instance.Shop;
    // 거래 이후 상점을 갱신할 동작
    private System.Action _refreshShop;

    /// <summary>
    /// 교환 상품과 수량 버튼을 연결한다.
    /// </summary>
    /// <param name="refreshShop">거래 후 갱신 동작</param>
    public void Initialize(System.Action refreshShop)
    {
        // 교환 완료 후 호출할 동작
        _refreshShop = refreshShop;
        // 수량별 교환 상품을 순회한다.
        for (int i = 0; i < _exchangeButtons.Length; i++)
        {
            // 이 버튼이 교환할 금자 단위
            int count = ShopPriceView.GetExchangeCount(i);
            // 클릭 시 수량 선택을 연다.
            _exchangeButtons[i].onClick.AddListener(() => OpenExchange(count));
        }

        // 최소 수량을 선택한다.
        _exchangeMin.onClick.AddListener(() => SetExchangeRepetitions(1));
        // 수량을 하나 줄인다.
        _exchangeDecrease.onClick.AddListener(() => SetExchangeRepetitions(_exchangeRepetitions - 1));
        // 수량을 하나 늘린다.
        _exchangeIncrease.onClick.AddListener(() => SetExchangeRepetitions(_exchangeRepetitions + 1));
        // 보유량 내에서 최대치를 선택한다.
        _exchangeMax.onClick.AddListener(() => SetExchangeRepetitions(Shop.GetMaxExchangeRepetitions(_exchangeOffer)));
        // 교환을 확정한다.
        _exchangeConfirm.onClick.AddListener(ConfirmExchange);
        // 수량 선택을 닫는다.
        _exchangeCancel.onClick.AddListener(CloseExchange);
    }

    /// <summary>
    /// 교환 열기
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    private void OpenExchange(int count)
    {
        _exchangeOffer = count;
        SetExchangeRepetitions(1);
        _exchangePopup.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(_exchangeCancel.gameObject);
    }

    /// <summary>
    /// 교환 반복횟수 설정
    /// </summary>
    /// <param name="repetitions">
    /// 반복횟수
    /// </param>
    private void SetExchangeRepetitions(int repetitions)
    {
        // 최대
        int max = Shop.GetMaxExchangeRepetitions(_exchangeOffer);
        // 교환 Repetitions에 제한 설정
        _exchangeRepetitions = Mathf.Clamp(repetitions, 1, Mathf.Max(1, max));
        // 비용
        long cost = Shop.GetExchangeCost(_exchangeOffer, _exchangeRepetitions);
        // 교환 Quantity 문구에 문자열 변환 설정
        _exchangeQuantity.text = _exchangeRepetitions.ToString();
        // 교환 Summary 문구에 최대 초과 0에 따라 값
        // 선택 설정
        _exchangeSummary.text = max > 0
            // 조건이 참일 때 사용할 값
            ? $"은자 {cost:N0} → 금자 {_exchangeOffer * _exchangeRepetitions:N0}개"
            // 조건이 거짓일 때 사용할 값
            : "은자가 부족합니다.";
        // 교환 최소 interactable에 교환
        // Decrease interactable 설정값 교환
        // Repetitions 초과 1 설정
        _exchangeMin.interactable = _exchangeDecrease.interactable = _exchangeRepetitions > 1;
        // 교환 Increase interactable에 교환
        // 최대 interactable 설정값 교환
        // Repetitions 미만 최대 설정
        _exchangeIncrease.interactable = _exchangeMax.interactable = _exchangeRepetitions < max;
        // 교환 확인 interactable에 최대 초과 0 설정
        _exchangeConfirm.interactable = max > 0;
    }

    // 확인 교환
    private void ConfirmExchange()
    {
        CloseExchange();
        // 메시지 추출 값
        Shop.TryExchange(_exchangeOffer, _exchangeRepetitions, out string message);
        _refreshShop();
        UIManager.Instance.PopUp.ShowNotice(message);
    }

    // 교환 닫기
    public void CloseExchange()
    {
        _exchangePopup.SetActive(false);
    }
}
