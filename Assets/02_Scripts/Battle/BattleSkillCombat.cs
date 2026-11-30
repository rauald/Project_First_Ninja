using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;
using TalentEffectType = TalentService.EffectType;
using GearEffect = EquipmentInventory.EffectType;
using Enemy = BattleEnemyRoster.Enemy;

internal sealed class BattleSkillCombat
{
    // 기본공격 SHOT 간격
    private const float BASIC_SHOT_INTERVAL = .09f;
    // 효과목록
    private readonly BattleSession _effects;
    // 플레이어
    private readonly SpriteRenderer _player;
    // 카메라
    private readonly Camera _camera;
    // 전장
    private readonly BattleMap _map;
    // 전투화면
    private readonly BattleHud _hud;
    // 공격 Icons 배열
    private readonly Sprite[] _attackIcons;
    // 속성 Ranges 배열
    private readonly BattleSession.ElementalRange[] _elementalRanges;
    // 이동
    private readonly BattlePlayerMovement _movement;
    // 플레이어 체력
    private readonly BattlePlayerHealth _playerHealth;
    // 몬스터목록
    private readonly IReadOnlyList<Enemy> Enemies;
    // 조회 처치수 콜백
    private readonly Func<int> _getKills;
    // 제거 몬스터 콜백
    private readonly Action<Enemy> _removeEnemy;
    // 이동 몬스터 콜백
    private readonly Action<Enemy, Vector2, Vector2> _moveEnemy;
    // 공격목록
    private readonly List<Attack> _attacks = new();
    // cooldowns 조회표
    private readonly Dictionary<int, float> _cooldowns = new();
    // 캐릭터
    private BattleCharacterSetup _character;
    // 물 Casts
    private int _waterCasts;

    /// <summary>
    /// 전투 스킬 Combat 초기화
    /// </summary>
    /// <param name="effects">
    /// 효과목록
    /// </param>
    /// <param name="player">
    /// 플레이어
    /// </param>
    /// <param name="camera">
    /// 카메라
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="hud">
    /// 전투화면
    /// </param>
    /// <param name="attackIcons">
    /// 공격 아이콘목록 배열
    /// </param>
    /// <param name="elementalRanges">
    /// 속성 Ranges 배열
    /// </param>
    /// <param name="movement">
    /// 이동
    /// </param>
    /// <param name="playerHealth">
    /// 플레이어 체력
    /// </param>
    /// <param name="enemies">
    /// 몬스터 목록
    /// </param>
    /// <param name="getKills">
    /// 조회 처치수 콜백
    /// </param>
    /// <param name="removeEnemy">
    /// 제거 몬스터 콜백
    /// </param>
    /// <param name="moveEnemy">
    /// 이동 몬스터 콜백
    /// </param>
    public BattleSkillCombat(BattleSession effects, SpriteRenderer player, Camera camera, BattleMap map,
        BattleHud hud, Sprite[] attackIcons, BattleSession.ElementalRange[] elementalRanges,
        BattlePlayerMovement movement, BattlePlayerHealth playerHealth, IReadOnlyList<Enemy> enemies,
        Func<int> getKills, Action<Enemy> removeEnemy, Action<Enemy, Vector2, Vector2> moveEnemy)
    {
        // 효과목록에 효과목록 설정
        _effects = effects;
        // 플레이어에 플레이어 설정
        _player = player;
        // 카메라에 카메라 설정
        _camera = camera;
        // 전장에 전장 설정
        _map = map;
        // 전투화면에 전투화면 설정
        _hud = hud;
        // 공격 Icons에 공격 Icons 설정
        _attackIcons = attackIcons;
        // 속성 Ranges에 속성 Ranges 설정
        _elementalRanges = elementalRanges;
        // 이동에 이동 설정
        _movement = movement;
        // 플레이어 체력에 플레이어 체력 설정
        _playerHealth = playerHealth;
        // 몬스터목록에 몬스터목록 설정
        Enemies = enemies;
        // 조회 처치수에 조회 처치수 설정
        _getKills = getKills;
        // 제거 몬스터에 제거 몬스터 설정
        _removeEnemy = removeEnemy;
        // 이동 몬스터에 이동 몬스터 설정
        _moveEnemy = moveEnemy;
    }

    // 스킬목록
    private BattleSkills Skills => _character.Skills;
    /// <summary>
    /// 특성 값
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <returns>
    /// 특성 값 결과
    /// </returns>
    private int TalentValue(TalentEffectType type) => _character.TalentEffects[(int)type];
    /// <summary>
    /// 장비 값
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <returns>
    /// 장비 값 결과
    /// </returns>
    private int EquipmentValue(GearEffect type) => _character.EquipmentEffects[(int)type];

    /// <summary>
    /// 전투 스킬 Combat 초기화
    /// </summary>
    /// <param name="character">
    /// 캐릭터
    /// </param>
    public void Reset(BattleCharacterSetup character)
    {
        _character = character;
        _attacks.Clear();
        _cooldowns.Clear();
        _waterCasts = 0;
    }

    // Flights 종료
    public void EndFlights()
    {
        // 공격 순회 항목
        foreach (Attack attack in _attacks)
        {
            if (attack.Id is >= 7 and <= 18 && attack.Flight != null)
            {
                attack.Flight.EndFlight();
            }
        }
    }

    /// <summary>
    /// 각성기 대상목록 타격
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    public void HitAwakeningTargets(int id, float damage)
    {
        // 공격
        var attack = new Attack { Id = id, Damage = damage };
        // 플레이어 벡터
        Vector2 player = _player.transform.position;

        // 처치 시 원본 목록이 바뀌므로 타격 시작 시의 적
        // 목록을 순회한다.
        // 몬스터 순회 항목
        foreach (Enemy enemy in Enemies.ToArray())
        {
            // 몬스터 여부 상자 확인
            if (enemy.IsChest)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 피해 몬스터
            DamageEnemy(attack, enemy, player);
            // ID 같음 24 그리고 몬스터 체력 초과 0 확인
            if (id == 24 && enemy.Health > 0f)
            {
                // 위치 위치
                Vector2 position = enemy.View.transform.position;
                // 몬스터 이동
                _moveEnemy(enemy, position + (position - player).normalized * 1.2f, player);
            }
        }
    }

    private sealed class Attack
    {
        // ID
        public int Id;
        // 중심 벡터
        public Vector2 Center;
        // Grounded 여부
        public bool IsGrounded;
        // 피해
        public float Damage;
        // 반경
        public float Radius;
        // 개수
        public int Count;
        // 남은
        public float Remaining;
        // 간격
        public float Interval;
        // 대기
        public float Delay;
        // 영역 여부
        public bool IsArea;
        // 패시브 여부
        public bool IsPassive;
        // 대상
        public Enemy Target;
        // 시작 벡터
        public Vector2 Start;
        // 방향
        public Vector2 Direction;
        // Travel
        public float Travel;
        // Travel 시간
        public float TravelTime;
        // 진행도
        public float Progress;
        // 캐릭터 크기
        public float CharacterSize;
        // Pierced
        public HashSet<Enemy> Pierced;
        // Launched 여부
        public bool HasLaunched;
        // 비행
        public BattleSkillEffect Flight;
        // 경과시간
        public float Elapsed;
        // 다음 피해주기
        public float NextTick;
    }

    /// <summary>
    /// 스킬목록 발사
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    public void FireSkills(float delta)
    {
        // ID 순회 항목
        foreach (int id in Skills.Active.Keys)
        {
            // 남은
            float remaining = _cooldowns.GetValueOrDefault(id) - delta;
            // cooldowns 항목에 남은 설정
            _cooldowns[id] = remaining;
            // 남은 이하 0 그리고 공격 예약 확인
            // 재사용대기 추출 값
            if (remaining <= 0f && QueueAttack(id, out float cooldown))
            {
                // cooldowns 항목에 재사용대기 설정
                _cooldowns[id] = cooldown;
            }
        }

        // 반복인덱스 이상 0 동안 반복
        // 반복인덱스
        for (int i = _attacks.Count - 1; i >= 0; i--)
        {
            // 공격
            Attack attack = _attacks[i];
            // 공격 ID 패턴 일치 여부 그리고 반대 공격 여부
            // 패시브 확인
            if (attack.Id is >= 7 and <= 18 && !attack.IsPassive)
            {
                // 속성 공격 진행 확인
                if (AdvanceElementalAttack(attack, delta))
                {
                    // 공격목록 지정 위치 항목 제거
                    _attacks.RemoveAt(i);
                }
                // 다음 반복 항목으로 이동
                continue;
            }
            // 공격 Travel 시간 초과 0 확인
            if (attack.TravelTime > 0f)
            {
                // 비행 프레임경과시간
                float flightDelta = delta;
                // 반대 공격 보유 Launched 확인
                if (!attack.HasLaunched)
                {
                    // 공격 대기에서 프레임경과시간 차감
                    attack.Delay -= delta;
                    // 공격 대기 초과 0 확인
                    if (attack.Delay > 0f)
                    {
                        // 다음 반복 항목으로 이동
                        continue;
                    }
                    // 비행 프레임경과시간에 음수 공격 대기 설정
                    flightDelta = -attack.Delay;
                    // Launch 기본공격 공격
                    LaunchBasicAttack(attack);
                }
                // 기본공격 공격 진행
                AdvanceBasicAttack(attack, flightDelta);
                // 공격 진행도 이상 1 확인
                if (attack.Progress >= 1f)
                {
                    // 공격목록 지정 위치 항목 제거
                    _attacks.RemoveAt(i);
                }
                // 다음 반복 항목으로 이동
                continue;
            }
            // 공격 대기에서 프레임경과시간 차감
            attack.Delay -= delta;
            // 공격 대기 이하 0 확인
            if (attack.Delay <= 0f)
            {
                // Targets 타격
                HitTargets(attack);
                // 공격 대기에 공격 간격 설정
                attack.Delay = attack.Interval;
            }
            // 공격 남은에서 프레임경과시간 차감
            attack.Remaining -= delta;
            // 공격 남은 이하 0 확인
            if (attack.Remaining <= 0f)
            {
                // 공격목록 지정 위치 항목 제거
                _attacks.RemoveAt(i);
            }
        }
    }

    // 스킬 배율에 현재 공격력과 전투 중 공격 보너스를
    // 적용한다.
    /// <summary>
    /// 스킬 피해 계산
    /// </summary>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="multiplier">
    /// 배율
    /// </param>
    /// <returns>
    /// 스킬 피해
    /// </returns>
    public float CalculateSkillDamage(int skillId, float multiplier)
    {
        // 범용 공격력 강화와 10마리 단위로 누적되는 캐릭터
        // 패시브를 합한다.
        // 보너스
        float bonus = Skills.GetPassiveBonus(1) / 1000f
            + Mathf.Min(_getKills() / 10, 20) * _character.Passives[13];
        return ApplySkillDamageBonuses(skillId, _character.BaseAttack * multiplier * (1f + bonus) * 5f);
    }

    // 스킬 종류와 속성에 맞는 장비 및 특성 피해 보너스를
    // 적용한다.
    /// <summary>
    /// 스킬 피해 보너스목록 적용
    /// </summary>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <param name="isPassive">
    /// 패시브 여부
    /// </param>
    /// <returns>
    /// 스킬 피해 보너스목록 적용 결과
    /// </returns>
    private float ApplySkillDamageBonuses(int skillId, float damage, bool isPassive = false)
    {
        // 속성
        int element = BattleSkills.GetActiveElement(skillId);
        // 보너스
        int bonus = _character.TalentEffects[(int)TalentEffectType.NeutralDamage + element]
            // 캐릭터 처리
            + _character.EquipmentEffects[(int)GearEffect.NeutralDamage + element]
            // 장비 값 처리
            + EquipmentValue(GearEffect.AllSkillDamage);
        // 반대 여부 패시브 그리고 스킬 ID 이하 6 확인
        if (!isPassive && skillId <= 6)
        {
            // 보너스에 장비 값 추가
            bonus += EquipmentValue(GearEffect.BasicDamage);
        }
        // 앞선 조건과 다른 경우
        else if (!isPassive && skillId >= 19)
        {
            // 보너스에 장비 값 추가
            bonus += EquipmentValue(GearEffect.AwakeningDamage);
        }
        // 피해 곱하기 계산값 더하기 계산값 반환
        return damage * (1f + bonus / 1000f);
    }

    // 범위 보너스를 판정과 연출에서 공유하는 반경에
    // 적용한다.
    /// <summary>
    /// 스킬 범위 보너스목록 적용
    /// </summary>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <returns>
    /// 스킬 범위 보너스목록 적용 결과
    /// </returns>
    private float ApplySkillRangeBonuses(float radius) => radius * (1f + (TalentValue(TalentEffectType.SkillRange) + EquipmentValue(GearEffect.SkillRange)) / 1000f);


    // 스킬 정의를 읽고 기본기 또는 속성기 시전을 예약한다.
    /// <summary>
    /// 공격 예약
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="cooldown">
    /// 재사용대기 출력
    /// </param>
    /// <returns>
    /// 공격 예약 여부
    /// </returns>
    private bool QueueAttack(int id, out float cooldown)
    {
        // 기본 반경
        float? baseRadius = id is >= 7 and <= 18 && _elementalRanges != null && id - 7 < _elementalRanges.Length
            // 조건이 참일 때 사용할 값
            ? Mathf.Max(.01f, _elementalRanges[id - 7].Radius) : null;
        // 공격
        var attack = Skills.GetAttack(id, baseRadius);
        // 재사용대기에 최댓값 설정
        cooldown = Mathf.Max(.25f, attack.Cooldown * (1f - (_character.CooldownReduction + EquipmentValue(GearEffect.Cooldown)) / 1000f - _character.Passives[17]));
        // 속성
        int element = BattleSkills.GetActiveElement(id);
        // 반경
        float radius = ApplySkillRangeBonuses(attack.Radius * (element == 0 ? 1f + _character.Passives[1] : 1f));
        // 플레이어 벡터
        Vector2 player = _player.transform.position;
        // 피해
        float damage = CalculateSkillDamage(id, attack.Damage);
        // ID 패턴 일치 여부 확인
        if (id is >= 1 and <= 6)
        {
            // 기본공격 공격 예약 반환
            return QueueBasicAttack(id, radius, damage, attack.Count, attack.Duration);
        }
        // ID 패턴 일치 여부 확인
        if (id is >= 7 and <= 18)
        {
            // 속성 공격 예약
            QueueElementalAttack(id, player, radius, damage, attack.Count, attack.Duration);
            // 참 반환
            return true;
        }
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 기본공격 공격 예약
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    /// <returns>
    /// 기본공격 공격 예약 여부
    /// </returns>
    private bool QueueBasicAttack(int id, float radius, float damage, int count, float duration)
    {
        // 시작점 위치
        Vector2 origin = _player.transform.position;
        // shots
        int shots = id is 2 or 3 or 6 ? Mathf.Max(1, count) : 1;
        // targets 배열
        Enemy[] targets = Enemies
            // 순서 By 처리
            // 몬스터 입력
            .OrderBy(enemy => ((Vector2)enemy.View.transform.position - origin).sqrMagnitude)
            // Take 처리
            .Take(shots).ToArray();

        // 시간
        float time = id switch { 1 => .25f, 4 => .33f, 5 => duration > 0f ? duration : .28f,
            // 최댓값 선택
            6 => Mathf.Max(.01f, duration), _ => 1f };
        // 전투 목록은 뒤에서부터 갱신하므로, 같은 프레임에
        // 발사할 때도 가까운 적부터 처리한다.
        // shot
        for (int shot = shots - 1; shot >= 0; shot--)
        {
            // 대상
            Enemy target = targets.Length == 0 ? null : targets[shot % targets.Length];
            // 공격목록 공격 생성 추가
            _attacks.Add(new Attack
            {
                // ID 계산
                Id = id, Target = target, TravelTime = time, Radius = radius,
                // 대기 계산
                Delay = shot * BASIC_SHOT_INTERVAL, Damage = damage
            // 이어진 식을 마무리
            });
        }
        // 계산값 같음 계산값 그리고 계산값 초과 계산값 그리고
        // 계산값 나머지 계산값 같음 0 확인
        if (id == 3 && _character.Passives[8] > 0f && ++_waterCasts % 5 == 0)
        {
            // 중심 벡터
            Vector2 center = targets.Length == 0 ? origin : targets[0].View.transform.position;
            // 패시브 타격 예약
            QueuePassiveHit(21, center, radius, _character.BaseAttack * _character.Passives[8] * 5f);
        }
        // 참 반환
        return true;
    }

    /// <summary>
    /// Launch 기본공격 공격
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    private void LaunchBasicAttack(Attack attack)
    {
        // 시작점 위치
        Vector2 origin = _player.transform.position;
        // 크기
        float size = Mathf.Max(.1f, _player.bounds.size.y);
        // 공격 대상 다름 빈 참조 그리고 반대 몬스터목록 공격
        // 대상 포함여부 확인
        if (attack.Target != null && !Enemies.Contains(attack.Target))
        {
            // 공격 대상에 빈 참조 설정
            attack.Target = null;
        }
        // 방향
        Vector2 direction = attack.Target == null
            // 조건이 참일 때 사용할 값
            ? _movement.Facing : ((Vector2)attack.Target.View.transform.position - origin).normalized;
        // 방향 같음 벡터 2 zero 확인
        if (direction == Vector2.zero)
        {
            // 방향에 이동 방향 설정
            direction = _movement.Facing;
        }
        // 공격 ID 패턴 일치 여부 확인
        if (attack.Id is 1 or 4)
        {
            // 방향에 절댓값 이상 절댓값에 따라 값 선택 설정
            direction = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                // 조건이 참일 때 사용할 값
                ? new Vector2(Mathf.Sign(direction.x), 0f) : new Vector2(0f, Mathf.Sign(direction.y));
        }
        // 관통 여부
        bool piercing = attack.Id is 5 or 6;
        // tracks 대상 여부
        bool tracksTarget = attack.Id is 2 or 3;
        // 공격 보유 Launched에 참 설정
        attack.HasLaunched = true;
        // 공격 방향에 방향 설정
        attack.Direction = direction;
        // 공격 캐릭터 크기에 크기 설정
        attack.CharacterSize = size;
        // 공격 Travel에 공격 ID별 값 선택 설정
        attack.Travel = attack.Id switch { 5 => size, 6 => 5f * attack.TravelTime, _ => 0f };
        // launch 오프셋
        float launchOffset = piercing ? size * .5f : tracksTarget ? size * .35f : 0f;
        // tracks 대상 그리고 공격 대상 다름 빈 참조 확인
        if (tracksTarget && attack.Target != null)
        {
            // launch 오프셋에 최솟값 설정
            launchOffset = Mathf.Min(launchOffset, Vector2.Distance(origin, attack.Target.View.transform.position));
        }
        // 공격 시작에 시작점 더하기 방향 곱하기 launch
        // 오프셋 설정
        attack.Start = origin + direction * launchOffset;
        // 공격 중심에 공격 시작 더하기 방향 곱하기 공격
        // Travel 설정
        attack.Center = attack.Start + direction * attack.Travel;
        // 공격 Pierced에 관통에 따라 값 선택 설정
        attack.Pierced = piercing ? new HashSet<Enemy>() : null;
        // 공격 비행에 기본공격 재생 설정
        attack.Flight = BattleSkillEffect.PlayBasic(_effects, attack.Id, attack.Start, attack.Center,
            // 방향 인수 전달
            direction, size, attack.Radius, attack.TravelTime);
    }

    /// <summary>
    /// 기본공격 공격 진행
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    private void AdvanceBasicAttack(Attack attack, float delta)
    {
        // 공격 ID 패턴 일치 여부 확인
        if (attack.Id is 2 or 3)
        {
            // Tracked 투사체 진행
            AdvanceTrackedProjectile(attack, delta);
            // 함수 실행 종료
            return;
        }
        // 이전
        float previous = attack.Progress;
        // 공격 진행도에 최솟값 설정
        attack.Progress = Mathf.Min(1f, previous + delta / attack.TravelTime);
        // 공격 ID 패턴 일치 여부 확인
        if (attack.Id is 5 or 6)
        {
            // 너비
            float width = attack.CharacterSize * (attack.Id == 5 ? .48f : .26f);
            // 관통 Targets 타격
            HitPiercingTargets(attack, previous * attack.Travel, attack.Progress * attack.Travel, width);
            // 공격 ID 같음 6 확인
            if (attack.Id == 6)
            {
                // 공격 진행도 이상 1 확인
                if (attack.Progress >= 1f)
                {
                    // 공격 비행 존재 시 비행 종료
                    attack.Flight?.EndFlight();
                }
                // 앞선 조건과 다른 경우
                else
                {
                    // 공격 비행 존재 시 비행 Pose 설정
                    attack.Flight?.SetFlightPose(attack.Start + attack.Direction * (attack.Progress * attack.Travel),
                        // 공격 방향 인수 전달
                        attack.Direction);
                }
            }
        }
        // 앞선 조건과 다른 경우
        else if (previous < .5f && attack.Progress >= .5f)
        {
            // 최소 내적
            float minimumDot = Mathf.Cos(BattleSkillEffect.GetSweepHalfAngle(attack.Id) * Mathf.Deg2Rad);
            // targets
            // 몬스터 입력
            var targets = Enemies.Where(enemy =>
            {
                // 오프셋
                Vector2 offset = (Vector2)enemy.View.transform.position - attack.Start;
                // 오프셋 제곱 길이 이하 계산값 곱하기 계산값 그리고
                // 계산값 또는 계산값 반환
                return offset.sqrMagnitude <= attack.Radius * attack.Radius
                    // 계산값 같음 계산값 또는 계산값 이상 계산값도 검사
                    && (offset == Vector2.zero || Vector2.Dot(offset.normalized, attack.Direction) >= minimumDot);
            // 순서 By 처리
            // 몬스터 입력
            }).OrderBy(enemy => ((Vector2)enemy.View.transform.position - attack.Start).sqrMagnitude).ToArray();
            // 몬스터 순회 항목
            foreach (Enemy enemy in targets)
            {
                // 기본공격 몬스터 타격
                HitBasicEnemy(attack, enemy);
            }
        }
    }

    /// <summary>
    /// 관통 대상목록 타격
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="from">
    /// 시작
    /// </param>
    /// <param name="to">
    /// 끝
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    private void HitPiercingTargets(Attack attack, float from, float to, float width)
    {
        // targets 인스턴스
        var targets = new List<(Enemy Enemy, float Entry)>();
        // 몬스터 순회 항목
        foreach (Enemy enemy in Enemies)
        {
            // 반대 Pierced 몬스터 포함여부 그리고
            // Touches 경로 확인
            if (!attack.Pierced.Contains(enemy) && TouchesPath(enemy, attack.Start, attack.Direction,
                // 시작 인수 전달
                // 항목 추출 값
                from, to, width, out float entry))
            {
                // targets 여러 값을 묶음 추가
                targets.Add((enemy, entry));
            }
        }
        // 타격 순회 항목
        // 타격 입력
        foreach (var hit in targets.OrderBy(hit => hit.Entry))
        {
            // Pierced 타격 몬스터 추가
            attack.Pierced.Add(hit.Enemy);
            // 기본공격 몬스터 타격
            HitBasicEnemy(attack, hit.Enemy);
        }
    }

    /// <summary>
    /// 속성 공격 예약
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    private void QueueElementalAttack(int id, Vector2 origin, float radius, float damage, int count, float duration)
    {
        // ID 같음 11 확인
        if (id == 11)
        {
            // puddle
            // 대기중 입력
            Attack puddle = _attacks.Find(pending => pending.Id == 11);
            // puddle 다름 빈 참조 확인
            if (puddle != null)
            {
                // puddle 반경에 반경 설정
                puddle.Radius = radius;
                // puddle 피해에 피해 설정
                puddle.Damage = damage;
                // 함수 실행 종료
                return;
            }
        }

        // 간격
        float interval = id == 8 ? .2f : id is 10 or 11 or 14 or 17 ? .4f : 0f;
        // life
        float life = id switch
        {
            // Positive Infinity 선택
            11 => float.PositiveInfinity,
            // 0.58 선택
            12 => .58f,
            // 지속시간 초과 0에 따라 값 선택 선택
            13 => duration > 0f ? duration : .5f,
            // 0.65 선택
            15 => .65f,
            // 0.44 선택
            16 => .44f,
            // 0.55 선택
            18 => .55f,
            // 최댓값 선택
            _ => Mathf.Max(.01f, duration)
        // 이어진 식을 마무리
        };
        // 첫 타격
        float firstHit = id switch
        {
            // 0.19 선택
            12 => .19f, 13 => life, 15 => .43f, 16 => .14f, 18 => .13f, _ => interval
        // 이어진 식을 마무리
        };
        // 방향
        Vector2 direction = _movement.Facing;
        // 관통 여부
        bool piercing = id is 7 or 9;
        // travel
        float travel = id switch { 7 => 8f * life, 9 => 7f * life, _ => 0f };
        // 인스턴스목록
        int instances = id switch
        {
            // 3 선택
            16 => 3,
            // 최댓값 선택
            7 or 9 or 12 or 13 or 14 or 15 or 17 => Mathf.Max(1, count),
            // 1 선택
            _ => 1
        // 이어진 식을 마무리
        };
        // fruit Targets 배열
        Vector2[] fruitTargets = id == 13
            // 조건이 참일 때 사용할 값
            // 몬스터 입력
            ? Enemies.OrderBy(enemy => ((Vector2)enemy.View.transform.position - origin).sqrMagnitude)
                // Take 처리
                // 몬스터 입력
                .Take(instances).Select(enemy => (Vector2)enemy.View.transform.position).ToArray()
            // 조건이 거짓일 때 사용할 값
            : System.Array.Empty<Vector2>();
        // 반복인덱스 이상 0 동안 반복
        // 반복인덱스
        for (int i = instances - 1; i >= 0; i--)
        {
            // 중심 벡터
            Vector2 center = id switch
            {
                // Inside 제한 선택
                8 => _map.ClampInside(origin + direction * radius, .15f),
                // 무작위 Visible 지점 선택
                12 or 14 or 15 or 17 => RandomVisiblePoint(),
                // fruit Targets 길이 같음 0에 따라 값 선택
                // 선택
                13 => fruitTargets.Length == 0 ? _map.ClampInside(origin + direction * radius, .15f)
                    // 조건이 거짓일 때 사용할 값
                    : fruitTargets[i % fruitTargets.Length],
                // Inside 제한 선택
                16 => _map.ClampInside(origin + direction * radius * (.45f + i * .52f), .15f),
                // 시작점 선택
                _ => origin
            // 이어진 식을 마무리
            };
            // 시작 벡터
            Vector2 start = piercing ? origin + direction * (_player.bounds.size.y * .35f) : origin;
            // 공격목록 공격 생성 추가
            _attacks.Add(new Attack
            {
                // ID 계산
                Id = id, Start = start, Center = center, Direction = direction, Radius = radius,
                // 피해 계산
                Damage = damage, Count = id == 10 ? Mathf.Max(1, count) : 1,
                // 남은 계산
                Remaining = life, Interval = interval, NextTick = firstHit, Travel = travel,
                // 대기 계산
                Delay = id == 16 ? i * .15f : id is 7 or 9 or 13 ? i * BASIC_SHOT_INTERVAL : 0f,
                // Pierced 계산
                Pierced = piercing ? new HashSet<Enemy>() : null,
                // 캐릭터 크기 계산
                CharacterSize = Mathf.Max(.1f, _player.bounds.size.y)
            // 이어진 식을 마무리
            });
        }
        // 계산값 패턴 일치 여부 그리고 계산값 초과 계산값
        // 그리고 계산값 나머지 계산값 같음 0 확인
        if (id is 11 or 12 && _character.Passives[8] > 0f && ++_waterCasts % 5 == 0)
        {
            // 패시브 타격 예약
            QueuePassiveHit(21, origin, radius, _character.BaseAttack * _character.Passives[8] * 5f);
        }
    }

    /// <summary>
    /// 무작위 표시중 지점
    /// </summary>
    /// <returns>
    /// 무작위 표시중 지점 결과
    /// </returns>
    private Vector2 RandomVisiblePoint()
    {
        // 지점
        Vector3 point = _camera.ViewportToWorldPoint(new Vector3(Random.Range(.14f, .86f),
            Random.Range(.16f, .84f), Mathf.Abs(_camera.transform.position.z)));
        return _map.ClampInside(point, .25f);
    }

    /// <summary>
    /// 속성 공격 진행
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <returns>
    /// 속성 공격 진행 여부
    /// </returns>
    private bool AdvanceElementalAttack(Attack attack, float delta)
    {
        // 반대 공격 보유 Launched 확인
        if (!attack.HasLaunched)
        {
            // 공격 대기에서 프레임경과시간 차감
            attack.Delay -= delta;
            // 공격 대기 초과 0 확인
            if (attack.Delay > 0f)
            {
                // 거짓 반환
                return false;
            }
            // 프레임경과시간에 음수 공격 대기 설정
            delta = -attack.Delay;
            // 공격 보유 Launched에 참 설정
            attack.HasLaunched = true;
            // 위치
            Vector2 position = attack.Id is 7 or 9 or 13 ? attack.Start : attack.Center;
            // 공격 비행에 속성 재생 설정
            attack.Flight = BattleSkillEffect.PlayElemental(_effects, attack.Id, position, attack.Direction, attack.Count);
        }
        // 이전
        float previous = attack.Elapsed;
        // 공격 경과시간에 최솟값 설정
        attack.Elapsed = Mathf.Min(attack.Remaining, previous + delta);
        // 공격 ID 패턴 일치 여부 확인
        if (attack.Id is 7 or 9)
        {
            // 속도
            float speed = attack.Travel / attack.Remaining;
            // 관통 Targets 타격
            HitPiercingTargets(attack, previous * speed, attack.Elapsed * speed,
                // 공격 반경 곱하기 계산값에 따라 값 선택 인수 전달
                attack.Radius * (attack.Id == 7 ? .48f : .26f));
            // 공격 중심에 공격 시작 더하기 공격 방향 곱하기 계산값
            // 설정
            attack.Center = attack.Start + attack.Direction * (attack.Elapsed * speed);
        }
        // 앞선 조건과 다른 경우
        else
        {
            // 공격 ID 패턴 일치 여부 확인
            if (attack.Id is 10 or 11)
            {
                // 공격 중심에 트랜스폼 위치 설정
                attack.Center = _player.transform.position;
            }
            // 공격 다음 피해주기 이하 공격 경과시간 동안 반복
            while (attack.NextTick <= attack.Elapsed)
            {
                // 속성 영역 타격
                HitElementalArea(attack, attack.NextTick);
                // 공격 다음 피해주기에 공격 간격 초과 0에 따라 값
                // 선택 설정
                attack.NextTick = attack.Interval > 0f ? attack.NextTick + attack.Interval : float.PositiveInfinity;
            }
        }

        // 공격 경과시간 이상 공격 남은 확인
        if (attack.Elapsed >= attack.Remaining)
        {
            // 공격 ID 같음 13 확인
            if (attack.Id == 13)
            {
                // 충돌 재생
                BattleSkillEffect.PlayImpact(_effects, 13, attack.Center, attack.Direction, attack.Radius * .8f);
            }
            // 공격 비행 존재 시 비행 종료
            attack.Flight?.EndFlight();
            // 참 반환
            return true;
        }
        // 공격 비행 존재 시 속성 Pose 설정
        attack.Flight?.SetElementalPose(attack.Start, attack.Center, attack.Direction, attack.Radius,
            // 공격 경과시간 인수 전달
            attack.Elapsed, attack.Remaining, attack.Count);
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 속성 영역 타격
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="tick">
    /// 피해주기
    /// </param>
    private void HitElementalArea(Attack attack, float tick)
    {
        // 반경 Squared
        float radiusSquared = attack.Radius * attack.Radius;
        // targets
        // 몬스터 입력
        var targets = Enemies.Where(enemy =>
        {
            // 위치 위치
            Vector2 position = enemy.View.transform.position;
            // 공격 ID 같음 11 확인
            if (attack.Id == 11)
            {
                // 오프셋
                Vector2 offset = position - BattleSkillEffect.GetPuddleCenter(attack.Center);
                // 오프셋 세로 나눌 값 전투 스킬 효과 PUDDLE
                // SQUASH
                offset.y /= BattleSkillEffect.PUDDLE_SQUASH;
                // 오프셋 제곱 길이 이하 반경 Squared 반환
                return offset.sqrMagnitude <= radiusSquared;
            }
            // 공격 ID 같음 10 확인
            if (attack.Id == 10)
            {
                // 반복인덱스 미만 공격 개수 동안 반복
                // 반복인덱스
                for (int i = 0; i < attack.Count; i++)
                {
                    // blade 벡터
                    Vector2 blade = BattleSkillEffect.GetOrbitOffset(tick, attack.Radius, i, attack.Count);
                    // 너비
                    float width = attack.Radius * .32f + EnemyRadius(enemy);
                    // 제곱 길이 이하 너비 곱하기 너비 확인
                    if ((position - attack.Center - blade).sqrMagnitude <= width * width)
                    {
                        // 참 반환
                        return true;
                    }
                }
                // 거짓 반환
                return false;
            }
            // 제곱 길이 이하 반경 Squared 반환
            return (position - attack.Center).sqrMagnitude <= radiusSquared;
        // 끝 배열 처리
        }).ToArray();
        // 몬스터 순회 항목
        foreach (Enemy enemy in targets)
        {
            // 피해 몬스터
            DamageEnemy(attack, enemy, attack.Center);
        }
    }

    /// <summary>
    /// Tracked 투사체 진행
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    private void AdvanceTrackedProjectile(Attack attack, float delta)
    {
        // 공격 대상 다름 빈 참조 그리고 반대 몬스터목록 공격
        // 대상 포함여부 확인
        if (attack.Target != null && !Enemies.Contains(attack.Target))
        {
            // 공격 대상에 빈 참조 설정
            attack.Target = null;
        }
        // 공격 대상 다름 빈 참조 확인
        if (attack.Target != null)
        {
            // 오프셋
            Vector2 offset = (Vector2)attack.Target.View.transform.position - attack.Center;
            // 오프셋 다름 벡터 2 zero 확인
            if (offset != Vector2.zero)
            {
                // 공격 방향에 오프셋 정규화 설정
                attack.Direction = offset.normalized;
            }
        }

        // 이동단위
        float step = (attack.Id == 2 ? 10f : 9f) * delta;
        // 너비
        float width = attack.CharacterSize * .18f;
        // 타격
        Enemy hit = attack.Target;
        // 타격 같음 빈 참조 확인
        if (hit == null)
        {
            // nearest 항목
            float nearestEntry = float.PositiveInfinity;
            // 몬스터 순회 항목
            foreach (Enemy enemy in Enemies)
            {
                // Touches 경로 그리고 항목 미만 nearest
                // 항목 확인
                // 항목 추출 값
                if (TouchesPath(enemy, attack.Center, attack.Direction, 0f, step, width, out float entry)
                    // 항목도 검사
                    && entry < nearestEntry)
                {
                    // 타격에 몬스터 설정
                    hit = enemy;
                    // nearest 항목에 항목 설정
                    nearestEntry = entry;
                }
            }
        }
        // 타격 다름 빈 참조 그리고 Touches 경로 확인
        if (hit != null && TouchesPath(hit, attack.Center, attack.Direction, 0f, step, width, out _))
        {
            // 기본공격 몬스터 타격
            HitBasicEnemy(attack, hit);
            // 공격 비행 존재 시 비행 종료
            attack.Flight?.EndFlight();
            // 공격 진행도에 1 설정
            attack.Progress = 1f;
            // 함수 실행 종료
            return;
        }

        // 공격 중심에 공격 방향 곱하기 이동단위 추가
        attack.Center += attack.Direction * step;
        // 공격 비행 존재 시 비행 Pose 설정
        attack.Flight?.SetFlightPose(attack.Center, attack.Direction);
        // 제한
        float limit = _map.HalfExtent + attack.CharacterSize;
        // 절댓값 초과 제한 또는 절댓값 초과 제한 확인
        if (Mathf.Abs(attack.Center.x) > limit || Mathf.Abs(attack.Center.y) > limit)
        {
            // 공격 비행 존재 시 비행 종료
            attack.Flight?.EndFlight();
            // 공격 진행도에 1 설정
            attack.Progress = 1f;
        }
    }

    /// <summary>
    /// 몬스터 반경
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <returns>
    /// 몬스터 반경 결과
    /// </returns>
    private static float EnemyRadius(Enemy enemy) => Mathf.Min(enemy.View.bounds.extents.x, enemy.View.bounds.extents.y);

    /// <summary>
    /// Touches 경로
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="from">
    /// 시작
    /// </param>
    /// <param name="to">
    /// 끝
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="entry">
    /// 항목 출력
    /// </param>
    /// <returns>
    /// Touches 경로 여부
    /// </returns>
    private static bool TouchesPath(Enemy enemy, Vector2 origin, Vector2 direction, float from, float to,
        float width, out float entry)
    {
        // 오프셋
        Vector2 offset = (Vector2)enemy.View.transform.position - origin;
        // along
        float along = Vector2.Dot(offset, direction);
        // across
        float across = offset.x * direction.y - offset.y * direction.x;
        // 반경
        float radius = width + EnemyRadius(enemy);
        // 깊이 Squared
        float depthSquared = radius * radius - across * across;
        // 깊이
        float depth = Mathf.Sqrt(Mathf.Max(0f, depthSquared));
        // 항목에 along 빼기 깊이 설정
        entry = along - depth;
        // 계산값 이상 계산값 그리고 계산값 이하 계산값 그리고
        // 계산값 더하기 계산값 이상 시작 반환
        return depthSquared >= 0f && entry <= to && along + depth >= from;
    }

    /// <summary>
    /// 기본공격 몬스터 타격
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    private void HitBasicEnemy(Attack attack, Enemy enemy)
    {
        BattleSkillEffect.PlayImpact(_effects, attack.Id, enemy.View.transform.position,
            attack.Direction, attack.CharacterSize);
        DamageEnemy(attack, enemy, attack.Start);
    }

    /// <summary>
    /// 대상목록 타격
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    private void HitTargets(Attack attack)
    {
        // 플레이어 벡터
        Vector2 player = attack.IsGrounded ? attack.Center : _player.transform.position;
        // 반경 Squared
        float radiusSquared = attack.Radius * attack.Radius;
        // targets
        var targets = Enemies
            // Where 처리
            // 몬스터 입력
            .Where(enemy => ((Vector2)enemy.View.transform.position - player).sqrMagnitude <= radiusSquared)
            // 순서 By 처리
            // 몬스터 입력
            .OrderBy(enemy => ((Vector2)enemy.View.transform.position - player).sqrMagnitude)
            // Take 처리
            .Take(attack.IsArea ? Enemies.Count : attack.Count)
            // 끝 배열 처리
            .ToArray();

        // 몬스터 순회 항목
        foreach (Enemy enemy in targets)
        {
            // 피해 몬스터
            DamageEnemy(attack, enemy, player);
        }
    }

    /// <summary>
    /// 피해 몬스터
    /// </summary>
    /// <param name="attack">
    /// 공격
    /// </param>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    private void DamageEnemy(Attack attack, Enemy enemy, Vector2 player)
    {
        // 피해
        float damage = attack.Damage;
        // 값 곱하기 1000 미만 계산값 더하기 계산값 더하기
        // 장비 값 확인
        if (Random.value * 1000f < _character.Critical + Skills.GetPassiveBonus(4) + TalentValue(TalentEffectType.CriticalChance) + EquipmentValue(GearEffect.CriticalChance) + EquipmentValue(GearEffect.CriticalChanceAndDamage))
        {
            // 피해에 1 더하기 계산값 나누기 계산값 더하기 계산값
            // 곱하기 계산값 나누기 계산값 곱함
            damage *= 1f + (_character.CriticalDamage + Skills.GetPassiveBonus(5) + TalentValue(TalentEffectType.CriticalDamage) + EquipmentValue(GearEffect.CriticalDamage) + EquipmentValue(GearEffect.CriticalChanceAndDamage)) / 1000f
                // 캐릭터 처리
                + _character.Passives[14] * _playerHealth.Current / (_character.BaseHealth * (1f + Skills.GetPassiveBonus(3) / 1000f));
        }
        // 반대 몬스터 여부 상자 확인
        if (!enemy.IsChest)
        {
            // 등급
            int grade = enemy.Monster.Grade;
            // 보너스
            int bonus = grade == 3 ? EquipmentValue(GearEffect.BossDamage)
                // 조건이 거짓일 때 사용할 값
                : grade == 1 ? EquipmentValue(GearEffect.NormalEnemyDamage) : 0;
            // 방어력
            float defense = enemy.Monster.Defense
                // Mathf 처리
                * (1f - Mathf.Clamp01(EquipmentValue(GearEffect.IgnoreDefense) / 1000f));
            // 피해에 계산값 곱하기 100 나누기 계산값 더하기
            // 계산값 곱함
            damage *= (1f + bonus / 1000f) * 100f / (100f + defense);
            // 반대 공격 여부 패시브 확인
            if (!attack.IsPassive)
            {
                // 피해에 속성 Passives 적용 설정
                damage = ApplyElementPassives(enemy, attack.Id, damage);
            }
        }
        // 공격 ID 같음 18 그리고 반대 몬스터 여부 상자
        // 확인
        if (attack.Id == 18 && !enemy.IsChest)
        {
            // 위치 위치
            Vector2 position = enemy.View.transform.position;
            // 몬스터 이동
            _moveEnemy(enemy, position + (position - player).normalized * .8f, player);
        }
        // 몬스터 체력에서 최댓값 차감
        enemy.Health -= Mathf.Max(1f, damage);
        // 피해 표시
        _hud.ShowDamage(enemy.View.transform.position, damage, false);
        // 몬스터 체력 이하 0 확인
        if (enemy.Health <= 0f)
        {
            // 몬스터 제거
            _removeEnemy(enemy);
        }
    }

    /// <summary>
    /// 속성 패시브목록 적용
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <returns>
    /// 속성 패시브목록 적용 결과
    /// </returns>
    private float ApplyElementPassives(Enemy enemy, int skillId, float damage)
    {
        // 속성
        int element = BattleSkills.GetActiveElement(skillId);
        // 위치 위치
        Vector2 position = enemy.View.transform.position;
        // 캐릭터 Passives 항목 초과 0 확인
        if (_character.Passives[2] > 0f)
        {
            // 몬스터 Marked By 다름 0 그리고 몬스터
            // Marked By 다름 스킬 ID 확인
            if (enemy.MarkedBy != 0 && enemy.MarkedBy != skillId)
            {
                // 표식 설정
                enemy.SetMark(0);
                // 피해에 1 더하기 캐릭터 Passives 항목 곱함
                damage *= 1f + _character.Passives[2];
                // 패시브 Feedback 재생
                PlayPassiveFeedback(19, position, .65f);
            }
            // 앞선 조건과 다른 경우
            else if (element == 0)
            {
                // 표식 설정
                enemy.SetMark(skillId);
            }
        }
        // 속성 같음 1 그리고 계산값 항목 초과 0 확인
        if (element == 1 && _character.Passives[4] > 0f)
        {
            // 몬스터 화상 시간 이하 0 확인
            if (enemy.BurnTime <= 0f)
            {
                // 패시브 Feedback 재생
                PlayPassiveFeedback(20, position, .55f);
            }
            // 몬스터 화상 시간에 2 설정
            enemy.BurnTime = 2f;
            // 몬스터 화상 피해에 피해 곱하기 계산값 항목 나누기 2
            // 설정
            enemy.BurnDamage = damage * _character.Passives[4] / 2f;
        }
        // 속성 같음 2 그리고 계산값 항목 초과 0 확인
        if (element == 2 && _character.Passives[7] > 0f)
        {
            // 몬스터 감속 시간 이하 0 확인
            if (enemy.SlowTime <= 0f)
            {
                // 패시브 Feedback 재생
                PlayPassiveFeedback(11, position, .6f);
            }
            // 몬스터 감속 시간에 2 설정
            enemy.SlowTime = 2f;
        }
        // 피해 반환
        return damage;
    }

    /// <summary>
    /// 패시브 타격 예약
    /// </summary>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <param name="visualId">
    /// 시각 효과 ID
    /// </param>
    public void QueuePassiveHit(int skillId, Vector2 position, float radius, float damage, int visualId = 0)
    {
        // 효과 ID
        int effectId = visualId == 0 ? skillId : visualId;
        // 반경에 스킬 범위 보너스목록 적용 설정
        radius = ApplySkillRangeBonuses(radius);
        // 피해에 스킬 피해 보너스목록 적용 설정
        damage = ApplySkillDamageBonuses(effectId, damage, true);
        // 공격목록 공격 생성 추가
        _attacks.Add(new Attack
        {
            // ID 계산
            Id = skillId,
            // 중심 계산
            Center = position,
            // 여부 Grounded 계산
            IsGrounded = true,
            // 여부 영역 계산
            IsArea = true,
            // 여부 패시브 계산
            IsPassive = true,
            // 반경 계산
            Radius = radius,
            // 피해 계산
            Damage = damage,
            // 대기 계산
            Delay = .15f,
            // 남은 계산
            Remaining = .25f,
            // 간격 계산
            Interval = 1f
        // 이어진 식을 마무리
        });
        // 패시브 Feedback 재생
        PlayPassiveFeedback(effectId, position, radius);
    }

    /// <summary>
    /// 패시브 피드백 재생
    /// </summary>
    /// <param name="visualId">
    /// 시각 효과 ID
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    public void PlayPassiveFeedback(int visualId, Vector2 position, float radius)
    {
        BattleSkillEffect.Play(_effects, _player.transform, visualId, _attackIcons[visualId - 1], position, radius, .65f, 1);
    }
}
