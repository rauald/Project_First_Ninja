using System.Globalization;

internal sealed class ShopPriceTable
{
    // defaults
    private readonly CsvTable _defaults;

    /// <summary>
    /// 상점 가격 표 초기화
    /// </summary>
    /// <param name="defaults">
    /// defaults
    /// </param>
    public ShopPriceTable(CsvTable defaults)
    {
        _defaults = defaults;
    }

    /// <summary>
    /// 뽑기 비용 조회
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 뽑기 비용
    /// </returns>
    public long GetDrawCost(bool isPremium, int count)
    {
        return count switch
        {
            1 => GetValue(isPremium ? 6 : 4),
            10 => GetValue(isPremium ? 7 : 5),
            _ => 0
        };
    }

    /// <summary>
    /// 교환 비용 조회
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 교환 비용
    /// </returns>
    public long GetExchangeCost(int count)
    {
        return count switch { 1 => GetValue(1), 10 => GetValue(2), 100 => GetValue(3), _ => 0 };
    }

    /// <summary>
    /// 값 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 값
    /// </returns>
    private long GetValue(int id)
    {
        return _defaults.Contains(id)
            // 값 추출 값
            && long.TryParse(_defaults.GetString(id, 0), NumberStyles.None, CultureInfo.InvariantCulture, out long value)
            ? value : 0;
    }
}
