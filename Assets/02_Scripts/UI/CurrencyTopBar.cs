using TMPro;
using UnityEngine;

public sealed class CurrencyTopBar : MonoBehaviour
{
    // 보유 은자 표시
    [SerializeField] private TextMeshProUGUI _silver;
    // 보유 금자 표시
    [SerializeField] private TextMeshProUGUI _gold;

    /// <summary>
    /// 보유 재화를 상단바에 표시한다.
    /// </summary>
    /// <param name="silver">보유 은자 수량</param>
    /// <param name="gold">보유 금자 수량</param>
    public void Refresh(long silver, long gold)
    {
        _silver.text = CurrencyFormatter.Format(silver);
        _gold.text = CurrencyFormatter.Format(gold);
    }

    /// <summary>
    /// 화면의 공용 상단바를 찾는다.
    /// </summary>
    /// <param name="window">화면 루트 트랜스폼</param>
    /// <returns>하위 상단바 컴포넌트</returns>
    public static CurrencyTopBar Find(Transform window) => window.Find("TopBar").GetComponent<CurrencyTopBar>();
}
