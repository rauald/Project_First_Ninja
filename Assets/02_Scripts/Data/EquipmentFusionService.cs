using System;
using System.Collections.Generic;
using System.Linq;
using RankUpCost = EquipmentInventory.RankUpCost;
using RankUpPlan = EquipmentInventory.RankUpPlan;

internal sealed class EquipmentFusionService
{
    // 아이템목록
    private readonly List<EquipmentInstanceData> _items;
    // definitions
    private readonly CsvTable _definitions;
    // 조회 표 콜백
    private readonly Func<string, CsvTable> _getTable;
    // 조회 슬롯 콜백
    private readonly Func<EquipmentInstanceData, EquipmentSlotType> _getSlot;
    // 조회 순위 콜백
    private readonly Func<EquipmentInstanceData, int> _getRank;
    // 조회 레벨 콜백
    private readonly Func<EquipmentInstanceData, int> _getLevel;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 장비 합성 서비스 초기화
    /// </summary>
    /// <param name="items">
    /// 아이템목록
    /// </param>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <param name="getSlot">
    /// 조회 슬롯 콜백
    /// </param>
    /// <param name="getRank">
    /// 조회 순위 콜백
    /// </param>
    /// <param name="getLevel">
    /// 조회 레벨 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public EquipmentFusionService(List<EquipmentInstanceData> items, CsvTable definitions, Func<string, CsvTable> getTable,
        Func<EquipmentInstanceData, EquipmentSlotType> getSlot, Func<EquipmentInstanceData, int> getRank,
        Func<EquipmentInstanceData, int> getLevel, Func<bool> save)
    {
        // 아이템목록에 아이템목록 설정
        _items = items;
        // definitions에 definitions 설정
        _definitions = definitions;
        // 조회 표에 조회 표 설정
        _getTable = getTable;
        // 조회 슬롯에 조회 슬롯 설정
        _getSlot = getSlot;
        // 조회 순위에 조회 순위 설정
        _getRank = getRank;
        // 조회 레벨에 조회 레벨 설정
        _getLevel = getLevel;
        // 저장에 저장 설정
        _save = save;
    }

    /// <summary>
    /// 순위 위 비용 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 순위 위 비용
    /// </returns>
    public RankUpCost GetRankUpCost(EquipmentInstanceData item)
    {
        // 슬롯
        EquipmentSlotType slot = _getSlot(item);
        // 슬롯 같음 장비 슬롯 유형 없음 또는 반대 아이템목록
        // 아이템 포함여부 확인
        if (slot == EquipmentSlotType.None || !_items.Contains(item))
        {
            // 빈 참조 반환
            return null;
        }

        // 순위
        int rank = _getRank(item);
        // birth 순위
        int birthRank = _definitions.GetInt(item.DefinitionId, 2);
        // 표
        CsvTable table = _getTable("EquipRankUpMaterials");
        // 행 순회 항목
        foreach (int row in table.GetIds())
        {
            // 계산값 같음 계산값 그리고 계산값 같음 계산값 그리고
            // 표 정수 열 조회 같음 순위 확인
            if (table.GetInt(row, 0) == (int)slot && table.GetInt(row, 1) == birthRank && table.GetInt(row, 4) == rank)
            {
                // 순위 위 비용 생성 반환
                return new RankUpCost
                {
                    // 필요 슬롯 계산
                    RequiredSlot = (EquipmentSlotType)table.GetInt(row, 2),
                    // 필요 Birth 순위 계산
                    RequiredBirthRank = table.GetInt(row, 3),
                    // 필요 순위 계산
                    RequiredRank = table.GetInt(row, 4),
                    // 필요 개수 계산
                    RequiredCount = table.GetInt(row, 5),
                    // Additional 슬롯 계산
                    AdditionalSlot = (EquipmentSlotType)table.GetInt(row, 6),
                    // Additional 순위 계산
                    AdditionalRank = table.GetInt(row, 7),
                    // Additional 개수 계산
                    AdditionalCount = table.GetInt(row, 8)
                // 이어진 식을 마무리
                };
            }
        }

        // 빈 참조 반환
        return null;
    }

    /// <summary>
    /// Matches 필요 순위 머티리얼
    /// </summary>
    /// <param name="candidate">
    /// candidate
    /// </param>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    /// <returns>
    /// Matches 필요 순위 머티리얼 여부
    /// </returns>
    private bool MatchesRequiredRankMaterial(EquipmentInstanceData candidate, EquipmentInstanceData item, RankUpCost cost)
    {
        return candidate.DefinitionId == item.DefinitionId
            && _getSlot(candidate) == cost.RequiredSlot && _getRank(candidate) == cost.RequiredRank
            && _definitions.GetInt(candidate.DefinitionId, 2) == cost.RequiredBirthRank;
    }

    /// <summary>
    /// Matches 추가 순위 머티리얼
    /// </summary>
    /// <param name="candidate">
    /// candidate
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    /// <returns>
    /// Matches 추가 순위 머티리얼 여부
    /// </returns>
    private bool MatchesAdditionalRankMaterial(EquipmentInstanceData candidate, RankUpCost cost)
    {
        return _getSlot(candidate) == cost.AdditionalSlot && _getRank(candidate) == cost.AdditionalRank;
    }

    /// <summary>
    /// 순위 위 Candidates 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    /// <param name="isRequired">
    /// 필요 여부
    /// </param>
    /// <returns>
    /// 순위 위 Candidates
    /// </returns>
    public IEnumerable<EquipmentInstanceData> GetRankUpCandidates(EquipmentInstanceData item, RankUpCost cost,
        bool isRequired)
    {
        // candidate 입력
        return _items.Where(candidate => IsRankUpMaterial(candidate, item, cost, isRequired));
    }

    /// <summary>
    /// 순위 위 머티리얼 여부
    /// </summary>
    /// <param name="candidate">
    /// candidate
    /// </param>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    /// <param name="isRequired">
    /// 필요 여부
    /// </param>
    /// <returns>
    /// 순위 위 머티리얼 여부
    /// </returns>
    private bool IsRankUpMaterial(EquipmentInstanceData candidate, EquipmentInstanceData item, RankUpCost cost,
        bool isRequired)
    {
        return candidate != null && candidate != item && !candidate.IsEquipped
            && (isRequired ? MatchesRequiredRankMaterial(candidate, item, cost)
                : MatchesAdditionalRankMaterial(candidate, cost));
    }

    /// <summary>
    /// 순위 위 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="requiredMaterials">
    /// 필요 재료목록
    /// </param>
    /// <param name="additionalMaterials">
    /// 추가 재료목록
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 순위 위 성공 여부
    /// </returns>
    public bool TryRankUp(EquipmentInstanceData item, IReadOnlyCollection<EquipmentInstanceData> requiredMaterials,
        IReadOnlyCollection<EquipmentInstanceData> additionalMaterials, out string message)
    {
        // 비용
        RankUpCost cost = GetRankUpCost(item);
        // 비용 같음 빈 참조 확인
        if (cost == null)
        {
            // 메시지에 문자열 설정
            message = "더 이상 등급업할 수 없습니다.";
            // 거짓 반환
            return false;
        }

        // chosen 인스턴스
        var chosen = new HashSet<EquipmentInstanceData>();
        // 계산값 또는 계산값 또는 반대 계산값 또는 반대
        // additional 재료목록 전체충족여부 확인
        if (requiredMaterials.Count != cost.RequiredCount || additionalMaterials.Count != cost.AdditionalCount
            // 반대 필요 재료목록 전체충족여부도 대안으로 검사
            // candidate 입력
            || !requiredMaterials.All(candidate => _items.Contains(candidate)
                // 여부 순위 위 머티리얼도 검사
                && IsRankUpMaterial(candidate, item, cost, true) && chosen.Add(candidate))
            // 반대 additional 재료목록 전체충족여부도
            // 대안으로 검사
            // candidate 입력
            || !additionalMaterials.All(candidate => _items.Contains(candidate)
                // 여부 순위 위 머티리얼도 검사
                && IsRankUpMaterial(candidate, item, cost, false) && chosen.Add(candidate)))
        {
            // 메시지에 문자열 설정
            message = "필수 재료와 추가 재료를 각각 수량에 맞게 선택해 주세요.";
            // 거짓 반환
            return false;
        }

        // 순위 Ups 적용 확인
        if (ApplyRankUps(new[] { new RankUpPlan(item, _getRank(item), chosen.ToArray()) }))
        {
            // 메시지에 문자열 설정
            message = "등급업했습니다.";
            // 참 반환
            return true;
        }

        // 메시지에 문자열 설정
        message = "저장하지 못했습니다. 다시 시도해 주세요.";
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 계획 묶음 순위 위
    /// </summary>
    /// <returns>
    /// 계획 묶음 순위 위 결과
    /// </returns>
    public IReadOnlyList<RankUpPlan> PlanBatchRankUp()
    {
        // plans 인스턴스
        var plans = new List<RankUpPlan>();
        // reserved 인스턴스
        var reserved = new HashSet<EquipmentInstanceData>();
        // eligible
        // 아이템 입력
        var eligible = _items.Where(item => item != null && !item.IsEquipped
                // 조회 슬롯도 검사
                && _getSlot(item) != EquipmentSlotType.None && _getRank(item) is 0 or 1)
            // 순서 By Descending 처리
            .OrderByDescending(_getRank)
            // Then By Descending 처리
            .ThenByDescending(_getLevel)
            // Then By 처리
            // 아이템 입력
            .ThenBy(item => item.DefinitionId)
            // 끝 배열 처리
            .ToArray();
        // 머티리얼 순서
        var materialOrder = eligible.Reverse().ToArray();
        // 대상 순회 항목
        foreach (EquipmentInstanceData target in eligible)
        {
            // reserved 대상 포함여부 확인
            if (reserved.Contains(target))
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 비용
            RankUpCost cost = GetRankUpCost(target);
            // 비용 같음 빈 참조 확인
            if (cost == null)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 필요
            // 아이템 입력
            var required = materialOrder.Where(item => !reserved.Contains(item)
                // 여부 순위 위 머티리얼도 검사
                && IsRankUpMaterial(item, target, cost, true)).Take(cost.RequiredCount).ToArray();
            // 필요 길이 다름 비용 필요 개수 확인
            if (required.Length != cost.RequiredCount)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // additional
            // 아이템 입력
            var additional = materialOrder.Where(item => !reserved.Contains(item) && !required.Contains(item)
                // definitions도 검사
                && _definitions.GetInt(item.DefinitionId, 2) != 1
                // 여부 순위 위 머티리얼도 검사
                && IsRankUpMaterial(item, target, cost, false)).Take(cost.AdditionalCount).ToArray();
            // additional 길이 다름 비용 Additional
            // 개수 확인
            if (additional.Length != cost.AdditionalCount)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 재료목록
            var materials = required.Concat(additional).ToArray();
            // plans 순위 위 Plan 생성 추가
            plans.Add(new RankUpPlan(target, _getRank(target), materials));
            // reserved 대상 추가
            reserved.Add(target);
            // Union With
            reserved.UnionWith(materials);
        }

        // Read Only 변환 반환
        return plans.AsReadOnly();
    }

    /// <summary>
    /// 묶음 순위 위 시도
    /// </summary>
    /// <param name="preview">
    /// 미리보기
    /// </param>
    /// <returns>
    /// 묶음 순위 위 성공 여부
    /// </returns>
    public bool TryBatchRankUp(IReadOnlyList<RankUpPlan> preview)
    {
        // 현재
        IReadOnlyList<RankUpPlan> current = PlanBatchRankUp();
        // 계산값 같음 계산값 또는 계산값 다름 계산값 또는 반대
        // 전체충족여부 확인
        if (preview.Count == 0 || preview.Count != current.Count
            // 반대 전체충족여부도 대안으로 검사
            // 왼쪽 입력
            // 오른쪽 입력
            || !preview.Zip(current, (left, right) => left.Target == right.Target
                // 왼쪽도 검사
                // match 입력
                && left.SourceRank == right.SourceRank && left.Materials.SequenceEqual(right.Materials)).All(match => match))
        {
            // 거짓 반환
            return false;
        }

        // 순위 Ups 적용 반환
        return ApplyRankUps(current);
    }

    /// <summary>
    /// 순위 상승 적용
    /// </summary>
    /// <param name="plans">
    /// plans
    /// </param>
    /// <returns>
    /// 순위 상승 적용 여부
    /// </returns>
    private bool ApplyRankUps(IReadOnlyList<RankUpPlan> plans)
    {
        // 이전 아이템목록
        var previousItems = new List<EquipmentInstanceData>(_items);
        // 이전 Ranks 배열
        // plan 입력
        int[] previousRanks = plans.Select(plan => plan.Target.Rank).ToArray();
        // 소모량
        // plan 입력
        var consumed = new HashSet<EquipmentInstanceData>(plans.SelectMany(plan => plan.Materials));
        // plan 순회 항목
        foreach (RankUpPlan plan in plans)
        {
            // 대상 순위에 plan 결과 순위 설정
            plan.Target.Rank = plan.ResultRank;
        }

        // 전체 제거
        _items.RemoveAll(consumed.Contains);
        // 저장 확인
        if (_save())
        {
            // 참 반환
            return true;
        }

        // 인덱스 미만 plans 개수 동안 반복
        // 인덱스
        for (int index = 0; index < plans.Count; index++)
        {
            // 대상 순위에 이전 Ranks 항목 설정
            plans[index].Target.Rank = previousRanks[index];
        }

        // 아이템목록 비우기
        _items.Clear();
        // 범위 추가
        _items.AddRange(previousItems);
        // 거짓 반환
        return false;
    }
}
