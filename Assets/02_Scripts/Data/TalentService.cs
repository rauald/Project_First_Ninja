using System;
using System.Collections.Generic;
using System.Linq;

public sealed class TalentService
{
    // AbilityData의 특성 종류 열과 일치하는
    // 값이다.
    public enum EffectType
    {
        // 없음 구분 값
        None = -1,
        // 갱신 스킬 구분 값
        RefreshSkill = 1,
        // 무속성 피해 구분 값
        NeutralDamage = 2,
        // 불 피해 구분 값
        FireDamage = 3,
        // 물 피해 구분 값
        WaterDamage = 4,
        // 나무 피해 구분 값
        WoodDamage = 5,
        // 땅 피해 구분 값
        EarthDamage = 6,
        // 바람 피해 구분 값
        WindDamage = 7,
        // 공격 구분 값
        Attack = 8,
        // 방어력 구분 값
        Defense = 9,
        // 치명타 확률 구분 값
        CriticalChance = 10,
        // 치명타 피해 구분 값
        CriticalDamage = 11,
        // 이동 속도 구분 값
        MoveSpeed = 12,
        // 회피 구분 값
        Dodge = 13,
        // 은자 획득량 구분 값
        SilverGain = 14,
        // 금자 획득량 구분 값
        GoldGain = 15,
        // 경험치 획득량 구분 값
        ExperienceGain = 16,
        // 체력 구분 값
        Health = 17,
        // 획득 범위 구분 값
        PickupRange = 18,
        // 스킬 범위 구분 값
        SkillRange = 19,
        // 최대 구분 값
        Max
    }

    // 효과목록
    private static readonly string[] _effects =
    {
        "", "스킬 새로고침", "무속성 스킬 피해 증가", "화속성 스킬 피해 증가", "수속성 스킬 피해 증가",
        "목속성 스킬 피해 증가", "토속성 스킬 피해 증가", "풍속성 스킬 피해 증가",
        "공격력 증가", "방어력 증가", "치명타 확률 증가", "치명타 피해 증가", "이동속도 증가",
        "회피율 증가", "전투 은화 획득량 증가", "전투 금화 획득량 증가", "전투 경험치 획득량 증가",
        "체력 증가", "전투 아이템 획득 범위 증가", "스킬 범위 증가"
    };
    public sealed class Talent
    {
        // ID
        public int Id { get; }
        // 이름
        public string Name { get; }
        // 효과
        public string Effect { get; }
        // 값
        public int Value { get; }
        // 같은 종류의 습득 효과를 합산할 때 사용하는 데이터
        // 열이다.
        // 유형
        public EffectType Type { get; }
        // Prerequisites
        public IReadOnlyList<int> Prerequisites { get; }
        // 재화
        public int Currency { get; }
        // 비용
        public int Cost { get; }

        /// <summary>
        /// 특성 초기화
        /// </summary>
        /// <param name="table">
        /// 표
        /// </param>
        /// <param name="id">
        /// ID
        /// </param>
        internal Talent(CsvTable table, int id)
        {
            // ID에 ID 설정
            Id = id;
            // 이름에 표 문자열 열 조회 설정
            Name = table.GetString(id, 1);
            // 유형
            int type = table.GetInt(id, 2);
            // 유형에 유형 타입 변환 설정
            Type = (EffectType)type;
            // 효과에 계산값 초과 계산값 그리고 계산값 미만 계산값에
            // 따라 값 선택 설정
            Effect = type > 0 && type < _effects.Length ? _effects[type] : Name;
            // 값에 표 정수 열 조회 설정
            Value = table.GetInt(id, 3);
            // Prerequisites에 배열 변환 설정
            // 열 입력
            Prerequisites = Enumerable.Range(4, 3).Select(field => table.GetInt(id, field))
                // Where 처리
                // prerequisite 입력
                .Where(prerequisite => prerequisite != 0).Distinct().ToArray();
            // 재화에 표 정수 열 조회 설정
            Currency = table.GetInt(id, 8);
            // 비용에 표 정수 열 조회 설정
            Cost = table.GetInt(id, 9);
            // 계산값 또는 계산값 또는 계산값 패턴 일치 여부 또는
            // 비용 미만 0 확인
            if (table.GetInt(id, 0) != id || table.GetInt(id, 7) != 0 || Currency is < 0 or > 1 || Cost < 0)
            {
                // 오류를 예외로 전달
                throw new FormatException($"특성 {id}의 번호 또는 비용을 확인하세요.");
            }
        }
    }

    // 목록
    private readonly TalentCatalog _catalog;
    // 데이터
    private readonly SaveLoadData _data;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 특성 서비스 초기화
    /// </summary>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public TalentService(CsvTable table, SaveLoadData data, Func<bool> save)
    {
        _catalog = new TalentCatalog(table);
        _data = data;
        _data.LearnedTalentIds ??= new List<int>();
        _save = save;
    }

    /// <summary>
    /// 특성 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 특성
    /// </returns>
    public Talent GetTalent(int id) => _catalog.GetTalent(id);

    /// <summary>
    /// 습득한 여부
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 습득한 여부
    /// </returns>
    public bool IsLearned(int id) => _data.LearnedTalentIds.Contains(id);

    // 습득 기록에서 유효한 노드만 읽어 전투용 효과 합계를
    // 만든다.
    /// <summary>
    /// 습득한 효과 합계 조회
    /// </summary>
    /// <returns>
    /// 습득한 효과 합계
    /// </returns>
    public int[] GetLearnedEffectTotals()
    {
        // totals 배열
        int[] totals = new int[(int)EffectType.Max];
        // ID 순회 항목
        foreach (int id in _data.LearnedTalentIds.Distinct())
        {
            // 특성 조회 시도 그리고 특성 유형 패턴 일치 여부 확인
            // 특성 추출 값
            if (_catalog.TryGetTalent(id, out Talent talent)
                // 특성도 검사
                && talent.Type is >= EffectType.NeutralDamage and < EffectType.Max)
            {
                // totals 항목에 특성 값 추가
                totals[(int)talent.Type] += talent.Value;
            }
        }

        // totals 반환
        return totals;
    }

    /// <summary>
    /// 잔액 조회
    /// </summary>
    /// <param name="currency">
    /// 재화
    /// </param>
    /// <returns>
    /// 잔액
    /// </returns>
    public long GetBalance(int currency) => FindCurrency(currency)?.Amount ?? 0;

    /// <summary>
    /// Block Reason 조회
    /// </summary>
    /// <param name="talent">
    /// 특성
    /// </param>
    /// <returns>
    /// Block Reason
    /// </returns>
    public string GetBlockReason(Talent talent)
    {
        if (IsLearned(talent.Id))
        {
            return "이미 습득한 특성입니다.";
        }

        // ID 입력
        if (talent.Prerequisites.Any(id => !IsLearned(id)))
        {
            return "선행 특성을 모두 습득해야 합니다.";
        }

        return GetBalance(talent.Currency) < talent.Cost ? "재화가 부족합니다." : string.Empty;
    }

    /// <summary>
    /// 습득 시도
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 습득 성공 여부
    /// </returns>
    public bool TryLearn(int id, out string message)
    {
        // 특성
        Talent talent = GetTalent(id);
        // 메시지에 Block Reason 조회 설정
        message = GetBlockReason(talent);
        // 메시지 길이 초과 0 확인
        if (message.Length > 0)
        {
            // 거짓 반환
            return false;
        }

        // payment
        CharacterMaterialData payment = FindCurrency(talent.Currency);
        // payment 다름 빈 참조 확인
        if (payment != null)
        {
            // payment 수량에서 특성 비용 차감
            payment.Amount -= talent.Cost;
        }

        // Learned 특성 ID목록 ID 추가
        _data.LearnedTalentIds.Add(id);
        // 저장 확인
        if (_save())
        {
            // 참 반환
            return true;
        }

        // Learned 특성 ID목록 ID 제거
        _data.LearnedTalentIds.Remove(id);
        // payment 다름 빈 참조 확인
        if (payment != null)
        {
            // payment 수량에 특성 비용 추가
            payment.Amount += talent.Cost;
        }

        // 메시지에 문자열 설정
        message = "저장에 실패했습니다. 다시 시도해 주세요.";
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 재화 찾기
    /// </summary>
    /// <param name="currency">
    /// 재화
    /// </param>
    /// <returns>
    /// 재화
    /// </returns>
    private CharacterMaterialData FindCurrency(int currency)
    {
        // 아이템 입력
        return _data.CharacterMaterials.Find(item => item.ItemType == 0 && item.DetailType == currency);
    }
}
