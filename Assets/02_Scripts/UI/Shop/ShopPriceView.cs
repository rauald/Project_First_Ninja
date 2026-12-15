using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopPriceView : MonoBehaviour
{
    // 뽑기 버튼목록
    [SerializeField] private Button[] _drawButtons;
    // 교환 버튼목록
    [SerializeField] private Button[] _exchangeButtons;
    // 상품 Prices 배열
    [Tooltip("이미지로 제목을 표시하는 버튼의 가격을 뽑기, 교환 순서로 연결합니다.")]
    [SerializeField] private TextMeshProUGUI[] _offerPrices;

    // 현재 상점 데이터 서비스
    private ShopService Shop => GameManager.Instance.Shop;
    // 교환 상품별 금자 수량
    private static readonly int[] EXCHANGE_COUNTS = { 1, 10, 100 };

    /// <summary>
    /// 상품 순서에 따른 교환 수량을 읽는다.
    /// </summary>
    /// <param name="index">교환 상품 순서</param>
    /// <returns>한 번에 교환하는 금자 수량</returns>
    internal static int GetExchangeCount(int index) => EXCHANGE_COUNTS[index];

    // 상점 갱신
    public void RefreshPrices()
    {
        // 반복인덱스 미만 뽑기 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _drawButtons.Length; i++)
        {
            // Premium 여부
            bool isPremium = i < 2;
            // 개수
            int count = i % 2 == 0 ? 1 : 10;
            // 상품 설정
            SetOffer(_drawButtons[i], _offerPrices[i], Shop.GetDrawCost(isPremium, count));
        }

        // 반복인덱스 미만 교환 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _exchangeButtons.Length; i++)
        {
            // 개수
            int count = EXCHANGE_COUNTS[i];
            // 상품 설정
            SetOffer(_exchangeButtons[i], _offerPrices[_drawButtons.Length + i],
                // 교환 비용 조회 인수 전달
                Shop.GetExchangeCost(count));
        }
    }

    /// <summary>
    /// 상품 설정
    /// </summary>
    /// <param name="button">
    /// 버튼
    /// </param>
    /// <param name="priceLabel">
    /// 가격 문구
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    private static void SetOffer(Button button, TextMeshProUGUI priceLabel, long cost)
    {
        button.interactable = cost > 0;
        priceLabel.text = cost > 0 ? $"{cost:N0}" : "가격 미설정";
    }
}
