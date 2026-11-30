using System;
using System.Globalization;

public static class CurrencyFormatter
{
    /// <summary>
    /// 재화 수량을 단위가 붙은 문자열로 변환
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <returns>
    /// 단위를 포함한 재화 표시 문자열
    /// </returns>
    public static string Format(long amount)
    {
        // 재화 수량의 절댓값
        decimal magnitude = Math.Abs((decimal)amount);
        // 단위 축약이 필요 없는지 확인
        if (magnitude < 1_000)
        {
            // 문자열 변환 반환
            return amount.ToString(CultureInfo.InvariantCulture);
        }

        // 식의 값에 길이별 값 선택 설정
        // 나누는값 추출 값
        // 단위 추출 값
        var (divisor, suffix) = magnitude switch
        {
            // 1_000_000_000 단위의 c 접미사 사용
            >= 1_000_000_000 => (1_000_000_000, "c"),
            // 1_000_000 단위의 b 접미사 사용
            >= 1_000_000 => (1_000_000, "b"),
            // 1_000 단위의 a 접미사 사용
            _ => (1_000, "a")
        // 이어진 식을 마무리
        };
        // 소수 둘째 자리까지 버린 표시 수량
        decimal value = Math.Truncate((decimal)amount / divisor * 100) / 100;
        // 문자열 변환 더하기 단위 반환
        return value.ToString("0.##", CultureInfo.InvariantCulture) + suffix;
    }
}
