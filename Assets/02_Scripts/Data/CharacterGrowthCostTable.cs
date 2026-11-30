using System;
using System.Collections.Generic;

internal sealed class CharacterGrowthCostTable
{
    // 조회 표 콜백
    private readonly Func<string, CsvTable> _getTable;

    /// <summary>
    /// 캐릭터 성장 비용 표 초기화
    /// </summary>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    public CharacterGrowthCostTable(Func<string, CsvTable> getTable)
    {
        _getTable = getTable;
    }

    /// <summary>
    /// 성장 비용 조회
    /// </summary>
    /// <param name="characters">
    /// 캐릭터목록
    /// </param>
    /// <param name="state">
    /// 상태
    /// </param>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="cost">
    /// 비용 목록 출력
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 성장 비용 조회 여부
    /// </returns>
    public bool GetGrowthCost(CsvTable characters, CharacterProgressData state, CharacterGrowthType type,
        out List<CharacterMaterialData> cost, out string message)
    {
        // 비용에 목록 생성 설정
        cost = new List<CharacterMaterialData>();
        // 반대 상태 여부 사용가능 확인
        if (!state.IsAvailable)
        {
            // 메시지에 문자열 설정
            message = "아직 해금하지 않은 캐릭터입니다.";
            // 거짓 반환
            return false;
        }

        // 속성
        int element = characters.GetInt(state.CharacterId, 7);
        // 행
        int row;
        // 표
        CsvTable table;
        // 유형 분기
        switch (type)
        {
            // 캐릭터 성장 유형 레벨인 경우
            case CharacterGrowthType.Level:
                // 표에 표 조회 설정
                table = _getTable("CharacterLevelUpMaterialsData");
                // 행에 상태 레벨 설정
                row = state.Level;
                // 현재 반복 또는 분기 종료
                break;
            // 캐릭터 성장 유형 성급인 경우
            case CharacterGrowthType.Star:
                // 표에 표 조회 설정
                table = _getTable("CharacterStarUpMaterialsData");
                // 행에 계산값 곱하기 계산값 더하기 상태 성급 더하기 1
                // 설정
                row = element * 5 + state.Stars + 1;
                // 상태 성급 이상 5 확인
                if (state.Stars >= 5)
                {
                    // 메시지에 문자열 설정
                    message = "최대 성급입니다.";
                    // 거짓 반환
                    return false;
                }
                // 현재 반복 또는 분기 종료
                break;
            // 캐릭터 성장 유형 순위인 경우
            case CharacterGrowthType.Rank:
                // 표에 표 조회 설정
                table = _getTable("CharacterRankUpMaterialsData");
                // 행에 계산값 곱하기 계산값 더하기 상태 순위 더하기 1
                // 설정
                row = element * 3 + state.Rank + 1;
                // 상태 순위 이상 3 확인
                if (state.Rank >= 3)
                {
                    // 메시지에 문자열 설정
                    message = "최대 등급입니다.";
                    // 거짓 반환
                    return false;
                }
                // 현재 반복 또는 분기 종료
                break;
            // 일치하는 분기가 없을 때
            default:
                // 메시지에 문자열 설정
                message = "지원하지 않는 성장입니다.";
                // 거짓 반환
                return false;
        }

        // 반대 표 행 포함여부 확인
        if (!table.Contains(row))
        {
            // 메시지에 문자열 설정
            message = "최대 레벨입니다.";
            // 거짓 반환
            return false;
        }

        // 첫 열
        int firstField = type == CharacterGrowthType.Level ? 0 : 1;
        // 비용 비용 읽기 추가
        cost.Add(ReadCost(table, row, firstField));
        // 유형 같음 캐릭터 성장 유형 성급 확인
        if (type == CharacterGrowthType.Star)
        {
            // 비용 비용 읽기 추가
            cost.Add(ReadCost(table, row, firstField + 3));
        }

        // 메시지에 빈값 설정
        message = string.Empty;
        // 참 반환
        return true;
    }

    /// <summary>
    /// 비용 읽기
    /// </summary>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="row">
    /// 행
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <returns>
    /// 비용 읽기 결과
    /// </returns>
    private static CharacterMaterialData ReadCost(CsvTable table, int row, int field)
    {
        return new CharacterMaterialData
        {
            ItemType = table.GetInt(row, field),
            DetailType = table.GetInt(row, field + 1),
            Amount = table.GetInt(row, field + 2)
        };
    }
}
