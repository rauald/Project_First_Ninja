using UnityEngine;

public sealed class BattleSkillEffect : MonoBehaviour, IPoolable
{
    // 없음 구분 값
    // Slash 구분 값
    // 투사체 구분 값
    // Orbit 구분 값
    // 지면 구분 값
    // Rise 구분 값
    // Fall 구분 값
    // 파동 구분 값
    // Burst 구분 값
    // 최대 구분 값
    private enum MotionType { None = -1, Slash, Projectile, Orbit, Ground, Rise, Fall, Wave, Burst, Max }

    // motions 배열
    private static readonly MotionType[] _motions =
    {
        MotionType.Slash, MotionType.Projectile, MotionType.Projectile, MotionType.Slash, MotionType.Slash, MotionType.Projectile,
        MotionType.Projectile, MotionType.Orbit, MotionType.Projectile, MotionType.Orbit, MotionType.Ground, MotionType.Rise,
        MotionType.Fall, MotionType.Ground, MotionType.Fall, MotionType.Rise, MotionType.Orbit, MotionType.Wave,
        MotionType.Burst, MotionType.Fall, MotionType.Wave, MotionType.Rise, MotionType.Burst, MotionType.Orbit
    };

    // 색상목록
    private static readonly Color[] _colors =
    {
        new(.82f, .77f, 1f), new(1f, .36f, .09f), new(.23f, .72f, 1f),
        new(.48f, .95f, .22f), new(.89f, .57f, .25f), new(.49f, 1f, .87f)
    };

    // 표시객체
    private SpriteRenderer _view;
    // 전투
    private BattleSession _battle;
    // caster 트랜스폼
    private Transform _caster;
    // 이동량
    private MotionType _motion;
    // 시작 벡터
    private Vector2 _start;
    // 끝 벡터
    private Vector2 _end;
    // 방향
    private Vector2 _direction;
    // tint 색상
    private Color _tint;
    // life
    private float _life;
    // 경과시간
    private float _elapsed;
    // 반경
    private float _radius;
    // 높이
    private float _height;
    // 각도
    private float _angle;
    // 단계
    private float _phase;
    // Accent 여부
    private bool _isAccent;
    // stroke 머티리얼
    private static Material _strokeMaterial;
    // strokes 배열
    private LineRenderer[] _strokes;
    // 기본공격 ID
    private int _basicId;
    // 캐릭터 크기
    private float _characterSize;
    // travel 시간
    private float _travelTime;
    // 충돌 여부
    private bool _isImpact;
    // 비행 Controlled 여부
    private bool _isFlightControlled;
    // PUDDLE SQUASH
    public const float PUDDLE_SQUASH = .47f;
    // 속성 색상목록
    private static readonly Color[] _elementalColors =
    {
        new(.22f, .13f, .34f), new(.66f, .40f, 1f), new(1f, .29f, .13f), new(1f, .39f, .23f),
        new(.18f, .65f, .97f), new(.22f, .74f, 1f), new(.64f, .82f, .24f), new(.51f, .78f, .27f),
        new(.94f, .46f, .23f), new(.66f, .43f, .27f), new(.43f, .86f, .79f), new(.42f, .93f, .80f)
    };

    // 기본공격 구분 값
    // 속성 구분 값
    // 충돌 구분 값
    // Feedback 구분 값
    internal enum Channel { Basic, Elemental, Impact, Feedback }

    // 자신을 대여한 풀에만 반환한다.
    // 풀
    private ObjectPool<BattleSkillEffect> _pool;

    /// <summary>
    /// 풀에서빌린 생성
    /// </summary>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="channel">
    /// 채널
    /// </param>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <returns>
    /// 풀에서빌린
    /// </returns>
    internal static BattleSkillEffect CreatePooled(Transform root, int id, Channel channel, BattleSession battle)
    {
        // 효과
        var effect = new GameObject($"Skill_{id}_{channel}").AddComponent<BattleSkillEffect>();
        // 부모 설정
        effect.transform.SetParent(root, false);
        // 효과 기본공격 ID에 channel 같음 Channel
        // Feedback에 따라 값 선택 설정
        effect._basicId = channel == Channel.Feedback ? 0 : id;
        // channel 같음 Channel Feedback 확인
        if (channel == Channel.Feedback)
            // 효과 표시객체에 컴포넌트 추가 설정
            effect._view = effect.gameObject.AddComponent<SpriteRenderer>();
        // 앞선 조건과 다른 경우
        else if (channel == Channel.Basic)
            // Ensure Strokes
            effect.EnsureStrokes(id is 1 or 4 ? 8 : 9);
        // 앞선 조건과 다른 경우
        else if (channel == Channel.Elemental && battle.GetElementalSprite(id - 7) != null)
            // 속성 레이어목록 생성
            effect.CreateElementalLayers(id == 8 ? 4 : id == 10 ? 1 : id == 14 ? 13 : id is 15 or 17 ? 7 : 1);
        // 앞선 조건과 다른 경우
        else if (channel == Channel.Impact && id == 13 && battle.GetElementalSprite(6) != null)
            // 속성 레이어목록 생성
            effect.CreateElementalLayers(7);
        // 앞선 조건과 다른 경우
        else
        {
            // Ensure Strokes
            effect.EnsureStrokes(channel == Channel.Impact ? 7 : id == 10 ? 5 : 12);
            // channel 같음 Channel 속성 확인
            if (channel == Channel.Elemental)
                // Ink 메시 생성
                effect.CreateInkMesh();
        }
        // 효과 반환
        return effect;
    }

    // 이전 타격 시간과 표시 상태는 반납 때 초기화한다.
    // 풀 대여 시 상태 초기화
    public void OnRent() { }

    // 풀 반납 시 상태 정리
    public void OnReturn()
    {
        // 풀에 빈 참조 설정
        _pool = null;
        // 경과시간에 0 설정
        _elapsed = 0f;
        // life에 0 설정
        _life = 0f;
        // 여부 충돌에 여부 비행 Controlled 설정값 거짓
        // 설정
        _isImpact = _isFlightControlled = false;
        // 전투에 빈 참조 설정
        _battle = null;
        // caster에 빈 참조 설정
        _caster = null;
        // 표시객체 다름 빈 참조 확인
        if (_view != null) _view.sprite = null;
        // ink 다름 빈 참조 확인
        if (_ink != null) _ink.Clear();
        // strokes 다름 빈 참조 확인
        if (_strokes != null)
            // stroke 순회 항목
            foreach (var stroke in _strokes) stroke.positionCount = 0;
        // 속성 레이어목록 다름 빈 참조 확인
        if (_elementalLayers != null)
            // 레이어 순회 항목
            foreach (var layer in _elementalLayers) layer.sprite = null;
    }

    /// <summary>
    /// 전투 스킬 효과 대여
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="channel">
    /// 채널
    /// </param>
    /// <returns>
    /// 전투 스킬 효과 대여 결과
    /// </returns>
    private static BattleSkillEffect Rent(BattleSession battle, int id, Channel channel)
    {
        // 풀
        var pool = battle.GetSkillPool(id, channel);
        // 효과
        var effect = pool.Rent(Vector3.zero, Quaternion.identity);
        // 효과 같음 빈 참조 확인
        if (effect == null)
            // 빈 참조 반환
            return null;

        // 효과 풀에 풀 설정
        effect._pool = pool;
        // 효과 전투에 전투 설정
        effect._battle = battle;
        // 효과 활성화에 참 설정
        effect.enabled = true;
        // 효과 반환
        return effect;
    }

    /// <summary>
    /// Sweep 절반 각도 조회
    /// </summary>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <returns>
    /// Sweep 절반 각도
    /// </returns>
    public static float GetSweepHalfAngle(int skillId) => skillId == 4 ? 68f : 60f;

    /// <summary>
    /// 기본공격 재생
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="end">
    /// 끝 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="characterSize">
    /// 캐릭터 크기
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="travelTime">
    /// 이동거리 시간
    /// </param>
    /// <returns>
    /// 기본공격 재생 결과
    /// </returns>
    public static BattleSkillEffect PlayBasic(BattleSession battle, int id, Vector2 start,
        Vector2 end, Vector2 direction, float characterSize, float radius, float travelTime)
    {
        // 효과
        var effect = CreateStrokes(battle, id, start, direction, characterSize, id is 1 or 4 ? 8 : 9);
        // 효과 같음 빈 참조 확인
        if (effect == null) return null;
        // 효과 끝에 끝 설정
        effect._end = end;
        // 효과 반경에 반경 설정
        effect._radius = radius;
        // 효과 travel 시간에 travel 시간 설정
        effect._travelTime = travelTime;
        // 효과 life에 travel 시간 더하기 0.15 설정
        effect._life = travelTime + .15f;
        // 효과 여부 비행 Controlled에 ID 패턴 일치
        // 여부 설정
        effect._isFlightControlled = id is 2 or 3 or 6;
        // 효과 여부 비행 Controlled 확인
        if (effect._isFlightControlled)
        {
            // 효과 끝에 시작 설정
            effect._end = start;
        }
        // 기본공격 그리기
        effect.RenderBasic();
        // 효과 반환
        return effect;
    }

    /// <summary>
    /// 비행 Pose 설정
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    public void SetFlightPose(Vector2 position, Vector2 direction)
    {
        _end = position;
        _direction = direction;
        RenderBasic();
    }

    // 비행 종료
    public void EndFlight()
    {
        _pool?.Return(this);
    }

    /// <summary>
    /// 속성 재생
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 속성 재생 결과
    /// </returns>
    public static BattleSkillEffect PlayElemental(BattleSession battle, int id,
        Vector2 start, Vector2 direction, int count)
    {
        // 전투 다름 빈 참조 그리고 속성 스프라이트 조회 다름
        // 빈 참조 확인
        if (battle != null && battle.GetElementalSprite(id - 7) != null)
        {
            // 스프라이트 효과
            var spriteEffect = Rent(battle, id, Channel.Elemental);
            // 스프라이트 효과 같음 빈 참조 확인
            if (spriteEffect == null) return null;
            // 스프라이트 효과 전투에 전투 설정
            spriteEffect._battle = battle;
            // 스프라이트 효과 기본공격 ID에 ID 설정
            spriteEffect._basicId = id;
            // 속성 레이어목록 생성
            spriteEffect.CreateElementalLayers(id == 8 ? 4 : id == 10 ? Mathf.Max(1, count) :
                // ID 계산
                id == 14 ? 13 : id is 15 or 17 ? 7 : 1);
            // 스프라이트 효과 활성화에 거짓 설정
            spriteEffect.enabled = false;
            // 스프라이트 효과 반환
            return spriteEffect;
        }
        // 효과
        var effect = CreateStrokes(battle, id, start, direction, 1f, id == 10 ? count * 3 + 2 : 12, Channel.Elemental);
        // 효과 같음 빈 참조 확인
        if (effect == null) return null;
        // 효과 ink 같음 빈 참조 확인
        if (effect._ink == null) effect.CreateInkMesh();
        // 효과 활성화에 거짓 설정
        effect.enabled = false;
        // 효과 반환
        return effect;
    }

    // 불 SHURIKEN ORBIT 반경 비율
    private const float FIRE_SHURIKEN_ORBIT_RADIUS_SCALE = .65f * 3f;

    /// <summary>
    /// 공전 오프셋 조회
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 공전 오프셋
    /// </returns>
    public static Vector2 GetOrbitOffset(float age, float radius, int index, int count)
    {
        return Unit(age * 4.8f + index * Mathf.PI * 2f / count) * (radius * FIRE_SHURIKEN_ORBIT_RADIUS_SCALE);
    }

    /// <summary>
    /// 웅덩이 중심 조회
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <returns>
    /// 웅덩이 중심
    /// </returns>
    public static Vector2 GetPuddleCenter(Vector2 center) => center + Vector2.down * .36f;

    /// <summary>
    /// 속성 Pose 설정
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="life">
    /// 수명
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    public void SetElementalPose(Vector2 start, Vector2 center, Vector2 direction, float radius,
        float age, float life, int count)
    {
        // 속성 레이어목록 다름 빈 참조 확인
        if (_elementalLayers != null)
        {
            // 속성 스프라이트목록 그리기
            RenderElementalSprites(start, center, direction, radius, age, life, count);
            // 함수 실행 종료
            return;
        }
        // 보간에 사용하는 진행 비율
        float t = Mathf.Clamp01(age / life);
        // 페이드
        float fade = Mathf.Clamp01((1f - t) * 5f);
        // bright 색상
        Color bright = Color.Lerp(_tint, Color.white, .68f);
        // 기본공격 ID 분기
        switch (_basicId)
        {
            // 7인 경우
            case 7:
            // 9인 경우
            case 9:
                // 속성 투사체 그리기
                RenderElementalProjectile(center, direction, radius, age, bright);
                // 현재 반복 또는 분기 종료
                break;
            // 8인 경우
            case 8:
                // Stroke
                Stroke(0, radius * 1.15f, radius * 1.15f, new Color(.075f, .045f, .12f), fade,
                    // 중심 빼기 계산값 곱하기 계산값 곱하기 0.16 인수
                    // 전달
                    center - Vector2.right * radius * .16f, center + Vector2.right * radius * .16f);
                // 반복인덱스 이하 7 동안 반복
                // 반복인덱스
                for (int i = 1; i <= 7; i++)
                {
                    // 호 추첨
                    DrawArc(i, center, radius * (.24f + i * .095f), .78f, age * 5f + i * .8f,
                        // 4.3 인수 전달
                        4.3f, .11f, i % 3 == 0 ? bright : _tint, fade * (1f - i * .055f));
                }
                // 맥동 추첨
                DrawPulse(8, center, radius, age, .2f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 10인 경우
            case 10:
                // 호 추첨
                DrawArc(0, center, radius * FIRE_SHURIKEN_ORBIT_RADIUS_SCALE, 1f, 0f, Mathf.PI * 2f, .042f, _tint, fade * .55f);
                // 반복인덱스 미만 개수 동안 반복
                // 반복인덱스
                for (int i = 0; i < count; i++)
                {
                    // blade 벡터
                    Vector2 blade = center + GetOrbitOffset(age, radius, i, count);
                    // 레이어
                    int layer = 1 + i * 3;
                    // Teeth 추첨
                    DrawTeeth(layer, blade, radius * .25f, 4, .37f, age * 24f + i, .13f, bright, fade);
                    // Teeth 추첨
                    DrawTeeth(layer + 1, blade, radius * .19f, 4, .47f, age * 24f + i, .17f, _tint, fade);
                    // 호 추첨
                    DrawArc(layer + 2, blade, radius * .32f, 1f, age * 8f, 4.5f, .06f, _tint, fade * .8f);
                }
                // 맥동 추첨
                DrawPulse(count * 3 + 1, center, radius, age, .4f, fade * .45f);
                // 현재 반복 또는 분기 종료
                break;
            // 11인 경우
            case 11:
                // 중심에 Puddle 중심 조회 설정
                center = GetPuddleCenter(center);
                // Stroke
                Stroke(0, radius * .49f, radius * .49f, new Color(.10f, .36f, .68f), .49f,
                    // 중심 빼기 계산값 곱하기 계산값 곱하기 0.56 인수
                    // 전달
                    center - Vector2.right * radius * .56f, center + Vector2.right * radius * .56f);
                // 반복인덱스 이하 5 동안 반복
                // 반복인덱스
                for (int i = 1; i <= 5; i++)
                {
                    // 호 추첨
                    DrawArc(i, center, radius * (.23f + i * .11f), .43f, age * .85f + i,
                        // 4.4 인수 전달
                        4.4f, .075f, i % 2 == 0 ? bright : _tint, .48f);
                }
                // 맥동 추첨
                DrawPulse(6, center, radius, age, .4f, .55f, PUDDLE_SQUASH);
                // 현재 반복 또는 분기 종료
                break;
            // 12인 경우
            case 12:
            // 16인 경우
            case 16:
                // 열 그리기
                RenderColumn(center, radius, t, _basicId == 16, bright);
                // 현재 반복 또는 분기 종료
                break;
            // 13인 경우
            case 13:
                // fruit 벡터
                Vector2 fruit = Vector2.Lerp(start, center, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 1.55f);
                // Stroke
                Stroke(0, .43f, .40f, new Color(.63f, .24f, .13f), 1f, fruit - Vector2.right * .06f, fruit);
                // Stroke
                Stroke(1, .24f, .17f, _tint, 1f, fruit, fruit + Unit(age * 18f) * .14f);
                // Stroke
                Stroke(2, .08f, .025f, bright, 1f, fruit + Unit(age * 18f) * .15f, fruit + Unit(age * 18f) * .32f);
                // 호 추첨
                DrawArc(3, fruit, .27f, 1f, -age * 13f, 4.7f, .04f, bright, .8f);
                // 현재 반복 또는 분기 종료
                break;
            // 14인 경우
            case 14:
                // 반복인덱스 미만 9 동안 반복
                // 반복인덱스
                for (int i = 0; i < 9; i++)
                {
                    // mote 벡터
                    Vector2 mote = center + Unit(age * .9f + i * 2.4f) * (radius * (.16f + i * .087f));
                    // Stroke
                    Stroke(i, radius * .39f, radius * .27f, i % 3 == 0 ? bright : _tint,
                        // 페이드 곱하기 0.26 인수 전달
                        fade * .26f, mote - Vector2.right * .13f, mote + Vector2.right * .13f);
                }
                // 맥동 추첨
                DrawPulse(9, center, radius, age, .4f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 15인 경우
            case 15:
                // 운석 그리기
                RenderMeteor(center, radius, age, bright);
                // 현재 반복 또는 분기 종료
                break;
            // 17인 경우
            case 17:
                // 호 추첨
                DrawArc(0, center, radius * .94f, .92f, 0f, Mathf.PI * 2f, .05f, _tint, fade * .7f);
                // Teeth 추첨
                DrawTeeth(1, center, radius * .8f, 13, .81f, age * 16f, .15f, bright, fade);
                // Teeth 추첨
                DrawTeeth(2, center, radius * .69f, 13, .83f, age * 16f, .32f, _tint, fade * .8f);
                // 호 추첨
                DrawArc(3, center, radius * .24f, 1f, age * 16f, 5.1f, .17f, bright, fade);
                // 맥동 추첨
                DrawPulse(4, center, radius, age, .4f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 18인 경우
            case 18:
                // 반복인덱스 미만 8 동안 반복
                // 반복인덱스
                for (int i = 0; i < 8; i++)
                {
                    // 호 추첨
                    DrawArc(i, center, radius * (.18f + .81f * t), .93f,
                        // 계산값 곱하기 계산값 곱하기 0.25 더하기 경과시간
                        // 곱하기 5.4 인수 전달
                        i * Mathf.PI * .25f + age * 5.4f, .66f + .15f * t, .13f,
                        // 계산값 나머지 계산값 같음 0에 따라 값 선택 인수
                        // 전달
                        i % 2 == 0 ? bright : _tint, 1f - t);
                }
                // 현재 반복 또는 분기 종료
                break;
        }
        // Brushwork 그리기
        RenderBrushwork(start, center, direction, radius, age, t, count);
    }

    // 속성 레이어목록
    private SpriteRenderer[] _elementalLayers;

    /// <summary>
    /// 속성 레이어목록 생성
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    private void CreateElementalLayers(int count)
    {
        // existing
        int existing = _elementalLayers?.Length ?? 0;
        // 개수 이하 existing 확인
        if (count <= existing) return;
        // Resize 배열
        System.Array.Resize(ref _elementalLayers, count);
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = existing; i < count; i++)
        {
            // 레이어
            var layer = new GameObject("Sprite");
            // 부모 설정
            layer.transform.SetParent(transform, false);
            // 속성 레이어목록 항목에 컴포넌트 추가 설정
            _elementalLayers[i] = layer.AddComponent<SpriteRenderer>();
            // 속성 레이어목록 항목 정렬 순서에 기본공격 ID 같음
            // 11에 따라 값 선택 설정
            _elementalLayers[i].sortingOrder = _basicId == 11 ? -2 : 8 + i;
        }
    }

    /// <summary>
    /// 배치 스프라이트
    /// </summary>
    /// <param name="layer">
    /// 레이어
    /// </param>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="angle">
    /// 각도
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <param name="squash">
    /// squash
    /// </param>
    /// <param name="frame">
    /// 프레임
    /// </param>
    private void PlaceSprite(int layer, int slot, Vector2 position, float size,
        float angle = 0f, float alpha = 1f, float squash = 1f, int frame = 0)
    {
        // 표시객체
        SpriteRenderer view = _elementalLayers[layer];
        // 스프라이트
        Sprite sprite = _battle.GetElementalSprite(slot, frame);
        // 표시객체 스프라이트에 스프라이트 설정
        view.sprite = sprite;
        // 스프라이트 같음 빈 참조 확인
        if (sprite == null) return;
        // 위치 And 회전 설정
        view.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        // 비율
        float scale = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        // 트랜스폼 로컬 비율에 벡터 3 생성 설정
        view.transform.localScale = new Vector3(scale, scale * squash, 1f);
        // 표시객체 색상에 색상 생성 설정
        view.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
    }

    /// <summary>
    /// 속성 스프라이트목록 그리기
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="life">
    /// 수명
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void RenderElementalSprites(Vector2 start, Vector2 center, Vector2 direction, float radius,
        float age, float life, int count)
    {
        // 슬롯
        int slot = _basicId - 7;
        // 보간에 사용하는 진행 비율
        float t = Mathf.Clamp01(age / life);
        // 페이드
        float fade = Mathf.Clamp01((1f - t) * 6f);
        // 방향
        float facing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        // 기본공격 ID 분기
        switch (_basicId)
        {
            // 7인 경우
            case 7:
                // Place 스프라이트
                PlaceSprite(0, slot, center, radius * 1.3f, facing);
                // 현재 반복 또는 분기 종료
                break;
            // 8인 경우
            case 8:
                // 반복인덱스 미만 3 동안 반복
                // 반복인덱스
                for (int i = 0; i < 3; i++)
                {
                    // 단계
                    float phase = Mathf.Repeat(age * 1.55f + i / 3f, 1f);
                    // Place 스프라이트
                    PlaceSprite(i, slot, center, radius * Mathf.Lerp(3.1f, 1f, phase), 0f,
                        // 0.42 곱하기 페이드 곱하기 사인계산 인수 전달
                        .42f * fade * Mathf.Sin(phase * Mathf.PI));
                }
                // Place 스프라이트
                PlaceSprite(3, slot, center, radius * 2f, 0f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 9인 경우
            case 9:
                // Place 스프라이트
                PlaceSprite(0, slot, center, radius * (1.54f + .05f * Mathf.Sin(age * 29f)), facing + 151f);
                // 현재 반복 또는 분기 종료
                break;
            // 10인 경우
            case 10:
                // 반복인덱스 미만 속성 레이어목록 길이 동안 반복
                // 반복인덱스
                for (int i = 0; i < _elementalLayers.Length; i++)
                    // Place 스프라이트
                    PlaceSprite(i, slot, center + GetOrbitOffset(age, radius, i, count),
                        // 반경 곱하기 0.57 인수 전달
                        radius * .57f, -age * 900f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 11인 경우
            case 11:
                // Place 스프라이트
                PlaceSprite(0, slot, GetPuddleCenter(center), radius * 2f, 0f, .9f, PUDDLE_SQUASH);
                // 현재 반복 또는 분기 종료
                break;
            // 12인 경우
            case 12:
                // 프레임
                int frame = Mathf.Min(7, Mathf.FloorToInt(t * 8f));
                // Place 스프라이트
                PlaceSprite(0, slot, center + Vector2.up * radius * .68f, radius * 2.35f,
                    // 0 인수 전달
                    0f, fade, 1f, frame);
                // 현재 반복 또는 분기 종료
                break;
            // 13인 경우
            case 13:
                // Place 스프라이트
                PlaceSprite(0, slot, Vector2.Lerp(start, center, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 1.1f),
                    // 반경 곱하기 0.66 인수 전달
                    radius * .66f, -t * 165f);
                // 현재 반복 또는 분기 종료
                break;
            // 14인 경우
            case 14:
                // 반복인덱스 미만 12 동안 반복
                // 반복인덱스
                for (int i = 0; i < 12; i++)
                {
                    // 단계
                    float phase = Mathf.Repeat(age * .63f + i / 12f, 1f);
                    // 오프셋
                    Vector2 offset = Unit(i * 2.39996f + phase * .4f) * (radius * .77f * phase);
                    // Place 스프라이트
                    PlaceSprite(i, 12, center + offset, radius * (.45f + phase * 1.25f), i * 29f,
                        // 페이드 곱하기 사인계산 인수 전달
                        fade * Mathf.Sin(phase * Mathf.PI), 1f, i % 7);
                }
                // Place 스프라이트
                PlaceSprite(12, slot, center, radius * .8f, 0f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 15인 경우
            case 15:
                // fall
                float fall = Mathf.Clamp01(age / .43f);
                // fall 미만 1 확인
                if (fall < 1f)
                {
                    // head 벡터
                    Vector2 head = center + Vector2.up * (4.2f * (1f - fall * fall));
                    // 반복인덱스 미만 6 동안 반복
                    // 반복인덱스
                    for (int i = 0; i < 6; i++)
                    {
                        // 단계
                        float phase = Mathf.Repeat(age * 5f + i / 6f, 1f);
                        // Place 스프라이트
                        PlaceSprite(i, 12, head + new Vector2((i - 2.5f) * radius * .08f, phase * radius * 1.35f),
                            // 반경 곱하기 계산값 더하기 계산값 인수 전달
                            radius * (.18f + phase * .42f), 0f, fall * (1f - phase), 2.2f, i);
                        // 속성 레이어목록 항목 색상에 색상 생성 설정
                        _elementalLayers[i].color = new Color(.92f, .72f, .56f, fall * (1f - phase));
                    }
                    // Place 스프라이트
                    PlaceSprite(6, slot, head + Vector2.up * radius * .38f, radius * .9f);
                }
                // 앞선 조건과 다른 경우
                else
                {
                    // Fragments 그리기
                    RenderFragments(slot, center, radius, (age - .43f) / .22f);
                }
                // 현재 반복 또는 분기 종료
                break;
            // 16인 경우
            case 16:
                // rise
                float rise = Mathf.Clamp01(t * 4f);
                // 이동단위
                int step = Mathf.Clamp(Mathf.CeilToInt(rise * 12f), 1, 12);
                // visible 스프라이트
                Sprite visible = _battle.GetElementalSprite(slot, step);
                // full 스프라이트
                Sprite full = _battle.GetElementalSprite(slot);
                // pillar 비율
                float pillarScale = radius * 1.25f / Mathf.Max(full.bounds.size.x, full.bounds.size.y);
                // 높이
                float height = visible.bounds.size.y * pillarScale;
                // Place 스프라이트
                PlaceSprite(0, slot, center + Vector2.up * (height * .5f),
                    // 최댓값 곱하기 pillar 비율 인수 전달
                    Mathf.Max(visible.bounds.size.x, visible.bounds.size.y) * pillarScale, 0f, fade * rise, 1f, step);
                // 현재 반복 또는 분기 종료
                break;
            // 17인 경우
            case 17:
                // 반복인덱스 미만 6 동안 반복
                // 반복인덱스
                for (int i = 0; i < 6; i++)
                {
                    // disperse
                    float disperse = 1f - fade;
                    // Place 스프라이트
                    PlaceSprite(i, 11, center + Unit(i * Mathf.PI / 3f + age * 6f) * (radius * disperse),
                        // 반경 곱하기 0.6 인수 전달
                        radius * .6f, -age * 480f + i * 60f, Mathf.Sin(disperse * Mathf.PI) * .55f);
                }
                // Place 스프라이트
                PlaceSprite(6, slot, center, radius * (1.55f + Mathf.Clamp01(age * 8f) * .45f),
                    // 음수 경과시간 곱하기 720 인수 전달
                    -age * 720f, fade);
                // 현재 반복 또는 분기 종료
                break;
            // 18인 경우
            case 18:
                // Place 스프라이트
                PlaceSprite(0, slot, center, radius * Mathf.Lerp(.28f, 2f, t), -t * 265f, 1f - t);
                // 현재 반복 또는 분기 종료
                break;
        }
    }

    /// <summary>
    /// 파편목록 그리기
    /// </summary>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    private void RenderFragments(int slot, Vector2 center, float radius, float t)
    {
        // 반복인덱스
        for (int i = 0; i < _elementalLayers.Length; i++)
        {
            // travel
            float travel = Mathf.Sqrt(Mathf.Clamp01(t));
            // 오프셋
            Vector2 offset = Unit(i * 2.39996f) * (radius * travel * (.38f + i * .05f));
            PlaceSprite(i, slot, center + offset + Vector2.up * (radius * Mathf.Sin(travel * Mathf.PI) * .3f),
                radius * (.23f + i % 3 * .055f), (i - 3) * t * 110f, 1f - t, 1f, i + 1);
        }
    }

    // Filled brush strokes share one
    // mesh so that even a
    // many-bladed orbit uses one
    // accent renderer.
    // ink
    private Mesh _ink;
    // 정점목록
    private readonly System.Collections.Generic.List<Vector3> _vertices = new();
    // pigment
    private readonly System.Collections.Generic.List<Color32> _pigment = new();
    // 인덱스목록
    private readonly System.Collections.Generic.List<int> _indices = new();

    // Ink 메시 생성
    private void CreateInkMesh()
    {
        // 레이어
        var layer = new GameObject("Brushwork");
        // 부모 설정
        layer.transform.SetParent(transform, false);
        // ink에 메시 생성 설정
        _ink = new Mesh { name = "Elemental brushwork" };
        // 표식 Dynamic
        _ink.MarkDynamic();
        // shared 메시에 ink 설정
        layer.AddComponent<MeshFilter>().sharedMesh = _ink;
        // 렌더러
        var renderer = layer.AddComponent<MeshRenderer>();
        // 렌더러 shared 머티리얼에 stroke 머티리얼
        // 설정
        renderer.sharedMaterial = _strokeMaterial;
        // 렌더러 정렬 순서에 기본공격 ID 같음 11에 따라 값
        // 선택 설정
        renderer.sortingOrder = _basicId == 11 ? -1 : 12 + _strokes.Length;
    }

    // 전투 스킬 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        if (_ink != null) Destroy(_ink);
    }

    /// <summary>
    /// Brush
    /// </summary>
    /// <param name="a">
    /// 첫번째 벡터
    /// </param>
    /// <param name="b">
    /// 두번째 벡터
    /// </param>
    /// <param name="c">
    /// 세번째 벡터
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="body">
    /// 몸체 색상
    /// </param>
    /// <param name="tip">
    /// tip 색상
    /// </param>
    private void Brush(Vector2 a, Vector2 b, Vector2 c, float width, Color body, Color tip)
    {
        // steps
        const int steps = 12;
        // 내부인덱스 이하 steps 동안 반복
        // 내부인덱스
        for (int j = 0; j <= steps; j++)
        {
            // 가로UV
            float u = j / (float)steps;
            // 접선 벡터
            Vector2 tangent = Vector2.Lerp(b - a, c - b, u).normalized;
            // p 벡터
            Vector2 p = Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(b, c, u), u);
            // 개수 벡터
            Vector2 n = new Vector2(-tangent.y, tangent.x) * (width * Mathf.Sin(Mathf.PI * u) * (1.35f - u));
            // 반복인덱스
            int k = _vertices.Count;
            // 로컬 벡터
            Vector2 local = transform.InverseTransformPoint(p);
            // 오프셋
            Vector2 offset = transform.InverseTransformVector(n);
            // 정점목록 로컬 더하기 오프셋 추가
            _vertices.Add(local + offset);
            // 정점목록 로컬 빼기 오프셋 추가
            _vertices.Add(local - offset);
            // 색상
            Color32 color = Color.Lerp(body, tip, u);
            // pigment 색상 추가
            _pigment.Add(color);
            // pigment 색상 추가
            _pigment.Add(color);
            // 내부인덱스 같음 0 확인
            if (j == 0) continue;
            // 인덱스목록 반복인덱스 빼기 2 추가
            _indices.Add(k - 2); _indices.Add(k); _indices.Add(k - 1);
            // 인덱스목록 반복인덱스 빼기 1 추가
            _indices.Add(k - 1); _indices.Add(k); _indices.Add(k + 1);
        }
    }

    /// <summary>
    /// Brushwork 그리기
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="dir">
    /// 방향
    /// </param>
    /// <param name="r">
    /// r
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void RenderBrushwork(Vector2 start, Vector2 center, Vector2 dir, float r, float age, float t, int count)
    {
        // 정점목록 비우기
        _vertices.Clear();
        // 인덱스목록 비우기
        _indices.Clear();
        // pigment 비우기
        _pigment.Clear();
        // 측면 벡터
        Vector2 side = new(-dir.y, dir.x);
        // ink 색상
        Color ink = Color.Lerp(_tint, new Color(.035f,.018f,.09f), .67f);
        // light 색상
        Color light = Color.Lerp(_tint, Color.white, .82f);
        // flare 색상
        Color flare = _basicId is 9 or 10 or 15 ? new Color(1f,.76f,.19f) : _tint;
        // 페이드
        float fade = _basicId == 11 ? 1f : Mathf.Clamp01((1f-t)*7f);
        // ink 첫번째에 light 첫번째 설정값 flare
        // 첫번째 설정값 페이드 설정
        ink.a = light.a = flare.a = fade;
        // marks
        int marks = _basicId == 10 ? count * 4 : 8;
        // 반복인덱스 미만 marks 동안 반복
        // 반복인덱스
        for (int i = 0; i < marks; i++)
        {
            // 각도
            float angle = i * Mathf.PI * .25f;
            // 단계
            float phase = Mathf.Repeat(age * 1.9f + i * .381966f, 1f);
            // ray 벡터
            Vector2 ray = Unit(angle);
            // cross 벡터
            Vector2 cross = new(-ray.y, ray.x);
            // 첫번째 벡터
            // 두번째 벡터
            // 세번째 벡터
            Vector2 a, b, c;
            // 너비
            float width;
            // 기본공격 ID 분기
            switch (_basicId)
            {
                // 7인 경우
                case 7:
                // 9인 경우
                case 9:
                    // lane
                    float lane = (i - 3.5f) / 4f;
                    // 첫번째에 중심 더하기 계산값 곱하기 계산값 빼기 계산값
                    // 곱하기 계산값 곱하기 계산값 설정
                    a = center + side * (lane * r * .48f) - dir * r * (.8f + .4f * phase);
                    // 두번째에 중심 더하기 계산값 곱하기 계산값 곱하기
                    // 계산값 설정
                    b = center + side * r * (lane * .34f + .08f * Mathf.Sin(age*22f+i));
                    // 세번째에 중심 더하기 계산값 곱하기 계산값 더하기
                    // 계산값 곱하기 계산값 곱하기 0.15 설정
                    c = center + dir*r*(.38f-.34f*lane*lane) + side*r*lane*.15f;
                    // 너비에 r 곱하기 계산값에 따라 값 선택 설정
                    width = r * (_basicId == 7 ? .085f : .105f);
                    // 현재 반복 또는 분기 종료
                    break;
                // 10인 경우
                case 10:
                    // hub 벡터
                    Vector2 hub = center + GetOrbitOffset(age,r,i/4,count);
                    // ray에 Unit 설정
                    ray = Unit(age*24f + i*Mathf.PI*.5f + i/4);
                    // cross에 새 인스턴스 생성 설정
                    cross = new(-ray.y,ray.x);
                    // 첫번째에 hub 더하기 계산값 곱하기 계산값 곱하기
                    // 0.025 설정
                    a=hub+cross*r*.025f; b=hub+ray*r*.27f; c=b+cross*r*.18f;
                    // 너비에 r 곱하기 0.066 설정
                    width=r*.066f;
                    // 현재 반복 또는 분기 종료
                    break;
                // 12인 경우
                case 12:
                // 16인 경우
                case 16:
                    // rise
                    float rise = Mathf.Clamp01(t*3.2f);
                    // 가로 좌표
                    float x = (i-3.5f)*.105f;
                    // 첫번째에 중심 더하기 계산값 곱하기 계산값 곱하기
                    // 0.7 설정
                    a=center+Vector2.right*x*r*.7f;
                    // 두번째에 첫번째 더하기 계산값 곱하기 계산값 곱하기
                    // rise 설정
                    b=a+new Vector2(x*.8f,.46f)*r*rise;
                    // 세번째에 중심 더하기 계산값 곱하기 계산값 곱하기
                    // rise 설정
                    c=center+new Vector2(x*(_basicId==12?1.7f:1f),(.65f+.43f*Mathf.Cos(x*4f)))*r*rise;
                    // 너비에 r 곱하기 계산값 곱하기 rise 설정
                    width=r*(_basicId==12?.085f:.13f)*rise;
                    // 현재 반복 또는 분기 종료
                    break;
                // 13인 경우
                case 13:
                    // fruit 벡터
                    Vector2 fruit=Vector2.Lerp(start,center,t)+Vector2.up*(Mathf.Sin(t*Mathf.PI)*1.55f);
                    // ray에 Unit 설정
                    ray=Unit(angle+age*11f);
                    // 첫번째에 fruit 설정
                    a=fruit; b=fruit+ray*.28f; c=b+new Vector2(-ray.y,ray.x)*(.15f+t*.14f);
                    // 너비에 0.064 설정
                    width=.064f;
                    // 현재 반복 또는 분기 종료
                    break;
                // 15인 경우
                case 15:
                    // fall
                    float fall=Mathf.Clamp01(age/.43f);
                    // head 벡터
                    Vector2 head=center+new Vector2(.45f,4.2f)*(1f-fall*fall);
                    // 첫번째에 head 더하기 계산값 곱하기 계산값 곱하기
                    // 0.08 설정
                    a=head+ray*r*.08f;
                    // 두번째에 head 더하기 계산값 곱하기 계산값 곱하기
                    // 0.36 설정
                    b=head+ray*r*.36f;
                    // 세번째에 fall 미만 1에 따라 값 선택 설정
                    c=fall<1f ? b+Vector2.up*r*(.55f+phase*.47f) : head+ray*r*(.55f+(age-.43f)*2f);
                    // 너비에 r 곱하기 0.11 설정
                    width=r*.11f;
                    // 현재 반복 또는 분기 종료
                    break;
                // 일치하는 분기가 없을 때
                default:
                    // spin
                    float spin = _basicId == 8 ? -age*3f : _basicId == 17 ? age*16f : age*1.6f;
                    // 비율
                    float scale = _basicId == 18 ? .18f+.82f*t : 1f;
                    // squash
                    float squash = _basicId == 11 ? PUDDLE_SQUASH : _basicId==14?.72f:1f;
                    // 모양 벡터
                    Vector2 shape=new(r*scale,r*scale*squash);
                    // turn
                    float turn=angle+spin;
                    // 내부
                    float inner=_basicId==17?.32f:_basicId==8?.18f:.38f;
                    // 첫번째에 중심 더하기 비율 벡터 2 설정
                    a=center+Vector2.Scale(Unit(turn)*inner,shape);
                    // 두번째에 중심 더하기 비율 벡터 2 설정
                    b=center+Vector2.Scale(Unit(turn+.86f)*1.12f,shape);
                    // 세번째에 중심 더하기 비율 벡터 2 설정
                    c=center+Vector2.Scale(Unit(turn+(_basicId==17?.72f:1.85f))*(.88f+.09f*phase),shape);
                    // 너비에 r 곱하기 비율 곱하기 계산값에 따라 값 선택
                    // 설정
                    width=r*scale*(_basicId==14?.14f:_basicId==11?.035f:.078f);
                    // 현재 반복 또는 분기 종료
                    break;
            }
            // Brush
            Brush(a,b,c,width,ink,flare);
            // Brush
            Brush(Vector2.Lerp(a,b,.22f),b,c,width*.28f,flare,light);
        }
        // ink 비우기
        _ink.Clear();
        // 정점목록 설정
        _ink.SetVertices(_vertices);
        // 색상목록 설정
        _ink.SetColors(_pigment);
        // 삼각형목록 설정
        _ink.SetTriangles(_indices,0);
    }
    /// <summary>
    /// 충돌 재생
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="characterSize">
    /// 캐릭터 크기
    /// </param>
    public static void PlayImpact(BattleSession battle, int id, Vector2 center,
        Vector2 direction, float characterSize)
    {
        // ID 같음 13 그리고 속성 스프라이트 조회 다름 빈
        // 참조 확인
        if (id == 13 && battle.GetElementalSprite(6) != null)
        {
            // burst
            var burst = Rent(battle, id, Channel.Impact);
            // burst 같음 빈 참조 확인
            if (burst == null) return;
            // burst 전투에 전투 설정
            burst._battle = battle;
            // burst 기본공격 ID에 ID 설정
            burst._basicId = id;
            // burst 시작에 중심 설정
            burst._start = center;
            // burst 캐릭터 크기에 캐릭터 크기 설정
            burst._characterSize = characterSize;
            // burst 여부 충돌에 참 설정
            burst._isImpact = true;
            // burst life에 0.28 설정
            burst._life = .28f;
            // 속성 레이어목록 생성
            burst.CreateElementalLayers(7);
            // Fragments 그리기
            burst.RenderFragments(6, center, characterSize, 0f);
            // 함수 실행 종료
            return;
        }
        // 효과
        var effect = CreateStrokes(battle, id, center, direction, characterSize, 7, Channel.Impact);
        // 효과 같음 빈 참조 확인
        if (effect == null) return;
        // 효과 여부 충돌에 참 설정
        effect._isImpact = true;
        // 효과 life에 0.24 설정
        effect._life = .24f;
        // 충돌 그리기
        effect.RenderImpact();
    }

    /// <summary>
    /// 획목록 생성
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="characterSize">
    /// 캐릭터 크기
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="channel">
    /// 채널
    /// </param>
    /// <returns>
    /// 획목록
    /// </returns>
    private static BattleSkillEffect CreateStrokes(BattleSession battle, int id,
        Vector2 origin, Vector2 direction, float characterSize, int count, Channel channel = Channel.Basic)
    {
        // 표시객체
        var view = Rent(battle, id, channel);
        // 표시객체 같음 빈 참조 확인
        if (view == null)
            // 빈 참조 반환
            return null;

        // 표시객체 시작에 시작점 설정
        view._start = origin;
        // 표시객체 방향에 방향 설정
        view._direction = direction;
        // 표시객체 캐릭터 크기에 캐릭터 크기 설정
        view._characterSize = characterSize;
        // 표시객체 tint에 ID 이하 6에 따라 값 선택 설정
        view._tint = id <= 6 ? _colors[id - 1] : _elementalColors[id - 7];
        // Ensure Strokes
        view.EnsureStrokes(count);
        // 표시객체 반환
        return view;
    }

    // 처음 준비한 선을 재사용하고 스킬 단계가 요구하는
    // 수량만 추가한다.
    /// <summary>
    /// Ensure 획목록
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    private void EnsureStrokes(int count)
    {
        // existing
        int existing = _strokes?.Length ?? 0;
        // 개수 이하 existing 확인
        if (count <= existing) return;
        // stroke 머티리얼 같음 빈 참조 확인
        if (_strokeMaterial == null)
            // stroke 머티리얼에 머티리얼 생성 설정
            _strokeMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };

        // Resize 배열
        System.Array.Resize(ref _strokes, count);
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = existing; i < count; i++)
        {
            // 레이어
            var layer = new GameObject("Stroke");
            // 부모 설정
            layer.transform.SetParent(transform, false);
            // stroke
            var stroke = layer.AddComponent<LineRenderer>();
            // stroke shared 머티리얼에 stroke
            // 머티리얼 설정
            stroke.sharedMaterial = _strokeMaterial;
            // stroke 정렬 순서에 기본공격 ID 같음 11에
            // 따라 값 선택 설정
            stroke.sortingOrder = _basicId == 11 ? -2 : 8 + i;
            // stroke 위치 개수에 0 설정
            stroke.positionCount = 0;
            // stroke num Cap 정점목록에 3 설정
            stroke.numCapVertices = 3;
            // stroke num Corner 정점목록에 2 설정
            stroke.numCornerVertices = 2;
            // strokes 항목에 stroke 설정
            _strokes[i] = stroke;
        }
    }

    /// <summary>
    /// 속성 투사체 그리기
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="bright">
    /// bright 색상
    /// </param>
    private void RenderElementalProjectile(Vector2 center, Vector2 direction, float radius, float age, Color bright)
    {
        // 일반 벡터
        Vector2 normal = new(-direction.y, direction.x);
        // 기본공격 ID 같음 7 확인
        if (_basicId == 7)
        {
            // 반복인덱스 미만 4 동안 반복
            // 반복인덱스
            for (int i = 0; i < 4; i++)
            {
                // 레이어
                int layer = i;
                // 너비
                float width = radius * (.46f - i * .04f);
                // 기본 지점
                Vector2 basePoint = center - direction * (.14f * i);
                // Stroke 시작
                BeginStroke(layer, 23, .23f - i * .04f, .15f - i * .02f,
                    // 반복인덱스 같음 0에 따라 값 선택 인수 전달
                    i == 0 ? new Color(.055f, .035f, .075f) : _tint, 1f - i * .19f);
                // 내부인덱스 이하 22 동안 반복
                // 내부인덱스
                for (int j = 0; j <= 22; j++)
                {
                    // 각도
                    float angle = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, j / 22f);
                    // 위치 설정
                    _strokes[layer].SetPosition(j, basePoint + width * (normal * Mathf.Sin(angle)
                        // 방향 처리
                        + direction * (.55f * Mathf.Cos(angle))));
                }
            }
            // Stroke
            Stroke(4, .12f, .02f, bright, .65f, center + direction * radius * .28f, center + direction * radius * .45f);
            // 함수 실행 종료
            return;
        }
        // 크기
        float size = radius * .25f;
        // Stroke
        Stroke(0, size, size * .94f, _tint, 1f, center - direction * size * .38f, center);
        // Stroke
        Stroke(1, size * .69f, size * .58f, new Color(1f, .68f, .22f), 1f,
            // 중심 빼기 계산값 곱하기 계산값 곱하기 0.2 인수
            // 전달
            center - direction * size * .20f, center + direction * size * .12f);
        // Stroke
        Stroke(2, size * .36f, size * .28f, new Color(1f, .92f, .58f), 1f, center, center + direction * size * .21f);
        // 반복인덱스 미만 11 동안 반복
        // 반복인덱스
        for (int i = 3; i < 11; i++)
        {
            // 단계
            float phase = Mathf.Repeat(age * 5.5f + i * .138f, 1f);
            // ember 벡터
            Vector2 ember = center - direction * size * (1f + phase * 2.8f)
                // 일반 처리
                + normal * Mathf.Sin(i * 3f + age * 20f) * (size * .53f * phase);
            // Stroke
            Stroke(i, size * .34f, .012f, i % 2 == 0 ? bright : _tint,
                // 1 빼기 단계 인수 전달
                1f - phase, ember, ember - direction * size * (.22f + phase));
        }
    }

    /// <summary>
    /// 열 그리기
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    /// <param name="stone">
    /// stone 여부
    /// </param>
    /// <param name="bright">
    /// bright 색상
    /// </param>
    private void RenderColumn(Vector2 center, float radius, float t, bool stone, Color bright)
    {
        // rise
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3.2f));
        // 페이드
        float fade = Mathf.Clamp01((1f - t) * 3f);
        // 높이
        float height = Mathf.Max(.3f, radius) * (stone ? .86f : 1.28f) * rise;
        // 호 추첨
        DrawArc(0, center, radius * (.28f + .25f * t), .44f, 0f, Mathf.PI * 2f, .11f, _tint, fade);
        // core 색상
        Color core = stone ? new Color(.36f, .22f, .17f) : new Color(.15f, .47f, .92f);
        // Stroke
        Stroke(1, radius * .55f, radius * .28f, core, fade, center, center + Vector2.up * height);
        // 반복인덱스 미만 8 동안 반복
        // 반복인덱스
        for (int i = 2; i < 8; i++)
        {
            // 가로 좌표
            float x = (i - 4.5f) * radius * .085f;
            // 기본 지점
            Vector2 basePoint = center + Vector2.right * x;
            // 위 벡터
            Vector2 top = basePoint + new Vector2(-x * .35f, height * (.65f + i * .046f));
            // Stroke
            Stroke(i, .12f, .036f, i % 2 == 0 ? bright : _tint, fade,
                // 기본 지점 인수 전달
                basePoint, Vector2.Lerp(basePoint, top, .45f) + Vector2.right * (stone ? .08f : .14f), top);
        }
    }

    /// <summary>
    /// 운석 그리기
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="bright">
    /// bright 색상
    /// </param>
    private void RenderMeteor(Vector2 center, float radius, float age, Color bright)
    {
        // fall
        float fall = Mathf.Clamp01(age / .43f);
        // fall 미만 1 확인
        if (fall < 1f)
        {
            // head 벡터
            Vector2 head = center + new Vector2(.45f, 4.2f) * (1f - fall * fall);
            // Stroke
            Stroke(0, radius * .48f, radius * .38f, new Color(.39f, .21f, .17f), 1f,
                // head 인수 전달
                head, head + Vector2.up * .31f);
            // 반복인덱스 이하 6 동안 반복
            // 반복인덱스
            for (int i = 1; i <= 6; i++)
            {
                // spark 벡터
                Vector2 spark = head + new Vector2(Mathf.Sin(i * 3.2f) * .39f, .27f + i * .24f);
                // Stroke
                Stroke(i, .17f, .03f, i % 2 == 0 ? bright : _tint, 1f - i * .105f,
                    // spark 인수 전달
                    spark, spark + Vector2.up * .36f);
            }
        }
        // 앞선 조건과 다른 경우
        else
        {
            // burst
            float burst = (age - .43f) / .22f;
            // 반복인덱스 이하 6 동안 반복
            // 반복인덱스
            for (int i = 0; i <= 6; i++)
            {
                // ray 벡터
                Vector2 ray = Unit(i * Mathf.PI * 2f / 7f);
                // spark 벡터
                Vector2 spark = center + ray * radius * (.16f + burst * .55f);
                // Stroke
                Stroke(i, .19f, .035f, i % 2 == 0 ? bright : _tint, 1f - burst,
                    // spark 인수 전달
                    spark, spark + ray * .29f);
            }
        }
        // 호 추첨
        DrawArc(7, center, radius * (.20f + fall * .29f), .46f, 0f,
            // PI 곱하기 2 인수 전달
            Mathf.PI * 2f, .074f, _tint, .8f);
    }

    /// <summary>
    /// 맥동 추첨
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="interval">
    /// 간격
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <param name="squash">
    /// squash
    /// </param>
    private void DrawPulse(int index, Vector2 center, float radius, float age, float interval, float alpha,
        float squash = 1f)
    {
        // 단계
        float phase = Mathf.Repeat(age, interval) / interval;
        DrawArc(index, center, radius * (.58f + phase * .42f), squash, 0f, Mathf.PI * 2f,
            .08f, Color.Lerp(_tint, Color.white, .45f), alpha * (1f - phase));
    }

    /// <summary>
    /// 호 추첨
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="squash">
    /// squash
    /// </param>
    /// <param name="start">
    /// 시작
    /// </param>
    /// <param name="span">
    /// span
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    private void DrawArc(int index, Vector2 center, float radius, float squash, float start, float span,
        float width, Color color, float alpha)
    {
        BeginStroke(index, 37, width, width, color, alpha);
        // 반복인덱스
        for (int i = 0; i <= 36; i++)
        {
            // 오프셋
            Vector2 offset = Unit(start + span * i / 36f) * radius;
            offset.y *= squash;
            _strokes[index].SetPosition(i, center + offset);
        }
    }

    /// <summary>
    /// Teeth 추첨
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="teeth">
    /// teeth
    /// </param>
    /// <param name="inner">
    /// 내부
    /// </param>
    /// <param name="rotation">
    /// 회전
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    private void DrawTeeth(int index, Vector2 center, float radius, int teeth, float inner, float rotation,
        float width, Color color, float alpha)
    {
        // 구간목록
        int segments = teeth * 4;
        BeginStroke(index, segments + 1, width, width, color, alpha);
        // 반복인덱스
        for (int i = 0; i <= segments; i++)
        {
            // 비율
            float scale = i % 4 is 1 or 2 ? 1f : inner;
            _strokes[index].SetPosition(i, center + Unit(rotation + i * Mathf.PI * 2f / segments) * (radius * scale));
        }
    }

    /// <summary>
    /// 전투 스킬 효과 재생
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="caster">
    /// 시전자 트랜스폼
    /// </param>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="target">
    /// 대상 위치
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    public static void Play(BattleSession battle, Transform caster, int skillId, Sprite sprite,
        Vector2 target, float radius, float duration, int count)
    {
        // 스프라이트 같음 빈 참조 확인
        if (sprite == null)
        {
            // 함수 실행 종료
            return;
        }

        // 이동량
        MotionType motion = _motions[skillId - 1];
        // 속성
        int element = skillId >= 19 ? skillId - 19 : skillId <= 6 ? skillId - 1 : (skillId - 7) / 2;
        // life
        float life = motion is MotionType.Ground or MotionType.Orbit
            // 조건이 참일 때 사용할 값
            ? Mathf.Max(.65f, duration)
            // 조건이 거짓일 때 사용할 값
            : skillId >= 19 ? 1.15f : .48f;
        // 레이어목록
        int layers = motion is MotionType.Orbit or MotionType.Burst || skillId >= 19 ? 5 : 3;
        // 이동량 같음 이동량 유형 투사체 확인
        if (motion == MotionType.Projectile)
        {
            // 레이어목록에 제한 설정
            layers = Mathf.Clamp(count + 2, 3, 8);
        }
        // 반복인덱스 미만 레이어목록 동안 반복
        // 반복인덱스
        for (int i = 0; i < layers; i++)
        {
            // 표시객체
            var view = Rent(battle, skillId, Channel.Feedback);
            // 표시객체 같음 빈 참조 확인
            if (view == null) return;
            // 표시객체 초기화
            view.Initialize(battle, caster, sprite, target, motion, _colors[element], radius, life, i, layers);
        }
    }

    /// <summary>
    /// 전투 스킬 효과 초기화
    /// </summary>
    /// <param name="battle">
    /// 전투
    /// </param>
    /// <param name="caster">
    /// 시전자 트랜스폼
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="target">
    /// 대상 위치
    /// </param>
    /// <param name="motion">
    /// 이동량
    /// </param>
    /// <param name="tint">
    /// 색조 색상
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="life">
    /// 수명
    /// </param>
    /// <param name="layer">
    /// 레이어
    /// </param>
    /// <param name="layers">
    /// 레이어목록
    /// </param>
    private void Initialize(BattleSession battle, Transform caster, Sprite sprite, Vector2 target,
        MotionType motion, Color tint, float radius, float life, int layer, int layers)
    {
        // 전투에 전투 설정
        _battle = battle;
        // caster에 caster 설정
        _caster = caster;
        // 시작에 caster 위치 설정
        _start = caster.position;
        // 끝에 대상 설정
        _end = target;
        // 방향에 정규화 설정
        _direction = (_end - _start).normalized;
        // 방향 같음 벡터 2 zero 확인
        if (_direction == Vector2.zero)
        {
            // 방향에 벡터 2 오른쪽 설정
            _direction = Vector2.right;
        }
        // 이동량에 이동량 설정
        _motion = motion;
        // tint에 tint 설정
        _tint = tint;
        // 반경에 반경 설정
        _radius = radius;
        // life에 life 설정
        _life = life;
        // 단계에 레이어 타입 변환 나누기 레이어목록 설정
        _phase = (float)layer / layers;
        // 여부 Accent에 레이어 초과 0 설정
        _isAccent = layer > 0;
        // 높이에 계산값에 따라 값 선택 나누기 크기 세로 설정
        _height = (_isAccent ? .40f : 1f) / sprite.bounds.size.y;
        // 각도에 Atan 2 곱하기 Rad 2 Deg 설정
        _angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
        // 표시객체 스프라이트에 스프라이트 설정
        _view.sprite = sprite;
        // 표시객체 정렬 순서에 여부 Accent에 따라 값 선택
        // 설정
        _view.sortingOrder = _isAccent ? 8 : 9;
        // 그리기
        Render(0f);
    }

    // 전투 스킬 효과 매 프레임 갱신
    private void Update()
    {
        // 전투 여부 효과 일시정지중 확인
        if (_battle.IsEffectPaused)
        {
            // 함수 실행 종료
            return;
        }
        // 경과시간에 프레임경과시간 시간 추가
        _elapsed += Time.deltaTime;
        // 반대 여부 비행 Controlled 그리고 경과시간
        // 이상 life 확인
        if (!_isFlightControlled && _elapsed >= _life)
        {
            // 비행 종료
            EndFlight();
            // 함수 실행 종료
            return;
        }
        // 여부 충돌 확인
        if (_isImpact)
        {
            // 속성 레이어목록 다름 빈 참조 확인
            if (_elementalLayers != null)
                // Fragments 그리기
                RenderFragments(6, _start, _characterSize, _elapsed / _life);
            // 앞선 조건과 다른 경우
            else
                // 충돌 그리기
                RenderImpact();
        }
        // 앞선 조건과 다른 경우
        else if (_basicId != 0)
        {
            // 기본공격 그리기
            RenderBasic();
        }
        // 앞선 조건과 다른 경우
        else
        {
            // 그리기
            Render(_elapsed / _life);
        }
    }

    // 기본공격 그리기
    private void RenderBasic()
    {
        // 진행도
        float progress = Mathf.Clamp01(_elapsed / _travelTime);
        // 페이드
        float fade = _isFlightControlled ? 1f : Mathf.Clamp01((_life - _elapsed) / (_life - _travelTime));
        // 일반 벡터
        Vector2 normal = new(-_direction.y, _direction.x);
        // head 벡터
        Vector2 head = _isFlightControlled ? _end : Vector2.Lerp(_start, _end, progress);
        // bright 색상
        Color bright = Color.Lerp(_tint, Color.white, .72f);
        // 기본공격 ID 패턴 일치 여부 확인
        if (_basicId is 1 or 4)
        {
            // Sweep 그리기
            RenderSweep(progress, fade, bright);
            // 함수 실행 종료
            return;
        }
        // 기본공격 ID 같음 6 확인
        if (_basicId == 6)
        {
            // 반복인덱스 미만 6 동안 반복
            // 반복인덱스
            for (int i = 0; i < 6; i++)
            {
                // spin
                float spin = _elapsed * 29f + i * Mathf.PI / 3f;
                // Stroke 시작
                BeginStroke(i, 13, .055f, .01f, i % 2 == 0 ? bright : _tint, fade);
                // 내부인덱스 이하 12 동안 반복
                // 내부인덱스
                for (int j = 0; j <= 12; j++)
                {
                    // 보간에 사용하는 진행 비율
                    float t = j / 12f;
                    // 위치 설정
                    _strokes[i].SetPosition(j, head + Unit(spin - t * 1.8f) * _characterSize * (.06f + t * .28f));
                }
            }
            // Stroke
            Stroke(6, .13f, .04f, bright, fade, head, head - _direction * _characterSize * .08f);
        }
        // 앞선 조건과 다른 경우
        else if (_basicId == 5)
        {
            // 비율
            float scale = _characterSize;
            // 벡터 2 계산
            /// <summary>
            /// 지점
            /// </summary>
            /// <param name="x">
            /// 가로 좌표
            /// </param>
            /// <param name="y">
            /// 세로 좌표
            /// </param>
            /// <returns>
            /// 지점 결과
            /// </returns>
            Vector2 Point(float x, float y) => head + scale * (_direction * x + normal * y);
            // Stroke
            Stroke(0, .7f, .7f, new Color(.44f, .24f, .13f), fade, Point(-.30f, 0f), Point(.10f, 0f));
            // Stroke
            Stroke(1, .86f, .86f, _tint, fade, Point(-.19f, 0f), Point(.09f, 0f));
            // 반복인덱스 미만 4 동안 반복
            // 반복인덱스
            for (int i = 0; i < 4; i++)
            {
                // 세로 좌표
                float y = (i - 1.5f) * .22f;
                // Stroke
                Stroke(2 + i, .21f, .16f, Color.Lerp(_tint, bright, .48f), fade,
                    // 지점 인수 전달
                    Point(.02f, y), Point(.32f - Mathf.Abs(y) * .2f, y));
            }
            // Stroke
            Stroke(6, .24f, .15f, bright, fade, Point(-.24f, -.36f), Point(.05f, -.46f), Point(.20f, -.26f));
        }
        // 앞선 조건과 다른 경우
        else
        {
            // 비율
            float scale = _characterSize;
            // 벡터 2 계산
            /// <summary>
            /// 지점
            /// </summary>
            /// <param name="x">
            /// 가로 좌표
            /// </param>
            /// <param name="y">
            /// 세로 좌표
            /// </param>
            /// <returns>
            /// 지점 결과
            /// </returns>
            Vector2 Point(float x, float y) => head + scale * (_direction * x + normal * y);
            // 기본공격 ID 같음 2 확인
            if (_basicId == 2)
            {
                // Stroke
                Stroke(0, .065f, .065f, _tint, fade, Point(-.48f, 0f), Point(-.19f, 0f));
                // Stroke
                Stroke(1, .13f, 0f, bright, fade, Point(-.22f, 0f), head);
                // Stroke
                Stroke(2, .045f, .045f, bright, fade, Point(-.44f, 0f), Point(-.49f, .07f),
                    // 지점 인수 전달
                    Point(-.56f, 0f), Point(-.49f, -.07f), Point(-.44f, 0f));
            }
            // 앞선 조건과 다른 경우
            else
            {
                // Stroke
                Stroke(0, .09f, .035f, _tint, fade, Point(-.65f, 0f), head);
                // Stroke
                Stroke(1, .04f, .015f, bright, fade, Point(-.49f, 0f), head);
                // Stroke
                Stroke(2, .045f, .025f, bright, fade, Point(-.22f, .12f), head, Point(-.22f, -.12f));
            }
        }
        // 첫 잔상
        int firstTrail = _basicId is 5 or 6 ? 7 : 3;
        // 반복인덱스 미만 strokes 길이 동안 반복
        // 반복인덱스
        for (int i = firstTrail; i < _strokes.Length; i++)
        {
            // 단계
            float phase = Mathf.Repeat(_elapsed * 8f + i * .283f, 1f);
            // 오프셋
            float offset = Mathf.Sin(i * 2.4f) * (.11f + phase * .24f);
            // back
            float back = _basicId == 5 ? .35f : _basicId == 6 ? .25f : .36f;
            // spark 벡터
            Vector2 spark = head + _characterSize * (normal * offset - _direction * (back + phase * .57f));
            // Stroke
            Stroke(i, .035f, .012f, i % 2 == 0 ? _tint : bright, fade * (1f - phase),
                // spark 인수 전달
                spark, spark - _direction * _characterSize * (.07f + phase * .13f));
        }
    }

    /// <summary>
    /// Sweep 그리기
    /// </summary>
    /// <param name="progress">
    /// 진행도
    /// </param>
    /// <param name="fade">
    /// 페이드
    /// </param>
    /// <param name="bright">
    /// bright 색상
    /// </param>
    private void RenderSweep(float progress, float fade, Color bright)
    {
        // whip 여부
        bool whip = _basicId == 4;
        // 각도
        float angle = Mathf.Atan2(_direction.y, _direction.x);
        // sweep
        float sweep = _direction.x > 0f ? -1f : 1f;
        // 영역
        float extent = GetSweepHalfAngle(_basicId) * Mathf.Deg2Rad;
        // 길이
        float length = _radius;
        // head 각도
        float headAngle = angle + sweep * extent * (2f * progress - 1f);
        // 반복인덱스 미만 4 동안 반복
        // 반복인덱스
        for (int i = 0; i < 4; i++)
        {
            // span
            float span = Mathf.Min(progress * 2f * extent, .95f + .13f * i);
            // 반경
            float radius = length * (1f - .052f * i);
            // Stroke 시작
            BeginStroke(i, 19, .012f, .12f - .02f * i, i == 0 ? bright : _tint, fade * (1f - .19f * i));
            // 내부인덱스 이하 18 동안 반복
            // 내부인덱스
            for (int j = 0; j <= 18; j++)
            {
                // 보간에 사용하는 진행 비율
                float t = j / 18f;
                // 위치 설정
                _strokes[i].SetPosition(j, _start + Unit(headAngle - sweep * span * (1f - t)) * radius);
            }
        }
        // radial 벡터
        Vector2 radial = Unit(headAngle);
        // hand 벡터
        Vector2 hand = _start + radial * (_characterSize * .31f);
        // whip 확인
        if (whip)
        {
            // 레이어 이하 5 동안 반복
            // 레이어
            for (int layer = 4; layer <= 5; layer++)
            {
                // Stroke 시작
                BeginStroke(layer, 19, layer == 4 ? .12f : .065f, .018f,
                    // 레이어 같음 4에 따라 값 선택 인수 전달
                    layer == 4 ? new Color(.34f, .20f, .11f) : _tint, fade);
                // 내부인덱스 이하 18 동안 반복
                // 내부인덱스
                for (int j = 0; j <= 18; j++)
                {
                    // 보간에 사용하는 진행 비율
                    float t = j / 18f;
                    // bend
                    float bend = Mathf.Sin(t * Mathf.PI) * (.56f - .29f * progress);
                    // 지점
                    Vector2 point = _start + Unit(headAngle - sweep * bend)
                        // Mathf 처리
                        * Mathf.Lerp(_characterSize * .31f, length, t);
                    // 위치 설정
                    _strokes[layer].SetPosition(j, point);
                }
            }
        }
        // 앞선 조건과 다른 경우
        else
        {
            // guard 벡터
            Vector2 guard = hand + radial * (_characterSize * .18f);
            // cross 벡터
            Vector2 cross = new(-radial.y, radial.x);
            // Stroke
            Stroke(4, .09f, .075f, new Color(.35f, .23f, .26f), fade, hand, guard);
            // Stroke
            Stroke(5, .055f, .055f, new Color(.94f, .72f, .35f), fade,
                // guard 빼기 계산값 곱하기 계산값 곱하기 캐릭터
                // 크기 인수 전달
                guard - cross * .13f * _characterSize, guard + cross * .13f * _characterSize);
            // Stroke
            Stroke(6, .16f, 0f, bright, fade, guard, _start + radial * length);
        }
        // tip 벡터
        Vector2 tip = _start + radial * length;
        // Stroke
        Stroke(7, .055f, .012f, bright, fade, tip, tip + radial * _characterSize * .14f);
    }

    // 충돌 그리기
    private void RenderImpact()
    {
        // 보간에 사용하는 진행 비율
        float t = _elapsed / _life;
        // 불투명도
        float alpha = 1f - t;
        // 방향
        float direction = Mathf.Atan2(_direction.y, _direction.x);
        // 비율
        float scale = _characterSize * (_basicId == 5 ? 1.25f : 1f);
        // Stroke 시작
        BeginStroke(0, 23, .05f, .04f, _tint, alpha);
        // 내부인덱스 이하 22 동안 반복
        // 내부인덱스
        for (int j = 0; j <= 22; j++)
        {
            // 위치 설정
            _strokes[0].SetPosition(j, _start + Unit(j * Mathf.PI / 11f) * scale * (.12f + t * .55f));
        }
        // 반복인덱스 미만 7 동안 반복
        // 반복인덱스
        for (int i = 1; i < 7; i++)
        {
            // ray 벡터
            Vector2 ray = Unit(direction + i * Mathf.PI / 3f + (_basicId == 6 ? t * 1.7f : 0f));
            // 지점
            Vector2 point = _start + ray * scale * (.09f + t * (.35f + i * .045f));
            // Stroke
            Stroke(i, .055f, 0f, Color.Lerp(_tint, Color.white, i % 2 * .65f), alpha,
                // 지점 인수 전달
                point, point + ray * scale * (.05f + alpha * .13f));
        }
    }

    /// <summary>
    /// Unit
    /// </summary>
    /// <param name="angle">
    /// 각도
    /// </param>
    /// <returns>
    /// Unit 결과
    /// </returns>
    private static Vector2 Unit(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));

    /// <summary>
    /// 획 시작
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="startWidth">
    /// 시작 너비
    /// </param>
    /// <param name="endWidth">
    /// 끝 너비
    /// </param>
    /// <param name="tint">
    /// 색조 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    private void BeginStroke(int index, int count, float startWidth, float endWidth, Color tint, float alpha)
    {
        // stroke
        LineRenderer stroke = _strokes[index];
        // stroke 위치 개수에 개수 설정
        stroke.positionCount = count;
        // stroke 시작 너비에 캐릭터 크기 곱하기 시작 너비
        // 설정
        stroke.startWidth = _characterSize * startWidth;
        // stroke 끝 너비에 캐릭터 크기 곱하기 끝 너비
        // 설정
        stroke.endWidth = _characterSize * endWidth;
        // tint 첫번째에 불투명도 설정
        tint.a = alpha;
        // stroke 시작 색상에 tint 설정
        stroke.startColor = tint;
        // stroke 끝 색상에 tint 설정
        stroke.endColor = tint;
    }

    /// <summary>
    /// 획
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="startWidth">
    /// 시작 너비
    /// </param>
    /// <param name="endWidth">
    /// 끝 너비
    /// </param>
    /// <param name="tint">
    /// 색조 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <param name="a">
    /// 첫번째 벡터
    /// </param>
    /// <param name="b">
    /// 두번째 벡터
    /// </param>
    /// <param name="c">
    /// 세번째
    /// </param>
    /// <param name="d">
    /// d
    /// </param>
    /// <param name="e">
    /// e
    /// </param>
    private void Stroke(int index, float startWidth, float endWidth, Color tint, float alpha,
        Vector2 a, Vector2 b, Vector2? c = null, Vector2? d = null, Vector2? e = null)
    {
        // Stroke 시작
        BeginStroke(index, e.HasValue ? 5 : d.HasValue ? 4 : c.HasValue ? 3 : 2, startWidth, endWidth, tint, alpha);
        // stroke
        LineRenderer stroke = _strokes[index];
        // 위치 설정
        stroke.SetPosition(0, a);
        // 위치 설정
        stroke.SetPosition(1, b);
        // 세번째 보유 값 확인
        if (c.HasValue) stroke.SetPosition(2, c.Value);
        // d 보유 값 확인
        if (d.HasValue) stroke.SetPosition(3, d.Value);
        // e 보유 값 확인
        if (e.HasValue) stroke.SetPosition(4, e.Value);
    }

    /// <summary>
    /// 전투 스킬 효과 그리기
    /// </summary>
    /// <param name="progress">
    /// 진행도
    /// </param>
    private void Render(float progress)
    {
        // travel
        float travel = Mathf.Clamp01((progress - _phase * .24f) * 1.5f);
        // swing
        float swing = Mathf.SmoothStep(0f, 1f, travel);
        // spread
        float spread = _phase * Mathf.PI * 2f;
        // 일반 벡터
        Vector2 normal = new(-_direction.y, _direction.x);
        // 고리 벡터
        Vector2 ring = new(Mathf.Cos(spread + _elapsed * 7f), Mathf.Sin(spread + _elapsed * 7f));
        // caster 벡터
        Vector2 caster = _caster.position;
        // 위치
        Vector2 position;
        // 각도
        float angle = _angle;
        // 비율
        float scale = _height;
        // 이동량 분기
        switch (_motion)
        {
            // 이동량 유형 Slash인 경우
            case MotionType.Slash:
                // 각도에 보간 추가
                angle += Mathf.Lerp(-68f, 68f, swing);
                // 호 벡터
                Vector2 arc = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                // 위치에 시작 더하기 계산값 곱하기 계산값 곱하기 계산값
                // 설정
                position = _start + arc * Mathf.Min(_radius, 1.6f) * (.6f + _phase * .45f);
                // 비율에 0.7 더하기 swing 곱함
                scale *= .7f + swing;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 투사체인 경우
            case MotionType.Projectile:
                // 위치에 벡터 2 보간 더하기 계산값 곱하기 계산값
                // 곱하기 0.22 설정
                position = Vector2.Lerp(_start, _end, travel) + normal * Mathf.Sin(spread) * .22f;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 Orbit인 경우
            case MotionType.Orbit:
                // 위치에 caster 더하기 계산값 곱하기 계산값 곱하기
                // 계산값 설정
                position = caster + ring * _radius * (.38f + _phase * .30f);
                // 각도에 spread 곱하기 Rad 2 Deg 더하기
                // 진행도 곱하기 780 설정
                angle = spread * Mathf.Rad2Deg + progress * 780f;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 지면인 경우
            case MotionType.Ground:
                // 위치에 끝 더하기 계산값 곱하기 계산값 곱하기 0.42
                // 설정
                position = _end + ring * _radius * _phase * .42f;
                // 비율에 부드럽게 이동단위 곱함
                scale *= Mathf.SmoothStep(.15f, _radius * 1.25f, Mathf.Clamp01(_elapsed * 3f - _phase * .2f));
                // 각도에 spread 곱하기 15 설정
                angle = spread * 15f;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 Rise인 경우
            case MotionType.Rise:
                // 위치에 끝 더하기 계산값 곱하기 계산값 더하기 계산값
                // 곱하기 계산값 곱하기 0.68 설정
                position = _end + normal * Mathf.Sin(spread) * _radius * .55f + Vector2.up * swing * .68f;
                // 비율에 부드럽게 이동단위 곱함
                scale *= Mathf.SmoothStep(.15f, 1.65f, travel);
                // 각도에 0 설정
                angle = 0f;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 Fall인 경우
            case MotionType.Fall:
                // 위치에 끝 더하기 계산값 곱하기 계산값 더하기 계산값
                // 곱하기 계산값 곱하기 3 설정
                position = _end + normal * Mathf.Sin(spread) * _radius * .65f + Vector2.up * (1f - swing) * 3f;
                // 각도에 spread 곱하기 18 설정
                angle = spread * 18f;
                // 현재 반복 또는 분기 종료
                break;
            // 이동량 유형 파동인 경우
            case MotionType.Wave:
                // 위치에 시작 더하기 계산값 곱하기 계산값 더하기 계산값
                // 곱하기 계산값 곱하기 0.64 설정
                position = _start + _direction * (travel * _radius) + normal * Mathf.Sin(spread) * _radius * .64f;
                // 비율에 0.55 더하기 swing 곱하기 1.55 곱함
                scale *= .55f + swing * 1.55f;
                // 현재 반복 또는 분기 종료
                break;
            // 일치하는 분기가 없을 때
            default:
                // 위치에 시작 더하기 계산값 곱하기 계산값 곱하기 단계
                // 설정
                position = _start + ring * _radius * travel * _phase;
                // 비율에 0.35 더하기 swing 곱하기 반경 곱함
                scale *= .35f + swing * _radius;
                // 각도에 0 설정
                angle = 0f;
                // 현재 반복 또는 분기 종료
                break;
        }

        // 위치 And 회전 설정
        transform.SetPositionAndRotation(new Vector3(position.x, position.y, 0f), Quaternion.Euler(0f, 0f, angle));
        // 트랜스폼 로컬 비율에 벡터 3 one 곱하기 비율 설정
        transform.localScale = Vector3.one * scale;
        // 불투명도
        float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, 1f, progress));
        // 색상
        Color color = _isAccent ? _tint : Color.white;
        // 색상 첫번째에 불투명도 곱하기 계산값에 따라 값 선택
        // 설정
        color.a = alpha * (_isAccent ? .40f : 1f);
        // 표시객체 색상에 색상 설정
        _view.color = color;
    }
}
