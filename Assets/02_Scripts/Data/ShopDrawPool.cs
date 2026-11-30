using System;
using System.Collections.Generic;

internal sealed class ShopDrawPool
{
    // 항목목록
    private readonly (int Id, int Weight)[] _entries;
    // 총합 가중치
    private readonly int _totalWeight;

    /// <summary>
    /// 상점 뽑기 풀 초기화
    /// </summary>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="equipment">
    /// 장비
    /// </param>
    public ShopDrawPool(CsvTable table, CsvTable equipment)
    {
        // 항목목록
        var entries = new List<(int Id, int Weight)>();
        // 총합 가중치
        int totalWeight = 0;
        // 행 순회 항목
        foreach (int row in table.GetIds())
        {
            // ID
            int id = table.GetInt(row, 0);
            // 가중치
            int weight = table.GetInt(row, 1);
            // 반대 장비 ID 포함여부 또는 가중치 미만 0 확인
            if (!equipment.Contains(id) || weight < 0)
            {
                // 오류를 예외로 전달
                throw new FormatException($"뽑기 데이터의 장비 ID 또는 가중치를 확인하세요. 행 ID {row}");
            }

            // 가중치 초과 0 확인
            if (weight > 0)
            {
                // 항목목록 여러 값을 묶음 추가
                entries.Add((id, weight));
                // 총합 가중치에 식의 값 설정
                totalWeight = checked(totalWeight + weight);
            }
        }

        // 총합 가중치 같음 0 확인
        if (totalWeight == 0)
        {
            // 오류를 예외로 전달
            throw new FormatException("뽑기 확률 데이터가 비어 있습니다.");
        }

        // 항목목록에 배열 변환 설정
        _entries = entries.ToArray();
        // 총합 가중치에 총합 가중치 설정
        _totalWeight = totalWeight;
    }

    /// <summary>
    /// 확률 조회
    /// </summary>
    /// <returns>
    /// 확률
    /// </returns>
    public (int Id, decimal Probability)[] GetOdds()
    {
        // 항목 입력
        return Array.ConvertAll(_entries, entry => (entry.Id, (decimal)entry.Weight / _totalWeight));
    }

    /// <summary>
    /// 상점 뽑기 풀 추첨
    /// </summary>
    /// <param name="random">
    /// 무작위
    /// </param>
    /// <returns>
    /// 상점 뽑기 풀 추첨 결과
    /// </returns>
    public int Draw(Random random)
    {
        // 추첨값
        int roll = random.Next(_totalWeight);
        // var 처리
        // ID 추출 값
        // 가중치 추출 값
        foreach (var (id, weight) in _entries)
        {
            // 추첨값에서 가중치 차감
            roll -= weight;
            // 추첨값 미만 0 확인
            if (roll < 0)
            {
                // ID 반환
                return id;
            }
        }

        // 오류를 예외로 전달
        throw new InvalidOperationException("뽑기 가중치 범위를 벗어났습니다.");
    }
}
