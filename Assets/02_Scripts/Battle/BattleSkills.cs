using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class BattleSkills
{
    // 최대 레벨
    private const int MAX_LEVEL = 5;
    // 액티브 제한
    private const int ACTIVE_LIMIT = 6;
    // 패시브 제한
    private const int PASSIVE_LIMIT = 5;
    // 각성기 시작
    private const int AWAKENING_START = 19;
    // SHARED 액티브 시작
    private const int SHARED_ACTIVE_START = 7;
    // 효과 이름목록
    private static readonly string[] EffectNames = { "", "피해", "범위", "개수", "지속시간", "재사용 대기시간" };
    // 액티브 Descriptions 배열
    private static readonly string[] _activeDescriptions =
    {
        "전방을 반달 모양으로 벱니다.", "적에게 쿠나이를 던집니다.", "물 화살을 쏩니다.",
        "덩굴 채찍을 휘두릅니다.", "돌 주먹을 내지릅니다.", "바람탄을 날립니다.",
        "전방에 검기를 날립니다.", "넓게 벤 뒤 검격이 잠시 남습니다.", "불 구슬을 날립니다.",
        "주변에 회전하는 불표창을 소환합니다.", "지면에 피해를 주는 물 웅덩이를 만듭니다.",
        "지면에서 물기둥을 솟게 합니다.", "폭발하는 열매를 던집니다.", "지면에 독 안개를 퍼뜨립니다.",
        "적 위에 돌덩이를 떨어뜨립니다.", "지면에서 돌기둥을 솟게 합니다.", "회전하는 톱날을 소환합니다.",
        "돌풍을 일으켜 적을 밀어냅니다.", "응축한 기운을 주변에 폭발시킵니다.", "불타는 유성을 떨어뜨립니다.",
        "거대한 파도가 전방을 휩쓸고 지나갑니다.", "지면에서 여러 가시를 솟게 합니다.",
        "주먹으로 땅을 내려쳐 충격파를 일으킵니다.", "거대한 회오리로 주변을 휩씁니다."
    };

    // 캐릭터 패시브 Descriptions 배열
    private static readonly string[] _characterPassiveDescriptions =
    {
        "무속성 스킬의 범위가 증가합니다.", "무속성 스킬 적중으로 표식을 남깁니다. 다른 스킬로 적중하면 추가 피해를 줍니다.", "카게의 각성기를 개방합니다.",
        "불속성 스킬로 적에게 화상을 입힙니다.", "화상 상태의 적을 처치하면 폭발해 주변에 피해를 줍니다.", "쿠노이치의 각성기를 개방합니다.",
        "수속성 스킬에 맞은 적의 이동 속도가 감소합니다.", "수속성 스킬을 다섯 번 사용할 때마다 수룡을 날립니다.", "류이의 각성기를 개방합니다.",
        "적을 처치하면 체력을 회복합니다.", "최대 체력을 초과한 회복분을 보호막으로 전환합니다.", "코노하의 각성기를 개방합니다.",
        "적을 열 명 처치할 때마다 공격력이 증가하며 최대 20중첩됩니다.", "현재 체력 비율에 따라 치명타 피해가 증가합니다.", "간타의 각성기를 개방합니다.",
        "경험치와 아이템 획득 범위가 증가합니다.", "모든 스킬의 재사용 대기시간이 감소합니다.", "나기의 각성기를 개방합니다."
    };
    // 패시브 효과목록
    private static readonly string[] _passiveEffects =
    {
        "공격력", "방어력", "최대 체력", "치명타 확률", "치명타 피해", "이동 속도",
        "재사용 대기시간", "스킬 지속시간", "투사체 개수", "재화 획득량", "경험치 획득량"
    };

    /// <summary>
    /// 액티브 설명 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 액티브 설명
    /// </returns>
    public static string GetActiveDescription(int id) => _activeDescriptions[id - 1];
    /// <summary>
    /// 캐릭터 패시브 설명 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 캐릭터 패시브 설명
    /// </returns>
    public static string GetCharacterPassiveDescription(int id) => _characterPassiveDescriptions[id - 1];

    // 액티브 조회표
    private readonly Dictionary<int, int> _active = new();
    // 패시브 조회표
    private readonly Dictionary<int, int> _passive = new();
    // 액티브 순서 목록
    private readonly List<int> _activeOrder = new();
    // 패시브 순서 목록
    private readonly List<int> _passiveOrder = new();
    // 액티브 표
    private readonly CsvTable _activeTable;
    // 패시브 표
    private readonly CsvTable _passiveTable;
    // 액티브 Upgrades
    private readonly CsvTable _activeUpgrades;
    // 패시브 Upgrades
    private readonly CsvTable _passiveUpgrades;

    public readonly struct Choice
    {
        // ID
        public readonly int Id;
        // 액티브 여부
        public readonly bool IsActive;

        /// <summary>
        /// 선택지 초기화
        /// </summary>
        /// <param name="id">
        /// ID
        /// </param>
        /// <param name="isActive">
        /// 액티브 여부
        /// </param>
        public Choice(int id, bool isActive)
        {
            Id = id;
            IsActive = isActive;
        }
    }

    // 액티브
    public IReadOnlyDictionary<int, int> Active => _active;
    // 패시브
    public IReadOnlyDictionary<int, int> Passive => _passive;
    // 액티브 순서
    public IReadOnlyList<int> ActiveOrder => _activeOrder;
    // 패시브 순서
    public IReadOnlyList<int> PassiveOrder => _passiveOrder;

    /// <summary>
    /// 전투 스킬목록 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="basicId">
    /// 기본공격 ID
    /// </param>
    public BattleSkills(DataManager data, int basicId)
    {
        // 액티브 표에 표 조회 설정
        _activeTable = data.GetTable("BattleActiveSkillData");
        // 패시브 표에 표 조회 설정
        _passiveTable = data.GetTable("BattlePassiveSkillData");
        // 액티브 Upgrades에 표 조회 설정
        _activeUpgrades = data.GetTable("BattleActiveSkillLevelUpData");
        // 패시브 Upgrades에 표 조회 설정
        _passiveUpgrades = data.GetTable("BattlePassiveSkillLevelUpData");
        // 액티브 기본공격 ID 추가
        _active.Add(basicId, 1);
        // 액티브 순서 기본공격 ID 추가
        _activeOrder.Add(basicId);
    }

    /// <summary>
    /// 선택지목록 추첨
    /// </summary>
    /// <param name="preferred">
    /// 선호
    /// </param>
    /// <returns>
    /// 선택지목록 추첨 결과
    /// </returns>
    public List<Choice> DrawChoices(IReadOnlyList<Choice> preferred = null)
    {
        // 선택지목록
        List<Choice> choices = new();
        // ID 순회 항목
        foreach (int id in _activeTable.GetIds())
        {
            // 계산값 이상 계산값 그리고 계산값 미만 계산값 그리고
            // Learn 가능여부 확인
            if (id >= SHARED_ACTIVE_START && id < AWAKENING_START && CanLearn(_active, id, ACTIVE_LIMIT))
            {
                // 선택지목록 선택지 생성 추가
                choices.Add(new Choice(id, true));
            }
        }
        // ID 순회 항목
        foreach (int id in _passiveTable.GetIds())
        {
            // Learn 가능여부 확인
            if (CanLearn(_passive, id, PASSIVE_LIMIT))
            {
                // 선택지목록 선택지 생성 추가
                choices.Add(new Choice(id, false));
            }
        }

        // 선택 목록
        List<Choice> selected = new(3);
        // 선호 다름 빈 참조 확인
        if (preferred != null)
        {
            // 선택지 순회 항목
            foreach (Choice choice in preferred)
            {
                // 선택 개수 같음 3 확인
                if (selected.Count == 3)
                {
                    // 현재 반복 또는 분기 종료
                    break;
                }
                // 선택지목록 선택지 제거 확인
                if (choices.Remove(choice))
                {
                    // 선택 선택지 추가
                    selected.Add(choice);
                }
            }
        }
        // 선택 개수 미만 3 그리고 선택지목록 개수 초과 0
        // 동안 반복
        while (selected.Count < 3 && choices.Count > 0)
        {
            // 인덱스
            int index = Random.Range(0, choices.Count);
            // 선택 선택지목록 항목 추가
            selected.Add(choices[index]);
            // 선택지목록 지정 위치 항목 제거
            choices.RemoveAt(index);
        }
        // 선택 반환
        return selected;
    }

    /// <summary>
    /// 습득 가능여부
    /// </summary>
    /// <param name="learned">
    /// 습득한 조회표
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="limit">
    /// 제한
    /// </param>
    /// <returns>
    /// 습득 가능여부
    /// </returns>
    private static bool CanLearn(Dictionary<int, int> learned, int id, int limit)
    {
        // 레벨 추출 값
        return learned.TryGetValue(id, out int level) ? level < MAX_LEVEL : learned.Count < limit;
    }

    /// <summary>
    /// 습득
    /// </summary>
    /// <param name="choice">
    /// 선택지
    /// </param>
    public void Learn(Choice choice)
    {
        // learned 조회표
        Dictionary<int, int> learned = choice.IsActive ? _active : _passive;
        // 레벨 추출 값
        learned.TryGetValue(choice.Id, out int level);
        if (level == 0)
        {
            (choice.IsActive ? _activeOrder : _passiveOrder).Add(choice.Id);
        }
        learned[choice.Id] = level + 1;
    }

    /// <summary>
    /// 속성 조회
    /// </summary>
    /// <param name="choice">
    /// 선택지
    /// </param>
    /// <returns>
    /// 속성
    /// </returns>
    public static int GetElement(Choice choice)
    {
        if (!choice.IsActive)
        {
            return 0;
        }

        // 기본기 6개는 무·화·수·목·토·풍 순서이며, 추가
        // 액티브는 속성당 두 개씩 등록된다.
        return GetActiveElement(choice.Id);
    }

    /// <summary>
    /// 액티브 속성 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 액티브 속성
    /// </returns>
    public static int GetActiveElement(int id) => id >= 19 ? id - 19 : id <= 6 ? id - 1 : (id - 7) / 2;

    /// <summary>
    /// 이름 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="isActive">
    /// 액티브 여부
    /// </param>
    /// <returns>
    /// 이름
    /// </returns>
    public string GetName(int id, bool isActive)
    {
        return (isActive ? _activeTable : _passiveTable).GetString(id, 1);
    }

    /// <summary>
    /// Describe
    /// </summary>
    /// <param name="choice">
    /// 선택지
    /// </param>
    /// <returns>
    /// Describe 결과
    /// </returns>
    public string Describe(Choice choice)
    {
        // ID
        int id = choice.Id;
        // 현재
        int current = (choice.IsActive ? _active : _passive).GetValueOrDefault(id);
        // 반대 선택지 여부 액티브 확인
        if (!choice.IsActive)
        {
            // 효과
            string effect = _passiveEffects[id - 1];
            // 현재 같음 0 확인
            if (current == 0)
            {
                // ID 같음 7에 따라 값 선택 반환
                return id == 7 ? $"{effect}이 감소합니다." : $"{effect}이 증가합니다.";
            }
            // 패시브 강화 조회 결과
            int value = GetPassiveUpgrade(id, current + 1);
            // 값 같음 0에 따라 값 선택 반환
            return value == 0 ? string.Empty : $"{effect} {(id == 7 ? "−" : "+")}{FormatEffect(value, id != 9)}";
        }
        // 현재 같음 0 확인
        if (current == 0)
        {
            // 액티브 설명 조회 반환
            return GetActiveDescription(id);
        }

        // 연결 반환
        return string.Join("\n", ReadUpgrades(id, current + 1)
            // Select 처리
            // 효과 입력
            .Select(effect => $"{EffectNames[effect.Type]} {(effect.Type == 5 ? "−" : "+")}{FormatActiveEffect(effect)}"));
    }

    /// <summary>
    /// 액티브 효과 표시형식변환
    /// </summary>
    /// <param name="effect">
    /// 효과
    /// </param>
    /// <returns>
    /// 액티브 효과 표시형식변환 결과
    /// </returns>
    private static string FormatActiveEffect((int Type, int Value) effect)
    {
        // 효과 유형별 값 선택 반환
        return effect.Type switch
        {
            // 식의 값 선택
            2 => $"{effect.Value * .0025f:0.##}",
            // 문자열 변환 선택
            3 => effect.Value.ToString(),
            // 식의 값 선택
            4 => $"{effect.Value / 10f:0.#}초",
            // 효과 표시형식변환 선택
            _ => FormatEffect(effect.Value, true)
        // 이어진 식을 마무리
        };
    }

    /// <summary>
    /// 효과 표시형식변환
    /// </summary>
    /// <param name="value">
    /// 값
    /// </param>
    /// <param name="isPercentage">
    /// Percentage 여부
    /// </param>
    /// <returns>
    /// 효과 표시형식변환 결과
    /// </returns>
    private static string FormatEffect(int value, bool isPercentage)
    {
        return isPercentage ? $"{value / 10f:0.#}%" : value.ToString();
    }

    /// <summary>
    /// 패시브 강화 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="level">
    /// 레벨
    /// </param>
    /// <returns>
    /// 패시브 강화
    /// </returns>
    private int GetPassiveUpgrade(int id, int level)
    {
        // 행 순회 항목
        foreach (int row in _passiveUpgrades.GetIds())
        {
            if (_passiveUpgrades.GetInt(row, 0) == id && _passiveUpgrades.GetInt(row, 1) == level)
            {
                return _passiveUpgrades.GetInt(row, 2);
            }
        }
        return 0;
    }

    /// <summary>
    /// 패시브 보너스 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 패시브 보너스
    /// </returns>
    public int GetPassiveBonus(int id)
    {
        // 반대 패시브 ID 키 조회 확인
        // 레벨 추출 값
        if (!_passive.TryGetValue(id, out int level))
        {
            // 0 반환
            return 0;
        }
        // 패시브 표 정수 열 조회 결과
        int value = _passiveTable.GetInt(id, 3);
        // 반복인덱스 이하 레벨 동안 반복
        // 반복인덱스
        for (int i = 2; i <= level; i++)
        {
            // 값에 패시브 강화 조회 추가
            value += GetPassiveUpgrade(id, i);
        }
        // 값 반환
        return value;
    }

    /// <summary>
    /// 공격 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="baseRadius">
    /// 기본 반경
    /// </param>
    /// <returns>
    /// 공격
    /// </returns>
    public (float Damage, float Radius, int Count, float Duration, float Cooldown) GetAttack(int id, float? baseRadius = null)
    {
        // 피해
        int damage = _activeTable.GetInt(id, 3);
        // 범위
        float range = baseRadius ?? _activeTable.GetInt(id, 4) * .0025f;
        // 개수
        int count = _activeTable.GetInt(id, 5);
        // 지속시간
        int duration = _activeTable.GetInt(id, 6);
        // 재사용대기
        int cooldown = _activeTable.GetInt(id, 7);
        // 레벨 이하 값 Or 기본 조회 동안 반복
        // 레벨
        for (int level = 2; level <= _active.GetValueOrDefault(id); level++)
        {
            // 유형 처리
            // 유형 추출 값
            // 값 추출 값
            foreach ((int type, int value) in ReadUpgrades(id, level))
            {
                // 유형 분기
                switch (type)
                {
                    // 1인 경우
                    case 1: damage += value; break;
                    // 2인 경우
                    case 2: range += value * .0025f; break;
                    // 3인 경우
                    case 3: count += value; break;
                    // 4인 경우
                    case 4: duration += value; break;
                    // 5인 경우
                    case 5: cooldown = Mathf.RoundToInt(cooldown * (1f - value / 1000f)); break;
                }
            }
        }
        // 쿠나이, 물화살, 응축된 바람, 검기, 불 구슬, 폭발
        // 열매에만 투사체 보너스를 적용한다.
        if (id is 2 or 3 or 6 or 7 or 9 or 13)
        {
            // 개수에 패시브 보너스 조회 추가
            count += GetPassiveBonus(9);
        }
        // 여러 값을 묶음 반환
        return (damage / 1000f, range, count,
            // 지속시간 나누기 10 곱하기 계산값 더하기 계산값 인수
            // 전달
            duration / 10f * (1f + GetPassiveBonus(8) / 1000f),
            // 최댓값 인수 전달
            Mathf.Max(.25f, cooldown / 10f * (1f - GetPassiveBonus(7) / 1000f)));
    }

    /// <summary>
    /// 강화목록 읽기
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="level">
    /// 레벨
    /// </param>
    /// <returns>
    /// 강화목록 읽기 결과
    /// </returns>
    private IEnumerable<(int Type, int Value)> ReadUpgrades(int id, int level)
    {
        // 행 순회 항목
        foreach (int row in _activeUpgrades.GetIds())
        {
            // 액티브 Upgrades 정수 열 조회 다름 ID 또는
            // 액티브 Upgrades 정수 열 조회 다름 레벨 확인
            if (_activeUpgrades.GetInt(row, 0) != id || _activeUpgrades.GetInt(row, 1) != level)
            {
                // 다음 반복 항목으로 이동
                continue;
            }
            // 열 이하 4 동안 반복
            // 열
            for (int column = 2; column <= 4; column += 2)
            {
                // 유형
                int type = _activeUpgrades.GetInt(row, column);
                // 유형 초과 0 그리고 유형 미만 효과 이름목록 길이
                // 확인
                if (type > 0 && type < EffectNames.Length)
                {
                    // 여러 값을 묶음까지 대기
                    yield return (type, _activeUpgrades.GetInt(row, column + 1));
                }
            }
            // 코루틴 종료
            yield break;
        }
    }
}
