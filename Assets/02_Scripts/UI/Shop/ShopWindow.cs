using UnityEngine;

public sealed class ShopWindow : MonoBehaviour, IWindowable
{
    // 상점 상품 가격 표시
    [SerializeField] private ShopPriceView _prices;
    // 장비 뽑기 요청과 결과 연결
    [SerializeField] private ShopDrawController _draw;
    // 금자 교환 팝업
    [SerializeField] private ShopExchangePopUp _exchange;
    // 장비 뽑기 확률 팝업
    [SerializeField] private ShopOddsPopUp _odds;

    // 상점 입력 동작을 연결한다.
    private void Awake()
    {
        _exchange.Initialize(RefreshShop);
        _odds.Initialize();
        _draw.Initialize(RefreshShop, _odds.CloseModal);
    }

    // 상점을 벗어나면 열린 연출을 닫는다.
    private void OnDisable()
    {
        _exchange.CloseExchange();
        _draw.Close();
    }

    // 상점 진입 시 팝업과 가격을 갱신한다.
    public void ResetUI()
    {
        UIManager.Instance.PopUp.Close();
        _exchange.CloseExchange();
        _odds.CloseModal();
        RefreshShop();
    }

    // 상단 재화와 상품 가격을 새로 표시한다.
    private void RefreshShop()
    {
        CharacterProgression characters = GameManager.Instance.Characters;
        CurrencyTopBar.Find(transform).Refresh(characters.GetAmount(0, 0), characters.GetAmount(0, 1));
        _prices.RefreshPrices();
    }

    // 공용 설정 팝업을 연다.
    public void OpenSettings() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
