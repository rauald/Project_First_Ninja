using System;
using EffectType = EquipmentInventory.EffectType;

internal sealed class EquipmentStatCalculator
{
    // definitions
    private readonly CsvTable _definitions;
    // 조회 장착된 콜백
    private readonly Func<EquipmentSlotType, EquipmentInstanceData> _getEquipped;

    /// <summary>
    /// 장비 스탯 계산기 초기화
    /// </summary>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="getEquipped">
    /// 조회 장착된 콜백
    /// </param>
    public EquipmentStatCalculator(CsvTable definitions, Func<EquipmentSlotType, EquipmentInstanceData> getEquipped)
    {
        _definitions = definitions;
        _getEquipped = getEquipped;
    }

    // 슬롯마다 장착한 장비 하나의 기본·레벨·해금 등급
    // 효과를 합산한다.
    /// <summary>
    /// 장착된 효과 합계 조회
    /// </summary>
    /// <param name="levelTable">
    /// 레벨 표
    /// </param>
    /// <returns>
    /// 장착된 효과 합계
    /// </returns>
    public int[] GetEquippedEffectTotals(CsvTable levelTable)
    {
        // totals 배열
        int[] totals = new int[(int)EffectType.Max];
        // 슬롯 미만 장비 슬롯 유형 최대 타입 변환 동안 반복
        // 슬롯
        for (int slot = 0; slot < (int)EquipmentSlotType.Max; slot++)
        {
            // 장착된 조회 결과
            EquipmentInstanceData item = _getEquipped((EquipmentSlotType)slot);
            // 아이템 같음 빈 참조 확인
            if (item == null)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // ID
            int id = item.DefinitionId;
            // birth 순위
            int birthRank = _definitions.GetInt(id, 2);
            // 레벨
            int level = item.Level > 0 ? item.Level : _definitions.GetInt(id, 3);
            // 순위
            int rank = item.Rank >= 0 ? item.Rank : _definitions.GetInt(id, 4);
            // 효과 추가
            AddEffect(totals, _definitions, id, 5);
            // 효과 추가
            AddEffect(totals, _definitions, id, 7);
            // birth 순위 같음 1 확인
            if (birthRank == 1)
            {
                // 효과 추가
                AddEffect(totals, _definitions, id, 17);
            }

            // 획득한 등급까지 누적하고 각 성장 행에 해당하는 완료한
            // 레벨 횟수를 곱한다.
            // 단계
            for (int tier = 0; tier <= Math.Min(rank, 3); tier++)
            {
                // 효과 추가
                AddEffect(totals, _definitions, id, 9 + tier * 2);
            }

            // 행 순회 항목
            foreach (int row in levelTable.GetIds())
            {
                // 레벨 표 정수 열 조회 다름 슬롯 또는 레벨 표 정수
                // 열 조회 다름 birth 순위 확인
                if (levelTable.GetInt(row, 0) != slot || levelTable.GetInt(row, 1) != birthRank)
                {
                    // 다음 반복 항목으로 이동
                    continue;
                }

                // 첫
                int first = Math.Max(_definitions.GetInt(id, 3), levelTable.GetInt(row, 2));
                // 마지막
                int last = Math.Min(level - 1, levelTable.GetInt(row, 3));
                // upgrades
                int upgrades = last - first + 1;
                // upgrades 초과 0 확인
                if (upgrades > 0)
                {
                    // 효과 추가
                    AddEffect(totals, levelTable, row, 4, upgrades);
                    // 효과 추가
                    AddEffect(totals, levelTable, row, 6, upgrades);
                }
            }
        }

        // totals 반환
        return totals;
    }

    // 타입 번호가 유효한 효과만 기록하고 빈 능력치 칸은
    // 건너뛴다.
    /// <summary>
    /// 효과 추가
    /// </summary>
    /// <param name="totals">
    /// 합계 배열
    /// </param>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="row">
    /// 행
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private static void AddEffect(int[] totals, CsvTable table, int row, int field, int count = 1)
    {
        // 유형
        int type = table.GetInt(row, field);
        if (type > 0 && type < totals.Length)
        {
            totals[type] += table.GetInt(row, field + 1) * count;
        }
    }
}
