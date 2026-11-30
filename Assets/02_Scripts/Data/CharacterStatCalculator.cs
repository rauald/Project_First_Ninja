using System;

internal sealed class CharacterStatCalculator
{
    // 조회 표 콜백
    private readonly Func<string, CsvTable> _getTable;

    /// <summary>
    /// 캐릭터 스탯 계산기 초기화
    /// </summary>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    public CharacterStatCalculator(Func<string, CsvTable> getTable)
    {
        _getTable = getTable;
    }

    /// <summary>
    /// 스탯목록 조회
    /// </summary>
    /// <param name="characters">
    /// 캐릭터목록
    /// </param>
    /// <param name="state">
    /// 상태
    /// </param>
    /// <returns>
    /// 스탯목록
    /// </returns>
    public int[] GetStats(CsvTable characters, CharacterProgressData state)
    {
        // ID
        int id = state.CharacterId;
        // 스탯목록
        int[] stats = { characters.GetInt(id, 8), characters.GetInt(id, 9), characters.GetInt(id, 10) };
        // 반대 상태 여부 사용가능 확인
        if (!state.IsAvailable)
        {
            // 스탯목록 반환
            return stats;
        }

        // birth 순위
        int birthRank = characters.GetInt(id, 3);
        // levels
        CsvTable levels = _getTable("CharacterLevelUpData");
        // 구간은 성장 전 레벨을 기준으로 한다. 1레벨 기본
        // 능력치에 완료한 성장만 더한다.
        // 레벨
        for (int level = 1; level < state.Level; level++)
        {
            // 행 순회 항목
            foreach (int row in levels.GetIds())
            {
                // 계산값 같음 계산값 그리고 계산값 이하 계산값 그리고
                // 레벨 이하 levels 정수 열 조회 확인
                if (levels.GetInt(row, 0) == birthRank && levels.GetInt(row, 1) <= level && level <= levels.GetInt(row, 2))
                {
                    // 스탯목록 추가
                    AddStats(stats, levels, row, 3);
                    // 현재 반복 또는 분기 종료
                    break;
                }
            }
        }

        // 성장 스탯목록 추가
        AddGrowthStats(stats, "CharacterStarUpData", birthRank, state.Stars);
        // 성장 스탯목록 추가
        AddGrowthStats(stats, "CharacterRankUpData", birthRank, state.Rank);
        // 스탯목록 반환
        return stats;
    }

    /// <summary>
    /// 성장 스탯목록 추가
    /// </summary>
    /// <param name="stats">
    /// 스탯목록
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="birthRank">
    /// 생성시점 순위
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void AddGrowthStats(int[] stats, string name, int birthRank, int count)
    {
        // 표
        CsvTable table = _getTable(name);
        // 행 순회 항목
        foreach (int row in table.GetIds())
        {
            if (table.GetInt(row, 0) == birthRank && table.GetInt(row, 1) < count)
            {
                AddStats(stats, table, row, 2);
            }
        }
    }

    /// <summary>
    /// 스탯목록 추가
    /// </summary>
    /// <param name="stats">
    /// 스탯목록
    /// </param>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="row">
    /// 행
    /// </param>
    /// <param name="firstField">
    /// 첫 열
    /// </param>
    private static void AddStats(int[] stats, CsvTable table, int row, int firstField)
    {
        // 반복인덱스
        for (int i = 0; i < stats.Length; i++)
        {
            stats[i] += table.GetInt(row, firstField + i);
        }
    }
}
