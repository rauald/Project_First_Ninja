using UnityEngine;
using TalentEffectType = TalentService.EffectType;
using GearEffect = EquipmentInventory.EffectType;

internal sealed class BattleCharacterSetup
{
    // Passives 배열
    public float[] Passives { get; } = new float[19];
    // 특성 효과목록
    public int[] TalentEffects { get; }
    // 장비 효과목록
    public int[] EquipmentEffects { get; }
    // 기본 공격
    public float BaseAttack { get; }
    // 기본 방어력
    public float BaseDefense { get; }
    // 기본 체력
    public float BaseHealth { get; }
    // 치명타
    public int Critical { get; }
    // 치명타 피해
    public int CriticalDamage { get; }
    // 이동 속도
    public int MoveSpeed { get; }
    // 회피
    public int Dodge { get; }
    // 재사용대기 감소율
    public int CooldownReduction { get; }
    // 각성기 여부
    public bool HasAwakening { get; }
    // 각성기 ID
    public int AwakeningId { get; }
    // 스킬목록
    public BattleSkills Skills { get; }
    // Starting 체력
    public float StartingHealth => BaseHealth * (1f + Skills.GetPassiveBonus(3) / 1000f);
    // Starting 보호막
    public float StartingShield => StartingHealth * EquipmentEffects[(int)GearEffect.StartingShield] / 1000f;

    /// <summary>
    /// 전투 캐릭터 설정 초기화
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    /// <param name="character">
    /// 캐릭터
    /// </param>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="enableAwakeningForTesting">
    /// enable 각성기 대상 테스트용 여부
    /// </param>
    public BattleCharacterSetup(GameManager game, int character, DataManager data, bool enableAwakeningForTesting)
    {
        // 캐릭터목록
        CharacterProgression characters = game.Characters;
        // 표
        CsvTable table = characters.Characters;
        // 패시브 표
        CsvTable passiveTable = data.GetTable("CharacterPassiveSkillData");
        // 성급
        int stars = characters.GetCharacter(character).Stars;
        // 열 이하 18 동안 반복
        // 열
        for (int field = 16; field <= 18; field += 2)
        {
            // 패시브
            int passive = table.GetInt(character, field);
            // 패시브 표 패시브 포함여부 그리고 성급 이상 표 정수
            // 열 조회 확인
            if (passiveTable.Contains(passive) && stars >= table.GetInt(character, field + 1))
            {
                // Passives 항목에 패시브 표 정수 열 조회 나누기
                // 1000 설정
                Passives[passive] = passiveTable.GetInt(passive, 3) / 1000f;
            }
        }

        // 특성 효과목록에 Learned 효과 Totals 조회
        // 설정
        TalentEffects = game.Talents.GetLearnedEffectTotals();
        // 장비 효과목록에 장착된 효과 Totals 조회 설정
        EquipmentEffects = game.Equipment.GetEquippedEffectTotals(data.GetTable("EquipLevelUp"));
        // 스탯목록
        int[] stats = characters.GetStats(character);
        // 기본 공격에 Starting 스탯 조회 설정
        BaseAttack = GetStartingStat(stats[0], GearEffect.FlatAttack, GearEffect.Attack, TalentEffectType.Attack);
        // 기본 방어력에 Starting 스탯 조회 설정
        BaseDefense = GetStartingStat(stats[1], GearEffect.FlatDefense, GearEffect.Defense, TalentEffectType.Defense);
        // 기본 체력에 Starting 스탯 조회 설정
        BaseHealth = GetStartingStat(stats[2], GearEffect.FlatHealth, GearEffect.Health, TalentEffectType.Health);
        // 치명타에 표 정수 열 조회 설정
        Critical = table.GetInt(character, 11);
        // 치명타 피해에 표 정수 열 조회 설정
        CriticalDamage = table.GetInt(character, 12);
        // 이동 속도에 표 정수 열 조회 설정
        MoveSpeed = table.GetInt(character, 13);
        // 회피에 표 정수 열 조회 설정
        Dodge = table.GetInt(character, 14);
        // 재사용대기 감소율에 표 정수 열 조회 설정
        CooldownReduction = table.GetInt(character, 15);
        // 보유 각성기에 enable 각성기 For Testing
        // 또는 계산값 그리고 계산값 설정
        HasAwakening = enableAwakeningForTesting || (table.GetInt(character, 20) > 0
            // 성급도 검사
            && stars >= table.GetInt(character, 21));
        // 각성기 ID에 19 더하기 표 정수 열 조회 설정
        AwakeningId = 19 + table.GetInt(character, 22);
        // 스킬목록에 전투 스킬목록 생성 설정
        Skills = new BattleSkills(data, 1 + table.GetInt(character, 2));
    }

    /// <summary>
    /// 시작 스탯 조회
    /// </summary>
    /// <param name="stat">
    /// 스탯
    /// </param>
    /// <param name="flat">
    /// 고정
    /// </param>
    /// <param name="scale">
    /// 비율
    /// </param>
    /// <param name="talent">
    /// 특성
    /// </param>
    /// <returns>
    /// 시작 스탯
    /// </returns>
    private float GetStartingStat(int stat, GearEffect flat, GearEffect scale, TalentEffectType talent)
    {
        return (stat + EquipmentEffects[(int)flat])
            * (1f + (EquipmentEffects[(int)scale] + TalentEffects[(int)talent]) / 1000f);
    }

    /// <summary>
    /// 플레이어 스프라이트 설정
    /// </summary>
    /// <param name="player">
    /// 플레이어
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <returns>
    /// 플레이어 스프라이트 설정 결과
    /// </returns>
    public static float SetPlayerSprite(SpriteRenderer player, Sprite sprite)
    {
        // 높이
        const float height = .95f;
        player.sprite = sprite;
        player.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        return BattleBodyCollision.GetRadius(sprite, height);
    }

    /// <summary>
    /// 표시 적용
    /// </summary>
    /// <param name="player">
    /// 플레이어
    /// </param>
    /// <param name="animator">
    /// 애니메이터
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="controller">
    /// 컨트롤러
    /// </param>
    /// <returns>
    /// 표시 적용 결과
    /// </returns>
    public static float ApplyPresentation(SpriteRenderer player, Animator animator, Sprite sprite,
        RuntimeAnimatorController controller)
    {
        // 반경
        float radius = SetPlayerSprite(player, sprite);
        animator.runtimeAnimatorController = controller;
        animator.Rebind();
        animator.Update(0f);
        return radius;
    }
}
