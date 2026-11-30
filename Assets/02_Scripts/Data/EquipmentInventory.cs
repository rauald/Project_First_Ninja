using System;
using System.Collections.Generic;

public sealed class EquipmentInventory
{
    // 아이템목록
    private readonly List<EquipmentInstanceData> _items;
    // 장착정보
    private readonly EquipmentLoadout _loadout;
    // 스탯 Calculator
    private readonly EquipmentStatCalculator _statCalculator;
    // 레벨 위
    private readonly EquipmentLevelUpService _levelUp;
    // 합성
    private readonly EquipmentFusionService _fusion;

    // Definitions
    public CsvTable Definitions { get; }
    // 아이템목록
    public IReadOnlyList<EquipmentInstanceData> Items => _items;

    /// <summary>
    /// 장비 인벤토리 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public EquipmentInventory(SaveLoadData data, Func<string, CsvTable> getTable, Func<bool> save)
    {
        // 아이템목록에 데이터 장비 연산 목록 생성 설정
        _items = data.Equipment ??= new List<EquipmentInstanceData>();
        // Definitions에 표 조회 설정
        Definitions = getTable("EquipData");
        // 장착정보에 장비 장착정보 생성 설정
        _loadout = new EquipmentLoadout(_items, GetSlot, GetEquipped, save);
        // 스탯 Calculator에 장비 스탯
        // Calculator 생성 설정
        _statCalculator = new EquipmentStatCalculator(Definitions, GetEquipped);
        // 레벨 위에 장비 레벨 위 서비스 생성 설정
        _levelUp = new EquipmentLevelUpService(_items, data, Definitions, getTable, GetSlot, GetLevel, save);
        // 합성에 장비 합성 서비스 생성 설정
        _fusion = new EquipmentFusionService(_items, Definitions, getTable, GetSlot, GetRank, GetLevel, save);
    }

    /// <summary>
    /// 슬롯 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 슬롯
    /// </returns>
    public EquipmentSlotType GetSlot(EquipmentInstanceData item)
    {
        if (item == null || !Definitions.Contains(item.DefinitionId))
        {
            return EquipmentSlotType.None;
        }

        // 슬롯
        int slot = Definitions.GetInt(item.DefinitionId, 1);
        return slot >= 0 && slot < (int)EquipmentSlotType.Max ? (EquipmentSlotType)slot : EquipmentSlotType.None;
    }

    /// <summary>
    /// 장착된 조회
    /// </summary>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <returns>
    /// 장착된
    /// </returns>
    public EquipmentInstanceData GetEquipped(EquipmentSlotType slot)
    {
        // 아이템 입력
        return _items.Find(item => item != null && item.IsEquipped && GetSlot(item) == slot);
    }

    // EquipData의 장비 능력치 타입 번호다. 전투에
    // 직접 합산하는 항목만 읽는다.
    public enum EffectType
    {
        // 없음 구분 값
        None = -1,
        // 고정 공격 구분 값
        // 고정 방어력 구분 값
        // 고정 체력 구분 값
        FlatAttack = 1, FlatDefense = 2, FlatHealth = 3,
        // 치명타 확률 구분 값
        // 치명타 피해 구분 값
        // 재사용대기 구분 값
        // 회피 구분 값
        CriticalChance = 4, CriticalDamage = 5, Cooldown = 6, Dodge = 7,
        // 기본공격 피해 구분 값
        // 무속성 피해 구분 값
        // 불 피해 구분 값
        // 물 피해 구분 값
        BasicDamage = 8, NeutralDamage = 9, FireDamage = 10, WaterDamage = 11,
        // 나무 피해 구분 값
        // 땅 피해 구분 값
        // 바람 피해 구분 값
        WoodDamage = 12, EarthDamage = 13, WindDamage = 14,
        // 금자 획득량 구분 값
        // 치명타 확률 And 피해 구분 값
        // 스킬 범위 구분 값
        GoldGain = 24, CriticalChanceAndDamage = 26, SkillRange = 28,
        // 전체 스킬 피해 구분 값
        // 각성기 피해 구분 값
        // Starting 보호막 구분 값
        AllSkillDamage = 29, AwakeningDamage = 30, StartingShield = 31,
        // 이동 속도 구분 값
        // 획득 범위 구분 값
        // 경험치 획득량 구분 값
        MoveSpeed = 32, PickupRange = 34, ExperienceGain = 38,
        // 피해 감소율 구분 값
        // 무시 방어력 구분 값
        // 일반 몬스터 피해 구분 값
        // 보스 피해 구분 값
        DamageReduction = 39, IgnoreDefense = 40, NormalEnemyDamage = 41, BossDamage = 42,
        // 공격 구분 값
        // 방어력 구분 값
        // 체력 구분 값
        Attack = 45, Defense = 46, Health = 47,
        // 최대 구분 값
        Max
    }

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
        return _statCalculator.GetEquippedEffectTotals(levelTable);
    }

    /// <summary>
    /// 레벨 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 레벨
    /// </returns>
    public int GetLevel(EquipmentInstanceData item)
    {
        return item.Level > 0 ? item.Level : Definitions.GetInt(item.DefinitionId, 3);
    }

    /// <summary>
    /// 순위 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 순위
    /// </returns>
    public int GetRank(EquipmentInstanceData item)
    {
        return item.Rank >= 0 ? item.Rank : Definitions.GetInt(item.DefinitionId, 4);
    }

    /// <summary>
    /// 레벨 위 비용 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="cost">
    /// 비용 배열 출력
    /// </param>
    /// <returns>
    /// 레벨 위 비용 조회 여부
    /// </returns>
    public bool GetLevelUpCost(EquipmentInstanceData item, out CharacterMaterialData[] cost)
    {
        return _levelUp.GetLevelUpCost(item, out cost);
    }

    /// <summary>
    /// 레벨 위 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 레벨 위 성공 여부
    /// </returns>
    public bool TryLevelUp(EquipmentInstanceData item, out string message)
    {
        return _levelUp.TryLevelUp(item, out message);
    }

    public sealed class RankUpCost
    {
        // 필요 슬롯
        public EquipmentSlotType RequiredSlot;
        // 필요 Birth 순위
        public int RequiredBirthRank;
        // 필요 순위
        public int RequiredRank;
        // 필요 개수
        public int RequiredCount;
        // Additional 슬롯
        public EquipmentSlotType AdditionalSlot;
        // Additional 순위
        public int AdditionalRank;
        // Additional 개수
        public int AdditionalCount;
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
        return _fusion.GetRankUpCost(item);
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
        return _fusion.GetRankUpCandidates(item, cost, isRequired);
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
        return _fusion.TryRankUp(item, requiredMaterials, additionalMaterials, out message);
    }

    public sealed class RankUpPlan
    {
        // 대상
        public EquipmentInstanceData Target { get; }
        // 출발값 순위
        public int SourceRank { get; }
        // 결과 순위
        public int ResultRank => GetNextRank(SourceRank);
        // 재료목록
        public IReadOnlyList<EquipmentInstanceData> Materials { get; }

        /// <summary>
        /// 순위 위 계획 초기화
        /// </summary>
        /// <param name="target">
        /// 대상
        /// </param>
        /// <param name="sourceRank">
        /// 출발값 순위
        /// </param>
        /// <param name="materials">
        /// 재료목록
        /// </param>
        internal RankUpPlan(EquipmentInstanceData target, int sourceRank, EquipmentInstanceData[] materials)
        {
            Target = target;
            SourceRank = sourceRank;
            Materials = Array.AsReadOnly(materials);
        }
    }

    /// <summary>
    /// 다음 순위 조회
    /// </summary>
    /// <param name="rank">
    /// 순위
    /// </param>
    /// <returns>
    /// 다음 순위
    /// </returns>
    private static int GetNextRank(int rank) => rank + 1;

    /// <summary>
    /// 순위 위 결과 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 순위 위 결과
    /// </returns>
    public int GetRankUpResult(EquipmentInstanceData item) => GetNextRank(GetRank(item));

    /// <summary>
    /// 계획 묶음 순위 위
    /// </summary>
    /// <returns>
    /// 계획 묶음 순위 위 결과
    /// </returns>
    public IReadOnlyList<RankUpPlan> PlanBatchRankUp()
    {
        return _fusion.PlanBatchRankUp();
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
        return _fusion.TryBatchRankUp(preview);
    }

    /// <summary>
    /// 장착 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 장착 성공 여부
    /// </returns>
    public bool TryEquip(EquipmentInstanceData item)
    {
        return _loadout.TryEquip(item);
    }

    /// <summary>
    /// Unequip 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// Unequip 성공 여부
    /// </returns>
    public bool TryUnequip(EquipmentInstanceData item)
    {
        return _loadout.TryUnequip(item);
    }
}
