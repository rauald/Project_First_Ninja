using UnityEngine;

// 각성기의 인트로와 속성별 화면 연출을 관리한다.
public sealed class BattleAwakeningEffect : MonoBehaviour
{
    // 컷신과 전장 효과의 재생 시간을 피해 처리와 공유한다.
    // 컷신 지속시간
    public const float CUTSCENE_DURATION = .5f;
    // 효과 지속시간
    public const float EFFECT_DURATION = 4f;

    // 속성별 연출은 기존 5초 시간축을 사용하므로 재생
    // 속도로 전체 길이를 맞춘다.
    // 효과 TIMELINE 지속시간
    private const float EFFECT_TIMELINE_DURATION = 5f;
    // 효과 PLAYBACK 속도
    private const float EFFECT_PLAYBACK_SPEED = EFFECT_TIMELINE_DURATION / EFFECT_DURATION;

    // 기존 전투 이펙트보다 위에서 어둠, 파티클, 컷신을
    // 순서대로 합성한다.
    // SHADE SORT 순서
    private const int SHADE_SORT_ORDER = 90;
    // 입자 SORT 순서
    private const int PARTICLE_SORT_ORDER = 95;
    // 컷신 SORT 순서
    private const int CUTSCENE_SORT_ORDER = 100;

    // 무, 화, 수, 목, 토, 풍 순서의 각성기
    // 강조색이다.
    // 색상목록
    private static readonly Color[] _colors =
    {
        new(.68f, .4f, 1f), new(1f, .26f, .22f), new(.13f, .82f, 1f),
        new(.45f, .94f, .32f), new(1f, .64f, .29f), new(.7f, 1f, .86f)
    };

    // 카메라의 표시 범위를 덮는 어둠 레이어다.
    // shade
    private SpriteRenderer _shade;
    // 컷신 스프라이트를 표시하는 렌더러다.
    // 초상화
    private SpriteRenderer _portrait;
    // 컷신의 스프라이트 키프레임을 재생한다.
    // 컷신 애니메이터
    private Animator _cutsceneAnimator;
    // 컷신 상태
    private static readonly int _cutsceneState = Animator.StringToHash("Base Layer.Cutscene");
    // 기존 스킬 스프라이트를 사용하는 속성 파티클이다.
    // 입자목록
    private ParticleSystem _particles;
    // 진기폭발만 사용하는 기 흡수와 동시 폭발 연출이다.
    // 기운 Burst
    private BattleEnergyBurstEffect _energyBurst;
    // 유성낙화 전용 소환과 충돌 연출이다.
    // 운석 Fall
    private BattleMeteorFallEffect _meteorFall;
    // 창해범람 전용 범람과 수룡 돌진 연출이다.
    // 바다 Overflow
    private BattleOceanOverflowEffect _oceanOverflow;
    // 가시 만개
    private BattleThornBloomEffect _thornBloom;

    // 가시만개는 소멸 전에 열매가 터지는 프레임에서
    // 타격한다.
    // 충돌 경과시간
    internal float ImpactAge => CUTSCENE_DURATION + (_thornBloom != null
        ? BattleThornBloomEffect.BURST_TIME / EFFECT_PLAYBACK_SPEED : EFFECT_DURATION);
    // 비교 옵션으로 선택한 두 기술의 파티클 버전이다.
    // 입자 Variant
    private BattleAwakeningParticleEffect _particleVariant;
    // 입자 템플릿
    private Material _particleTemplate;
    // caster 트랜스폼
    private Transform _caster;

    // 카메라 추적 위치에 더할 마지막 폭발의 짧은
    // 흔들림이다.
    // 카메라 오프셋
    public Vector2 CameraOffset { get; private set; }
    // 화면 전체에 잔여 에너지를 방출하는 다음 시점이다.
    // 다음 Ambient 맥동
    private float _nextAmbientPulse;
    // 어둠 레이어를 위한 공용 흰색 텍스처의 스프라이트다.
    // pixel 스프라이트
    private Sprite _pixel;
    // 장면의 월드 좌표와 화면 크기를 결정하는 카메라다.
    // 카메라
    private Camera _camera;
    // 현재 각성기의 종류와 색이다.
    // 스킬 ID
    private int _skillId;
    // 입자 렌더러에 전용 텍스처를 지정하기 위한
    // 머티리얼이다.
    // 입자 머티리얼
    private Material _particleMaterial;
    // tint 색상
    private Color _tint;

    // 전투 카메라 안에 인트로와 파티클을 준비한다.
    /// <summary>
    /// 전투 각성기 효과 생성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="camera">
    /// 카메라
    /// </param>
    /// <param name="cutsceneController">
    /// 컷신 컨트롤러
    /// </param>
    /// <param name="playerView">
    /// 플레이어 표시 객체
    /// </param>
    /// <param name="particle">
    /// 입자 스프라이트
    /// </param>
    /// <param name="material">
    /// 머티리얼
    /// </param>
    /// <param name="skillId">
    /// 스킬 ID
    /// </param>
    /// <param name="useParticleSystem">
    /// 사용 입자 시스템 여부
    /// </param>
    /// <returns>
    /// 전투 각성기 효과 생성 결과
    /// </returns>
    public static BattleAwakeningEffect Create(Transform parent, Camera camera, RuntimeAnimatorController cutsceneController, SpriteRenderer playerView,
        Sprite particle, Material material, int skillId, bool useParticleSystem = false)
    {
        // 효과
        var effect = new GameObject("Awakening_presentation").AddComponent<BattleAwakeningEffect>();
        // 부모 설정
        effect.transform.SetParent(parent, false);
        // 효과 카메라에 카메라 설정
        effect._camera = camera;
        // 효과 caster에 플레이어 표시객체 트랜스폼 설정
        effect._caster = playerView.transform;
        // 효과 스킬 ID에 스킬 ID 설정
        effect._skillId = skillId;
        // 효과 tint에 색상목록 항목 설정
        effect._tint = _colors[skillId - 19];

        // 기존 이미지를 재사용하고 화면을 덮는 막은 흰색
        // 텍스처로 만든다.
        // white 텍스처
        Texture2D white = Texture2D.whiteTexture;
        // 효과 pixel에 스프라이트 생성 설정
        effect._pixel = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            // 벡터 2 생성 인수 전달
            new Vector2(.5f, .5f), white.width);
        // 효과 shade에 표시객체 생성 설정
        effect._shade = effect.CreateView("Awakening_shade", effect._pixel, SHADE_SORT_ORDER);
        // 효과 초상화에 표시객체 생성 설정
        effect._portrait = effect.CreateView("Awakening_portrait", playerView.sprite, CUTSCENE_SORT_ORDER);
        // 컷신 컨트롤러 다름 빈 참조 확인
        if (cutsceneController != null)
        {
            // 효과 컷신 애니메이터에 컴포넌트 추가 설정
            effect._cutsceneAnimator = effect._portrait.gameObject.AddComponent<Animator>();
            // 컷신 애니메이터 runtime 애니메이터 컨트롤러에
            // 컷신 컨트롤러 설정
            effect._cutsceneAnimator.runtimeAnimatorController = cutsceneController;
            // 컷신 애니메이터 culling 모드에 애니메이터
            // Culling 모드 Always Animate 설정
            effect._cutsceneAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // 컷신 애니메이터 속도에 0 설정
            effect._cutsceneAnimator.speed = 0f;
        }
        // 사용 입자 시스템 그리고 계산값 다름 계산값 그리고
        // 스킬 ID 패턴 일치 여부 확인
        if (useParticleSystem && material != null && skillId is 19 or 20)
        {
            // variant 인스턴스
            var variant = new GameObject("Awakening_Particle_System");
            // 부모 설정
            variant.transform.SetParent(effect.transform, false);
            // 효과 입자 Variant에 컴포넌트 추가 설정
            effect._particleVariant = variant.AddComponent<BattleAwakeningParticleEffect>();
            // 효과 입자 템플릿에 머티리얼 설정
            effect._particleTemplate = material;
            // 스킬 ID 같음 19 확인
            if (skillId == 19)
            {
                // 기운 설정
                effect._particleVariant.ConfigureEnergy(effect._pixel, material, PARTICLE_SORT_ORDER);
            }
        }
        // 앞선 조건과 다른 경우
        else if (skillId == 19)
        {
            // 기운
            var energy = new GameObject("Kage_energy_burst");
            // 부모 설정
            energy.transform.SetParent(effect.transform, false);
            // 효과 기운 Burst에 컴포넌트 추가 설정
            effect._energyBurst = energy.AddComponent<BattleEnergyBurstEffect>();
            // 기운 Burst 초기화
            effect._energyBurst.Initialize(PARTICLE_SORT_ORDER);
        }
        // 앞선 조건과 다른 경우
        else if (skillId is not (20 or 22) && particle != null && material != null)
        {
            // 입자목록 생성
            effect.CreateParticles(particle, material);
        }

        // 효과 그리기
        effect.Render(0f, 0f);
        // 효과 반환
        return effect;
    }

    // 반복 시전 때 입자와 카메라 상태를 초기화하고 컷신부터
    // 시작한다.
    /// <summary>
    /// 시전 시작
    /// </summary>
    /// <param name="portrait">
    /// 초상화 스프라이트
    /// </param>
    internal void BeginCast(Sprite portrait)
    {
        // 카메라 오프셋에 벡터 2 zero 설정
        CameraOffset = Vector2.zero;
        // 다음 Ambient 맥동에 0 설정
        _nextAmbientPulse = 0f;
        // 컷신 애니메이터 같음 빈 참조 확인
        if (_cutsceneAnimator == null)
            // 초상화 스프라이트에 초상화 설정
            _portrait.sprite = portrait;
        // 입자목록 다름 빈 참조 확인
        if (_particles != null)
            // 입자목록 비우기
            _particles.Clear(false);

        // 충돌 벡터
        Vector2 impact = _camera.transform.position;
        // 운석 Fall 존재 시 충돌 지점 설정
        _meteorFall?.SetImpactPoint(impact);
        // 입자 Variant 존재 시 충돌 지점 설정
        _particleVariant?.SetImpactPoint(impact);
        // 운석 Fall 다름 빈 참조 확인
        if (_meteorFall != null) _meteorFall.gameObject.SetActive(false);
        // 바다 Overflow 다름 빈 참조 확인
        if (_oceanOverflow != null) _oceanOverflow.gameObject.SetActive(false);
        // 가시 만개 다름 빈 참조 확인
        if (_thornBloom != null)
        {
            // 시전 시작
            _thornBloom.BeginCast();
            // 게임 객체 비활성화
            _thornBloom.gameObject.SetActive(false);
        }
        // 기운 Burst 다름 빈 참조 확인
        if (_energyBurst != null) _energyBurst.gameObject.SetActive(false);
        // 입자 Variant 다름 빈 참조 확인
        if (_particleVariant != null) _particleVariant.gameObject.SetActive(false);
        // 그리기
        Render(0f, 0f);
    }

    // 유성낙화 전용 시트의 여섯 스프라이트를 연출에
    // 연결한다.
    /// <summary>
    /// 운석 설정
    /// </summary>
    /// <param name="scroll">
    /// 두루마리 스프라이트
    /// </param>
    /// <param name="smoke">
    /// 연기 스프라이트
    /// </param>
    /// <param name="meteorBody">
    /// 운석 몸체 스프라이트
    /// </param>
    /// <param name="debris">
    /// 파편 스프라이트
    /// </param>
    /// <param name="groundFire">
    /// 지면 불 배열
    /// </param>
    /// <param name="shockwave">
    /// 충격파 스프라이트
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    public void ConfigureMeteor(Sprite scroll, Sprite smoke, Sprite meteorBody, Sprite debris, Sprite[] groundFire, Sprite shockwave, BattleMap map)
    {
        // 입자 Variant 다름 빈 참조 확인
        if (_particleVariant != null)
        {
            // 운석 설정
            _particleVariant.ConfigureMeteor(scroll, smoke, meteorBody, debris, groundFire, shockwave, _pixel,
                // 입자 템플릿 인수 전달
                _particleTemplate, PARTICLE_SORT_ORDER, map, _camera.transform.position);
            // 함수 실행 종료
            return;
        }


        // 운석
        var meteor = new GameObject("Kunoichi_meteor_fall");
        // 부모 설정
        meteor.transform.SetParent(transform, false);
        // 운석 Fall에 컴포넌트 추가 설정
        _meteorFall = meteor.AddComponent<BattleMeteorFallEffect>();
        // 운석 Fall 초기화
        _meteorFall.Initialize(scroll, smoke, meteorBody, debris, groundFire, shockwave, _pixel,
            // 입자 SORT 순서 인수 전달
            PARTICLE_SORT_ORDER, map.transform.position, map.HalfExtent, _camera.transform.position);
    }


    // 풀을 생성할 때 창해범람의 물과 수룡 렌더러를
    // 준비한다.
    /// <summary>
    /// 바다 설정
    /// </summary>
    /// <param name="dragonSheet">
    /// 수룡 시트 텍스처
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="surfaceTexture">
    /// 표면 텍스처
    /// </param>
    /// <param name="whirlpoolSprite">
    /// 소용돌이 스프라이트
    /// </param>
    /// <param name="eyeSprite">
    /// 눈 스프라이트
    /// </param>
    internal void ConfigureOcean(Texture2D dragonSheet, BattleMap map, Texture2D surfaceTexture,
        Sprite whirlpoolSprite, Sprite eyeSprite)
    {
        // 바다
        var ocean = new GameObject("Ocean_overflow");
        // 부모 설정
        ocean.transform.SetParent(transform, false);
        // 바다 Overflow에 컴포넌트 추가 설정
        _oceanOverflow = ocean.AddComponent<BattleOceanOverflowEffect>();
        // 바다 Overflow 초기화
        _oceanOverflow.Initialize(dragonSheet, _pixel, map, PARTICLE_SORT_ORDER, surfaceTexture, whirlpoolSprite,
            // eye 스프라이트 인수 전달
            eyeSprite);
        // 바다 비활성화
        ocean.SetActive(false);
    }

    // 넝쿨과 가시 두 메시를 각성기 풀에서 한 번 준비한다.
    /// <summary>
    /// 가시 만개 설정
    /// </summary>
    /// <param name="map">
    /// 전장
    /// </param>
    internal void ConfigureThornBloom(BattleMap map)
    {
        // 가시
        var thorn = new GameObject("Thorn_bloom");
        thorn.transform.SetParent(transform, false);
        _thornBloom = thorn.AddComponent<BattleThornBloomEffect>();
        _thornBloom.Initialize(map, PARTICLE_SORT_ORDER);
        thorn.SetActive(false);
    }

    // 어둠과 인트로 캐릭터는 카메라 중앙의 같은 월드 위치를
    // 사용한다.
    /// <summary>
    /// 표시 객체 생성
    /// </summary>
    /// <param name="viewName">
    /// 표시 객체 이름
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="sortingOrder">
    /// 정렬 순서
    /// </param>
    /// <returns>
    /// 표시 객체
    /// </returns>
    private SpriteRenderer CreateView(string viewName, Sprite sprite, int sortingOrder)
    {
        // 표시객체
        var view = new GameObject(viewName).AddComponent<SpriteRenderer>();
        view.transform.SetParent(transform, false);
        view.sprite = sprite;
        view.sortingOrder = sortingOrder;
        return view;
    }

    // 원본 스프라이트의 아틀라스 좌표를 사용하도록 파티클을
    // 설정한다.
    /// <summary>
    /// 입자목록 생성
    /// </summary>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="material">
    /// 머티리얼
    /// </param>
    private void CreateParticles(Sprite sprite, Material material)
    {
        // emitter 인스턴스
        var emitter = new GameObject("Awakening_particles");
        // emitter 비활성화
        emitter.SetActive(false);
        // 부모 설정
        emitter.transform.SetParent(transform, false);
        // 입자목록에 컴포넌트 추가 설정
        _particles = emitter.AddComponent<ParticleSystem>();
        // main
        var main = _particles.main;
        // main play 시점 Awake에 거짓 설정
        main.playOnAwake = false;
        // main simulation Space에 입자 시스템
        // Simulation Space 월드 설정
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        // main 최대 입자목록에 160 설정
        main.maxParticles = 160;
        // emission
        var emission = _particles.emission;
        // emission 활성화에 거짓 설정
        emission.enabled = false;
        // 모양
        var shape = _particles.shape;
        // 모양 활성화에 거짓 설정
        shape.enabled = false;
        // sheet
        var sheet = _particles.textureSheetAnimation;
        // sheet 활성화에 참 설정
        sheet.enabled = true;
        // sheet 모드에 입자 시스템 애니메이션 모드
        // 스프라이트목록 설정
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        // 스프라이트 추가
        sheet.AddSprite(sprite);
        // 렌더러
        var renderer = _particles.GetComponent<ParticleSystemRenderer>();
        // 입자 머티리얼에 머티리얼 생성 설정
        _particleMaterial = new Material(material) { mainTexture = sprite.texture };
        // 렌더러 shared 머티리얼에 입자 머티리얼 설정
        renderer.sharedMaterial = _particleMaterial;
        // 렌더러 정렬 순서에 입자 SORT 순서 설정
        renderer.sortingOrder = PARTICLE_SORT_ORDER;
        // emitter 활성화
        emitter.SetActive(true);
    }

    // 전투 시간에 맞춰 인트로, 어둠 및 파티클 움직임을
    // 갱신한다.
    /// <summary>
    /// 전투 각성기 효과 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    public void Render(float age, float delta)
    {
        // 카메라 위치나 해상도가 변해도 화면 끝까지 덮는다.
        // 중심 벡터
        Vector3 center = _camera.transform.position;
        // 중심 깊이에 0 설정
        center.z = 0f;
        // 트랜스폼 위치에 중심 설정
        transform.position = center;
        // 높이
        float height = _camera.orthographicSize * 2f;
        // 너비
        float width = height * _camera.aspect;
        // 트랜스폼 로컬 비율에 벡터 3 생성 설정
        _shade.transform.localScale = new Vector3(width + .1f, height + .1f, 1f);
        // 효과 경과시간
        float effectElapsed = Mathf.Max(0f, age - CUTSCENE_DURATION);
        // 효과 경과시간
        float effectAge = effectElapsed * EFFECT_PLAYBACK_SPEED;
        // 컷신 뒤로 전투 화면을 그대로 보여주고 전장
        // 이펙트에서만 어둡게 한다.
        // darkness
        float darkness = age < CUTSCENE_DURATION ? 0f
            // 조건이 거짓일 때 사용할 값
            : .60f * Mathf.Clamp01((EFFECT_TIMELINE_DURATION - effectAge) * 3f);
        // 지면 불꽃의 색이 암막에 묻히지 않도록 유성낙화의 후반
        // 밝기를 되돌린다.
        if (_skillId == 20)
        {
            // darkness에 1 빼기 0.42 곱하기 부드럽게
            // 이동단위 곱함
            darkness *= 1f - .42f * Mathf.SmoothStep(0f, 1f, (effectAge - 1.8f) / .5f);
        }
        // 바다 Overflow 다름 빈 참조 또는 가시 만개
        // 다름 빈 참조 확인
        if (_oceanOverflow != null || _thornBloom != null) darkness *= .28f;
        // shade 색상에 색상 생성 설정
        _shade.color = new Color(.018f, .022f, .045f, darkness);

        // 컷신 그리기
        RenderCutscene(age, width, height);

        // 진기폭발은 컷신 다음 프레임부터 플레이어 위치에서 별도
        // 연출을 시작한다.
        if (_particleVariant != null && age >= CUTSCENE_DURATION)
        {
            // 게임 객체 활성화
            _particleVariant.gameObject.SetActive(true);
            // 카메라 오프셋에 입자 Variant 그리기 설정
            CameraOffset = _particleVariant.Render(effectAge, _caster.position, center, width, height);
        }
        // 앞선 조건과 다른 경우
        else if (_energyBurst != null && age >= CUTSCENE_DURATION)
        {
            // 게임 객체 활성화
            _energyBurst.gameObject.SetActive(true);
            // 기운 Burst 그리기
            _energyBurst.Render(effectAge, _caster.position - center, width, height);
            // 카메라 오프셋에 카메라 오프셋 조회 설정
            CameraOffset = _energyBurst.GetCameraOffset(effectAge);
        }
        // 앞선 조건과 다른 경우
        else if (_meteorFall != null && age >= CUTSCENE_DURATION)
        {
            // 게임 객체 활성화
            _meteorFall.gameObject.SetActive(true);
            // 운석 Fall 그리기
            _meteorFall.Render(effectAge, width, height);
            // 카메라 오프셋에 카메라 오프셋 조회 설정
            CameraOffset = _meteorFall.GetCameraOffset(effectAge);
        }


        // 전투 진행 시간으로만 입자를 갱신해 일시정지와
        // 동기화한다.
        if (_oceanOverflow != null && age >= CUTSCENE_DURATION)
        {
            // 게임 객체 활성화
            _oceanOverflow.gameObject.SetActive(true);
            // 바다 Overflow 그리기
            _oceanOverflow.Render(effectAge, _caster.position, center, width, height);
        }

        // 가시 만개 다름 빈 참조 그리고 경과시간 이상 컷신
        // 지속시간 확인
        if (_thornBloom != null && age >= CUTSCENE_DURATION)
        {
            // 게임 객체 활성화
            _thornBloom.gameObject.SetActive(true);
            // 가시 만개 그리기
            _thornBloom.Render(effectAge, _caster.position);
        }

        // 계산값 같음 계산값 그리고 계산값 다름 계산값 그리고
        // 프레임경과시간 초과 0 확인
        if (_oceanOverflow == null && _particles != null && delta > 0f)
        {
            // 단발형도 잔여 충격파와 파편은 5초 연출 끝까지
            // 유지한다.
            if (age >= CUTSCENE_DURATION && effectAge >= _nextAmbientPulse && effectAge < EFFECT_TIMELINE_DURATION - .2f)
            {
                // Emit 입자목록
                EmitParticles(Mathf.FloorToInt(effectAge), _nextAmbientPulse == 0f ? 32 : 12);
                // 다음 Ambient 맥동에 효과 경과시간 더하기
                // 0.48 설정
                _nextAmbientPulse = effectAge + .48f;
            }

            // Simulate 입자목록
            _particles.Simulate(Mathf.Min(delta, effectElapsed) * EFFECT_PLAYBACK_SPEED, false, false, false);
        }
    }

    // 컷신 시트의 프레임을 화면 가운데에 순서대로 표시한다.
    /// <summary>
    /// 컷신 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    private void RenderCutscene(float age, float width, float height)
    {
        // 초상화 활성화에 경과시간 미만 컷신 지속시간 설정
        _portrait.enabled = age < CUTSCENE_DURATION;
        // 반대 초상화 활성화 확인
        if (!_portrait.enabled)
        {
            // 함수 실행 종료
            return;
        }

        // 전투 시계를 Animator에 전달해 일시정지 및 컷신
        // 종료와 동기화한다.
        if (_cutsceneAnimator != null)
        {
            // 컷신 애니메이터 재생
            _cutsceneAnimator.Play(_cutsceneState, 0, age / CUTSCENE_DURATION);
            // 컷신 애니메이터 갱신
            _cutsceneAnimator.Update(0f);
        }

        // Animator가 표시한 프레임의 크기와 피벗을 화면에
        // 맞춘다.
        // 프레임 스프라이트
        Sprite frame = _portrait.sprite;
        // 프레임 같음 빈 참조 확인
        if (frame == null)
        {
            // 함수 실행 종료
            return;
        }
        // 경계
        Bounds bounds = frame.bounds;
        // 비율
        float scale = Mathf.Min(width / bounds.size.x, height / bounds.size.y);
        // 트랜스폼 로컬 비율에 벡터 3 one 곱하기 비율 설정
        _portrait.transform.localScale = Vector3.one * scale;
        // 트랜스폼 로컬 위치에 음수 경계 중심 곱하기 비율 설정
        _portrait.transform.localPosition = -bounds.center * scale;
    }

    // 중심과 방향을 속성에 맞춰 배치하고 지정된 수의 입자를
    // 방출한다.
    /// <summary>
    /// Emit 입자목록
    /// </summary>
    /// <param name="pulse">
    /// 맥동
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void EmitParticles(int pulse, int count)
    {
        // 입자목록 같음 빈 참조 확인
        if (_particles == null)
        {
            // 함수 실행 종료
            return;
        }

        // 높이
        float height = _camera.orthographicSize;
        // 너비
        float width = height * _camera.aspect;
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // 진행도
            float progress = i / (float)(count - 1);
            // ray 벡터
            Vector2 ray = new(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f));
            // 시작 zero
            Vector2 start = Vector2.zero;
            // velocity 벡터
            Vector2 velocity = ray * 8f;
            // 스킬 ID 분기
            switch (_skillId)
            {
                // 20인 경우
                case 20: // 불타는 유성이 화면 위에서 사선으로 떨어진다.
                    // 시작에 벡터 2 생성 설정
                    start = new Vector2(Mathf.Lerp(-width, width * 1.6f, progress), height);
                    // velocity에 벡터 2 생성 설정
                    velocity = new Vector2(-3f, -11f - i % 5);
                    // 현재 반복 또는 분기 종료
                    break;
                // 21인 경우
                case 21: // 파도가 화면 왼쪽에서 오른쪽으로 밀려온다.
                    // 시작에 벡터 2 생성 설정
                    start = new Vector2(-width - i % 4, Mathf.Lerp(-height, height, progress));
                    // velocity에 벡터 2 생성 설정
                    velocity = new Vector2(14f, Mathf.Sin(i) * 1.8f);
                    // 현재 반복 또는 분기 종료
                    break;
                // 22인 경우
                case 22: // 가시가 여러 위치에서 위로 솟아오른다.
                    // 시작에 벡터 2 생성 설정
                    start = new Vector2(Mathf.Lerp(-width, width, progress), Mathf.Sin(i * 2.4f) * height);
                    // velocity에 벡터 2 생성 설정
                    velocity = new Vector2(0f, 3f + i % 4);
                    // 현재 반복 또는 분기 종료
                    break;
                // 23인 경우
                case 23: // 충격점에서 바위 파편이 사방으로 튄다.
                    // 시작에 ray 곱하기 0.4 설정
                    start = ray * .4f;
                    // velocity에 ray 곱하기 계산값 더하기 계산값
                    // 설정
                    velocity = ray * (4f + i % 7);
                    // 현재 반복 또는 분기 종료
                    break;
                // 24인 경우
                case 24: // 회오리의 접선을 따라 파편과 바람을 위로 띄운다.
                    // 시작에 ray 곱하기 계산값 더하기 계산값 설정
                    start = ray * (.6f + pulse * .5f + i % 5 * .5f);
                    // velocity에 벡터 2 생성 곱하기 6 더하기 벡터
                    // 2 위 곱하기 3 설정
                    velocity = new Vector2(-ray.y, ray.x) * 6f + Vector2.up * 3f;
                    // 현재 반복 또는 분기 종료
                    break;
            }

            // 입자
            var particle = new ParticleSystem.EmitParams
            {
                // 위치 계산
                position = transform.position + (Vector3)start,
                // velocity 계산
                velocity = velocity,
                // 시작 색상 계산
                startColor = Color.Lerp(_tint, Color.white, (i % 4) * .2f),
                // 시작 크기 계산
                startSize = .32f + i % 7 * .12f,
                // 시작 수명 계산
                startLifetime = .6f + i % 5 * .16f,
                // 회전 계산
                rotation = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg
            // 이어진 식을 마무리
            };
            // Emit 입자목록
            _particles.Emit(particle, 1);
        }
    }

    // 씬을 떠날 때 임시 스프라이트를 해제한다.
    // 전투 각성기 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        if (_particleMaterial != null)
        {
            Destroy(_particleMaterial);
        }
        if (_pixel != null)
        {
            Destroy(_pixel);
        }
    }
}
