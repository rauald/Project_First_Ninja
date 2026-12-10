using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TalentEffectType = TalentService.EffectType;
using GearEffect = EquipmentInventory.EffectType;
using Enemy = BattleEnemyRoster.Enemy;

public sealed class BattleSession : MonoBehaviour
{
    // 상자 개수
    private const int CHEST_COUNT = 10;
    // 스킬 선택지 새로고침을 해금하는 운명 개변 특성
    // ID다.
    // 스킬 갱신 특성 ID
    private const int SKILL_REFRESH_TALENT_ID = 1;
    // Moving Parameter 여부
    private static readonly int _isMovingParameter = Animator.StringToHash("IsMoving");
    // death 전환신호
    private static readonly int _deathTrigger = Animator.StringToHash("Death");
    // 파동 간격
    [SerializeField, Min(BattleWaveProgression.SPAWN_WINDOW)] private float _waveInterval = 60f;

    // 전장
    [SerializeField] private BattleMap _map;
    // 입력
    [SerializeField] private BattleInput _input;
    // 전투화면
    [SerializeField] private BattleHud _hud;
    // 카메라
    [SerializeField] private Camera _camera;
    // 플레이어
    [SerializeField] private SpriteRenderer _player;
    // 플레이어 애니메이터
    [SerializeField] private Animator _playerAnimator;
    // 액터루트 트랜스폼
    [SerializeField] private Transform _actors;
    // 캐릭터목록
    [SerializeField] private Sprite[] _characters;
    // 몬스터 프리팹목록
    [SerializeField] private Monster[] _monsterPrefabs;
    // 캐릭터 애니메이션목록
    [SerializeField] private RuntimeAnimatorController[] _characterAnimations;
    // 공격 Icons 배열
    [SerializeField] private Sprite[] _attackIcons;

    // 각성기 ID 19~24의 캐릭터별 컷신을 재생하는
    // Animator Controller다.
    // 각성기 컷신 Controllers 배열
    [SerializeField] private RuntimeAnimatorController[] _awakeningCutsceneControllers;
    // 유성낙화의 소환 두루마리와 소멸 연기다.
    // 운석 두루마리 스프라이트
    [SerializeField] private Sprite _meteorScroll;
    // 운석 연기 스프라이트
    [SerializeField] private Sprite _meteorSmoke;
    // 운석 몸체 스프라이트
    [SerializeField] private Sprite _meteorBody;
    // 운석 파편 스프라이트
    [SerializeField] private Sprite _meteorDebris;
    // 운석 지면 불 배열
    [SerializeField] private Sprite[] _meteorGroundFire;
    // 운석 Shockwave 스프라이트
    [SerializeField] private Sprite _meteorShockwave;
    // 창해범람의 부상·회전·돌진을 4×4 순서로 담은
    // 스프라이트 시트다.
    // 바다 수룡 Sheet 텍스처
    [SerializeField] private Texture2D _oceanDragonSheet;
    // 바다 표면 텍스처
    [Tooltip("수면을 타일링하는 텍스처입니다. 반복이 필요한 이미지는 Wrap Mode를 Repeat로 설정합니다.")]
    [SerializeField] private Texture2D _oceanSurfaceTexture;
    // 바다 소용돌이 스프라이트
    [Tooltip("소용돌이 중심이 맞도록 스프라이트의 피벗을 가운데로 설정합니다.")]
    [SerializeField] private Sprite _oceanWhirlpoolSprite;
    // 바다 수룡 Eye 스프라이트
    [Tooltip("수룡의 눈빛 중심이 맞도록 스프라이트의 피벗을 가운데로 설정합니다.")]
    [SerializeField] private Sprite _oceanDragonEyeSprite;

    // 진기폭발과 유성낙화의 비교용 Particle
    // System 연출을 선택한다.
    // 사용 입자 시스템 각성기목록 여부
    [SerializeField] private bool _useParticleSystemAwakenings;
    [System.Serializable]
    internal struct ElementalRange
    {
        // 이름
        public string Name;
        // 반경
        [Min(.01f)] public float Radius;
    }

    // 속성 Ranges 배열
    [SerializeField] private ElementalRange[] _elementalRanges;
    // 속성 스프라이트목록
    [SerializeField] private Texture2D[] _elementalSprites;
    // 속성 스프라이트 캐시
    private readonly Dictionary<(int, int), Sprite> _elementalSpriteCache = new();

    // 전투 세션 종료 시 자원 해제
    private void OnDestroy()
    {
        // 스프라이트 순회 항목
        foreach (Sprite sprite in _elementalSpriteCache.Values)
            Destroy(sprite);
    }

    /// <summary>
    /// 속성 스프라이트 조회
    /// </summary>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <param name="frame">
    /// 프레임
    /// </param>
    /// <returns>
    /// 속성 스프라이트
    /// </returns>
    public Sprite GetElementalSprite(int slot, int frame = 0)
    {
        // 계산값 같음 계산값 또는 계산값 이상 계산값 또는 반대
        // 계산값 항목 확인
        if (_elementalSprites == null || slot >= _elementalSprites.Length || !_elementalSprites[slot])
            // 빈 참조 반환
            return null;
        // 속성 스프라이트 캐시 여러 값을 묶음 키 조회 확인
        // 스프라이트 추출 값
        if (_elementalSpriteCache.TryGetValue((slot, frame), out Sprite sprite))
            // 스프라이트 반환
            return sprite;
        // 텍스처
        Texture2D texture = _elementalSprites[slot];
        // sheet 여부
        bool sheet = slot is 5 or 12;
        // 너비
        int width = texture.width / (sheet ? 4 : 1);
        // 높이
        int height = texture.height / (sheet ? 2 : 1);
        // 사각영역
        var rect = new Rect(frame % 4 * width, sheet ? (1 - frame / 4) * height : 0, width, height);
        // 프레임 초과 0 그리고 계산값 패턴 일치 여부 확인
        if (frame > 0 && (slot is 6 or 8))
        {
            // piece
            int piece = frame - 1;
            // 너비 나눌 값 3
            width /= 3;
            // 높이 나눌 값 3
            height /= 3;
            // 사각영역에 사각영역 생성 설정
            rect = new Rect(piece % 3 * width, piece / 3 * height, width, height);
        }
        // 앞선 조건과 다른 경우
        else if (frame > 0 && slot == 9)
        {
            // visible 높이
            int visibleHeight = Mathf.Max(1, height * frame / 12);
            // 사각영역에 사각영역 생성 설정
            rect = new Rect(0, height - visibleHeight, width, visibleHeight);
        }
        // 스프라이트에 스프라이트 생성 설정
        sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        // 속성 스프라이트 캐시 여러 값을 묶음 추가
        _elementalSpriteCache.Add((slot, frame), sprite);
        // 스프라이트 반환
        return sprite;
    }
    // 상자 스프라이트
    [SerializeField] private Sprite _chestSprite;
    // 경험치 스프라이트목록
    [SerializeField] private Sprite[] _experienceSprites;
    // 은자 스프라이트
    [SerializeField] private Sprite _silverSprite;
    // 금자 스프라이트
    [SerializeField] private Sprite _goldSprite;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [System.Serializable]
    private struct TestSkill
    {
        // 액티브 여부
        public bool IsActive;
        // ID
        [Min(0)] public int Id;
    }

#if UNITY_EDITOR
    // enable 각성기 For Testing 여부
    [Header("각성기 테스트")]
    // 에디터에서 성급에 관계없이 각성기 버튼을 표시한다.
    [SerializeField] private bool _enableAwakeningForTesting;
#endif


    // 사용 테스트 선택지목록 여부
    [Header("레벨업 선택지 테스트")]
    [SerializeField] private bool _useTestChoices;
    // 테스트 선택지 1
    [SerializeField] private TestSkill _testChoice1;
    // 테스트 선택지 2
    [SerializeField] private TestSkill _testChoice2;
    // 테스트 선택지 3
    [SerializeField] private TestSkill _testChoice3;

    // 테스트 레벨 위 실행
    [ContextMenu("테스트 레벨업")]
    private void TriggerTestLevelUp()
    {
        // 계산값 또는 계산값 또는 결과 여부 종료상태 또는
        // 전투화면 보유 모달 확인
        if (!Application.isPlaying || Skills == null || !_game.Characters.IsTestModeEnabled
            // 반대 사용 테스트 선택지목록도 대안으로 검사
            || !_useTestChoices || _result.IsFinished || _hud.HasModal)
        {
            // 함수 실행 종료
            return;
        }
        // For Testing 진행
        _levelUp.AdvanceForTesting();
        // 선택지목록 추첨
        DrawChoices();
        // 전투화면 갱신
        RefreshHud();
    }
#endif

    // 풀 설정
    private BattlePoolSetup _poolSetup;
    // 몬스터 목록
    private BattleEnemyRoster _enemyRoster;
    // 몬스터목록
    private IReadOnlyList<Enemy> Enemies => _enemyRoster.Enemies;
    // 드롭목록
    private readonly BattleDrops _drops = new();
    // waves
    private BattleWaveProgression _waves;
    private float _dungeonTimeRemaining;
    private bool _hasSpawnedDungeonWave;
    private int _dungeonChoicesRemaining;
    private readonly DungeonEnemyBehavior _dungeonEnemy = new();
    // 캐릭터
    private BattleCharacterSetup _character;
    // 플레이어 몸체 반경
    private float _playerBodyRadius;
    // 이동
    private readonly BattlePlayerMovement _movement = new();


    // 선택지목록
    private List<BattleSkills.Choice> _choices = new();
    // 게임
    private GameManager _game;
    // 스킬 Combat
    private BattleSkillCombat _skillCombat;
    // 전투 레벨 데이터
    private CsvTable _battleLevelData;
    // 스테이지 ID
    private int _stageId;
    // 레벨 위
    private readonly BattleLevelUp _levelUp = new();
    // 처치수
    private int _kills;
    // 플레이어 체력
    private readonly BattlePlayerHealth _playerHealth = new();
    // 한 전투에서 각성기를 사용했는지 기록한다.
    // 각성기
    private readonly BattleAwakening _awakening = new();
    // 현재 각성 연출과 경과 시간, 적용한 타격 수를
    // 추적한다.
    // 각성기 풀목록 조회표
    private readonly Dictionary<(int, bool), ObjectPool<BattleAwakeningEffect>> _awakeningPools = new();
    // 스킬 풀목록 조회표
    private readonly Dictionary<(int, BattleSkillEffect.Channel), ObjectPool<BattleSkillEffect>> _skillPools = new();

    /// <summary>
    /// 효과 풀목록 준비
    /// </summary>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private System.Collections.IEnumerator PrepareEffectPools()
    {
        // ID 이하 6 동안 반복
        // ID
        for (int id = 1; id <= 6; id++)
        {
            // 스킬 풀 조회
            GetSkillPool(id, BattleSkillEffect.Channel.Basic);
            // 스킬 풀 조회
            GetSkillPool(id, BattleSkillEffect.Channel.Impact);
            // 빈 참조까지 대기
            yield return null;
        }
        // ID 이하 18 동안 반복
        // ID
        for (int id = 7; id <= 18; id++)
        {
            // 스킬 풀 조회
            GetSkillPool(id, BattleSkillEffect.Channel.Elemental);
            // 빈 참조까지 대기
            yield return null;
        }
        // 스킬 풀 조회
        GetSkillPool(13, BattleSkillEffect.Channel.Impact);
        // ID 이하 24 동안 반복
        // ID
        for (int id = 19; id <= 24; id++)
        {
            // 스킬 풀 조회
            GetSkillPool(id, BattleSkillEffect.Channel.Feedback);
            // 각성기 풀 조회
            GetAwakeningPool(id, false);
            // 빈 참조까지 대기
            yield return null;
        }
        // 각성기 풀 조회
        GetAwakeningPool(19, true);
        // 각성기 풀 조회
        GetAwakeningPool(20, true);
    }

    // 스킬 ID와 표현 방식별로 독립적인 풀을 만든다.
    /// <summary>
    /// 스킬 풀 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="channel">
    /// 채널
    /// </param>
    /// <returns>
    /// 스킬 풀
    /// </returns>
    internal ObjectPool<BattleSkillEffect> GetSkillPool(int id, BattleSkillEffect.Channel channel)
    {
        // 키
        var key = (id, channel);
        // 반대 스킬 풀목록 키 키 조회 확인
        // 풀 추출 값
        if (!_skillPools.TryGetValue(key, out var pool))
        {
            // 풀에 씬 풀 생성 설정
            pool = PoolManager.Instance.CreateScenePool(_actors,
                // 식의 값 인수 전달
                // 루트 입력
                root => BattleSkillEffect.CreatePooled(root, id, channel, this), 10);
            // 스킬 풀목록 키 추가
            _skillPools.Add(key, pool);
        }
        // 풀 반환
        return pool;
    }

    /// <summary>
    /// 각성기 풀 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="particle">
    /// 입자 여부
    /// </param>
    /// <returns>
    /// 각성기 풀
    /// </returns>
    private ObjectPool<BattleAwakeningEffect> GetAwakeningPool(int id, bool particle)
    {
        // 키
        var key = (id, particle);
        // 풀 추출 값
        if (!_awakeningPools.TryGetValue(key, out var pool))
        {
            // 루트 입력
            pool = PoolManager.Instance.CreateScenePool(_actors, root => CreateAwakening(root, id, particle), 1);
            _awakeningPools.Add(key, pool);
        }
        return pool;
    }

    /// <summary>
    /// 각성기 생성
    /// </summary>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="particle">
    /// 입자 여부
    /// </param>
    /// <returns>
    /// 각성기
    /// </returns>
    private BattleAwakeningEffect CreateAwakening(Transform root, int id, bool particle)
    {
        // 인덱스
        int index = id - 19;
        // 컨트롤러
        RuntimeAnimatorController controller = _awakeningCutsceneControllers != null
            // 인덱스도 검사
            && index < _awakeningCutsceneControllers.Length ? _awakeningCutsceneControllers[index] : null;
        // 효과
        var effect = BattleAwakeningEffect.Create(root, _camera, controller, _player,
            // 공격 Icons 항목 인수 전달
            _attackIcons[id - 1], _player.sharedMaterial, id, particle);
        // ID 같음 20 확인
        if (id == 20)
            // 운석 설정
            effect.ConfigureMeteor(_meteorScroll, _meteorSmoke, _meteorBody, _meteorDebris, _meteorGroundFire, _meteorShockwave, _map);
        // ID 같음 21 그리고 바다 수룡 Sheet 다름 빈
        // 참조 확인
        if (id == 21 && _oceanDragonSheet != null)
            // 바다 설정
            effect.ConfigureOcean(_oceanDragonSheet, _map, _oceanSurfaceTexture, _oceanWhirlpoolSprite,
                // 바다 수룡 Eye 스프라이트 인수 전달
                _oceanDragonEyeSprite);
        // ID 같음 22 확인
        if (id == 22)
            // 가시 만개 설정
            effect.ConfigureThornBloom(_map);
        // 효과 반환
        return effect;
    }
    // 시전 시점의 각성기 기본 피해다.
    // 일시정지중 By 앱 여부
    private bool _isPausedByApp;
    // 결과
    private readonly BattleResult _result = new();
    // Refreshed 선택지목록 여부
    private bool _hasRefreshedChoices;

    // 스킬목록
    public BattleSkills Skills { get; private set; }
    // 효과 일시정지중 여부
    public bool IsEffectPaused => _isPausedByApp || _hud.HasModal || _awakening.IsPlaying;
    // 설정
    public SaveLoadData Settings => _game.Save.CurData;
    // 대상 경험치
    private int TargetExperience => _levelUp.TargetExperience;
    // 최대 체력
    private float MaxHealth => _character.BaseHealth * (1f + Skills.GetPassiveBonus(3) / 1000f);

    // 특성 데이터와 기존 전투 패시브의 단위는 천분율이다.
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

    // 첫 프레임 전에 초기 설정
    private void Start()
    {
        if (GameManager.Instance == null || GameManager.Instance.ActiveStageId == 0)
        {
            _map.SetTerrain(1);
            BattleCharacterSetup.SetPlayerSprite(_player, _characters[0]);
            FollowPlayer();
            _hud.ShowUnavailable();
        }
    }

    /// <summary>
    /// 대상 항목 준비
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    internal System.Collections.IEnumerator PrepareForEntry(GameManager game)
    {
        // 게임에 게임 설정
        _game = game;
        if (_game.IsDungeonBattle)
        {
            _dungeonEnemy.Prepare(_actors, _attackIcons[7], _attackIcons);
        }
        // 데이터
        DataManager data = DataManager.Instance;
        // 전투 레벨 데이터에 표 조회 설정
        _battleLevelData = data.GetTable("BattleLevelData");
        // 풀 설정에 전투 풀 설정 생성 설정
        _poolSetup = new BattlePoolSetup(_actors, _attackIcons[7], _monsterPrefabs);
        // 몬스터 목록에 전투 몬스터 목록 생성 설정
        CreateEnemyRoster(data);
        // 스킬 Combat에 전투 스킬 Combat 생성 설정
        CreateSkillCombat();
        // waves에 전투 파동 성장 생성 설정
        CreateWaveProgression();
        // 풀 설정 준비까지 대기
        yield return _poolSetup.Prepare(CHEST_COUNT);
        // 효과 풀목록 준비까지 대기
        yield return PrepareEffectPools();
        // 피해 Labels 준비
        _hud.PrepareDamageLabels();
        // 빈 참조까지 대기
        yield return null;
    }

    // 준비완료 전투 시작
    internal void StartPreparedBattle() => BeginStage();

    // 스테이지 시작
    private void BeginStage()
    {
        // 지연 반환을 취소한 뒤 재도전에 사용할 객체를 모두
        // 회수한다.
        StopAllCoroutines();
        // 몬스터 목록 초기화
        _enemyRoster.Reset();
        if (_game.IsDungeonBattle)
        {
            CreateEnemyRoster(DataManager.Instance);
            CreateWaveProgression();
            CreateSkillCombat();
        }
        // 풀 순회 항목
        foreach (var pool in _skillPools.Values) pool.ReturnAll();
        // 풀 순회 항목
        foreach (var pool in _awakeningPools.Values) pool.ReturnAll();
        // waves 초기화
        _waves.Reset();
        // 피해 Labels 초기화
        _hud.ResetDamageLabels();
        // 드롭목록 초기화
        _drops.Reset();
        // 선택지목록 비우기
        _choices.Clear();
        // 스테이지 ID에 게임 액티브 스테이지 ID 설정
        _stageId = _game.ActiveStageId;
        // 처치수에 0 설정
        _kills = 0;
        // 레벨 위 초기화
        _levelUp.Reset(_battleLevelData);
        _hasSpawnedDungeonWave = false;
        _dungeonEnemy.Reset();
        _dungeonChoicesRemaining = _game.IsDungeonBattle ? 20 : 0;
        _dungeonTimeRemaining = _game.IsDungeonBattle
            ? _game.Dungeons.GetTimeLimit(_game.ActiveDungeon, _stageId) : 0f;
        // 각성기 초기화
        _awakening.Reset();
        // 결과 초기화
        _result.Reset();
        // 보유 Refreshed 선택지목록에 거짓 설정
        _hasRefreshedChoices = false;
        // 트랜스폼 로컬 위치에 벡터 3 zero 설정
        _player.transform.localPosition = Vector3.zero;
        // 플레이어 flip 가로에 거짓 설정
        _player.flipX = false;
        // 이동 초기화
        _movement.Reset();
        // 지형 설정
        _map.SetTerrain(_game.Stages.GetMapType(_game.IsDungeonBattle ? 1 : _stageId));
        // 캐릭터목록
        CharacterProgression characters = _game.Characters;
        // 캐릭터
        int character = characters.EquippedCharacterId;
        // 캐릭터에 전투 캐릭터 설정 생성 설정
        _character = new BattleCharacterSetup(_game, character, DataManager.Instance, characters.IsTestModeEnabled);
        // 스킬목록에 캐릭터 스킬목록 설정
        Skills = _character.Skills;
        // 스킬 Combat 초기화
        _skillCombat.Reset(_character);
        // 플레이어 체력 초기화
        _playerHealth.Reset(_character.StartingHealth, _character.StartingShield);
        // 플레이어 몸체 반경에 표시 적용 설정
        _playerBodyRadius = BattleCharacterSetup.ApplyPresentation(_player, _playerAnimator,
            // 캐릭터목록 항목 인수 전달
            _characters[character - 1], _characterAnimations[character - 1]);
        // 상자목록 소환
        if (!_game.IsDungeonBattle)
        {
            _enemyRoster.SpawnChests(CHEST_COUNT, _chestSprite);
        }

        // Stick 초기화
        _input.ResetStick();
        // 모달 닫기
        _hud.CloseModal();
        if (_dungeonChoicesRemaining > 0)
        {
            DrawDungeonChoice();
        }
        // 플레이어 추적
        FollowPlayer();
        // 전투화면 갱신
        RefreshHud();
    }

    // 장착 장비 효과의 합계를 읽는다.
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

    // 출전 시 이동속도에 전투 중 선택한 패시브 배율을
    // 추가한다.
    /// <summary>
    /// 이동 속도 조회
    /// </summary>
    /// <returns>
    /// 이동 속도
    /// </returns>
    private float GetMoveSpeed()
    {
        // 보너스
        int bonus = TalentValue(TalentEffectType.MoveSpeed) + EquipmentValue(GearEffect.MoveSpeed);
        float dungeonSlow = _dungeonEnemy.SlowRemaining > 0f ? .65f : 1f;
        return _character.MoveSpeed * .32f * (1f + bonus / 1000f) * (1f + Skills.GetPassiveBonus(6) / 1000f) * dungeonSlow;
    }


    // 전투 세션 매 프레임 갱신
    private void Update()
    {
        // 계산값 또는 계산값 또는 여부 일시정지중 By 앱 또는
        // 전투화면 보유 모달 확인
        if (Skills == null || _result.IsFinished || _isPausedByApp || _hud.HasModal)
        {
            // 함수 실행 종료
            return;
        }

        // 이번 프레임 경과 시간
        float delta = Time.deltaTime;
        // 각성기 여부 Playing 확인
        if (_awakening.IsPlaying)
        {
            // 각성기 갱신
            UpdateAwakening(delta);
            // 함수 실행 종료
            return;
        }

        // 이동 이동 결과
        Vector2 position = _movement.Move(_player, _playerAnimator, _input.Direction, GetMoveSpeed() * delta,
            // 플레이어 몸체 반경 인수 전달
            _playerBodyRadius, _map, Enemies);

        // waves 진행
        if (_game.IsDungeonBattle)
        {
            if (!AdvanceDungeonWave(delta))
            {
                return;
            }
        }
        else
        {
            _waves.Advance(delta, _waveInterval);
        }
        // 몬스터목록 이동
        MoveEnemies(delta, position);
        // 플레이어 체력 현재 이하 0 확인
        if (_playerHealth.Current <= 0f)
        {
            // 종료
            Finish(false);
            // 함수 실행 종료
            return;
        }

        // 스킬목록 발사
        _skillCombat.FireSkills(delta);
        // 반대 레벨 Ups 처리 확인
        if (!ProcessLevelUps())
        {
            // 드롭목록 수집
            CollectDrops(delta, position);
        }
        // 전투화면 갱신
        RefreshHud();
        // 계산값 그리고 계산값 그리고 반대 계산값 그리고 반대
        // 드롭목록 보유 대기중 획득 확인
        // 몬스터 입력
        if ((_game.IsDungeonBattle ? _hasSpawnedDungeonWave : _waves.HasFinalBossSpawned)
            && !Enemies.Any(enemy => !enemy.IsChest) && !_hud.HasModal
            // 반대 드롭목록 보유 대기중 획득도 검사
            && !_drops.HasPendingPickup)
        {
            // 종료
            Finish(true);
        }
    }

    // 전투 세션 프레임 후반 갱신
    private void LateUpdate()
    {
        FollowPlayer();
    }

    // 플레이어 추적
    private void FollowPlayer()
    {
        BattleCameraFollow.Follow(_camera, _map, _player.transform.position,
            _awakening.CameraOffset);
        _hud.MoveHealthBar(_camera.WorldToScreenPoint(_player.transform.position + Vector3.down * .55f));
    }

    /// <summary>
    /// 앱 일시정지 및 재개 처리
    /// </summary>
    /// <param name="isPaused">
    /// 일시정지중 여부
    /// </param>
    private void OnApplicationPause(bool isPaused)
    {
        _isPausedByApp = isPaused;
        if (isPaused)
        {
            _input.ResetStick();
        }
    }

    /// <summary>
    /// 몬스터 소환 시도
    /// </summary>
    /// <param name="field">
    /// 열
    /// </param>
    /// <param name="experienceRow">
    /// 경험치 행
    /// </param>
    /// <param name="wave">
    /// 파동
    /// </param>
    /// <returns>
    /// 소환 몬스터 성공 여부
    /// </returns>
    private bool TrySpawnEnemy(int field, int experienceRow, int wave)
    {
        return _enemyRoster.TrySpawn(_stageId, field, experienceRow, wave, _player.transform.position, _playerBodyRadius);
    }

    private bool AdvanceDungeonWave(float delta)
    {
        if (!_hasSpawnedDungeonWave)
        {
            _hasSpawnedDungeonWave = _enemyRoster.TrySpawn(_stageId, 2, 8, 1,
                _player.transform.position, _playerBodyRadius);
            if (_hasSpawnedDungeonWave)
            {
                Enemy enemy = Enemies[0];
                Vector2 player = _player.transform.position;
                float distance = Mathf.Max(3f, enemy.BodyRadius + _playerBodyRadius + .5f);
                enemy.BodyPosition = _map.ClampInside(player + Vector2.up * distance, enemy.BodyRadius);
                enemy.View.transform.position = enemy.BodyPosition;
            }
        }

        _dungeonTimeRemaining = Mathf.Max(0f, _dungeonTimeRemaining - delta);
        if (_dungeonTimeRemaining > 0f)
        {
            return true;
        }

        RefreshHud();
        Finish(false);
        return false;
    }

    private void CreateEnemyRoster(DataManager data)
    {
        CsvTable stages = data.GetTable("StageData");
        CsvTable monsters = data.GetTable("MonsterData");
        if (_game.IsDungeonBattle)
        {
            int stage = _game.ActiveStageId;
            int id = _game.Dungeons.GetMonsterId(_game.ActiveDungeon, stage);
            stages = DungeonBattleTables.CreateStage(stage, id);
            monsters = DungeonBattleTables.CreateMonster(monsters, id, stage);
        }

        _enemyRoster = new BattleEnemyRoster(this, _poolSetup, _map, _monsterPrefabs,
            stages, monsters, data.GetTable("DefaultData"));
    }

    private void CreateWaveProgression()
    {
        _waves = new BattleWaveProgression(_enemyRoster.HasLivingMonsters, TrySpawnEnemy,
            _enemyRoster.ClearMonsters, _hud.ShowSpawnWarning);
    }

    private void CreateSkillCombat()
    {
        _skillCombat = new BattleSkillCombat(this, _player, _camera, _map, _hud, _attackIcons, _elementalRanges,
            _movement, _playerHealth, Enemies, () => _kills, RemoveEnemy, MoveEnemy);
    }

    private void DrawDungeonChoice()
    {
        if (_dungeonChoicesRemaining == 0)
        {
            return;
        }

        if (DrawChoices())
        {
            _levelUp.AdvanceDungeonLevel();
        }
        else
        {
            _dungeonChoicesRemaining = 0;
        }
    }

    /// <summary>
    /// 몬스터 이동
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    private void MoveEnemy(Enemy enemy, Vector2 destination, Vector2 player) =>
        enemy.Controller.Move(enemy, destination, player, _playerBodyRadius, _map, Enemies);

    /// <summary>
    /// 몬스터 목록 이동
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    private void MoveEnemies(float delta, Vector2 player)
    {
        // 회피
        float dodge = _character.Dodge + TalentValue(TalentEffectType.Dodge) + EquipmentValue(GearEffect.Dodge);
        if (_game.IsDungeonBattle)
        {
            if (Enemies.Count > 0)
            {
                _dungeonEnemy.Advance(Enemies[0], player, delta, _character.Passives[7], dodge, MoveEnemy,
                    RemoveEnemy, ApplyMonsterHit, () => _playerHealth.ApplyDamage(float.MaxValue), GetDungeonSafePosition,
                    _map, _camera);
            }
            return;
        }

        _enemyRoster.Advance(delta, player, _playerBodyRadius, _stageId, _character.Passives[7], dodge,
            RemoveEnemy, ApplyMonsterHit);
    }

    private Vector2 GetDungeonSafePosition(Vector2 player)
    {
        Vector2 viewCenter = _camera.transform.position;
        float radius = Mathf.Min(_camera.orthographicSize * _camera.aspect, _camera.orthographicSize) - 1.25f;
        Vector2 candidate = viewCenter + Random.insideUnitCircle.normalized * Mathf.Max(0f, radius * .8f);
        return _map.ClampInside(candidate, 1.25f);
    }

    /// <summary>
    /// 몬스터 타격 적용
    /// </summary>
    /// <param name="damage">
    /// 피해
    /// </param>
    private void ApplyMonsterHit(float damage)
    {
        // 방어력
        float defense = _character.BaseDefense * (1f + Skills.GetPassiveBonus(2) / 1000f);
        // 감소율
        float reduction = Mathf.Clamp01(EquipmentValue(GearEffect.DamageReduction) / 1000f);
        // 피해에 피해 적용 설정
        damage = _playerHealth.ApplyDamage(Mathf.Max(1f, damage * 100f / (100f + defense) * (1f - reduction)));
        // 피해 초과 0 확인
        if (damage > 0f)
        {
            // 피해 표시
            _hud.ShowDamage(_player.transform.position, damage, true);
            // 소리 매니저 인스턴스 존재 시 타격 재생
            SoundManager.Instance?.PlayHit();
        }
    }

    /// <summary>
    /// 몬스터 제거
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    private void RemoveEnemy(Enemy enemy)
    {
        if (_game.IsDungeonBattle)
        {
            _dungeonEnemy.HideSafeZone();
        }
        // 위치 위치
        Vector2 position = enemy.View.transform.position;
        // 유형
        int type = enemy.IsChest ? Random.Range(1, 3) : 0;
        // 반대 몬스터 여부 상자 확인
        if (!enemy.IsChest)
        {
            // 처치수 증가
            _kills++;
            // 소리 매니저 인스턴스 존재 시 몬스터 Defeat 재생
            SoundManager.Instance?.PlayEnemyDefeat();
            // 몬스터 화상 시간 초과 0 그리고 계산값 항목 초과 0
            // 확인
            if (enemy.BurnTime > 0f && _character.Passives[5] > 0f)
            {
                // 패시브 타격 예약
                _skillCombat.QueuePassiveHit(19, position, 1.5f, _character.BaseAttack * _character.Passives[5] * 5f, 20);
            }
            // 캐릭터 Passives 항목 초과 0 확인
            if (_character.Passives[10] > 0f)
            {
                // 회복 플레이어 체력
                _playerHealth.Heal(MaxHealth * _character.Passives[10], MaxHealth, MaxHealth * _character.Passives[11]);
                // 패시브 Feedback 재생
                _skillCombat.PlayPassiveFeedback(22, _player.transform.position, .8f);
            }
        }
        // 수량
        if (!_game.IsDungeonBattle)
        {
            int amount = type == 0 ? enemy.ExperienceReward : type == 1 ? 100 : 1;
            _drops.Spawn(_poolSetup, type, amount, position, _experienceSprites, _silverSprite, _goldSprite);
        }
        // 몬스터 목록 몬스터 제거
        _enemyRoster.Remove(enemy);
    }

    /// <summary>
    /// 드롭목록 수집
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    private void CollectDrops(float delta, Vector2 player)
    {
        // 반경
        float radius = 1.75f * (1f + _character.Passives[16]
            + (TalentValue(TalentEffectType.PickupRange) + EquipmentValue(GearEffect.PickupRange)) / 1000f);
        _drops.Collect(_poolSetup, delta, player, radius, ApplyPickup);
    }

    /// <summary>
    /// 획득 적용
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <returns>
    /// 획득 적용 여부
    /// </returns>
    private bool ApplyPickup(int type, int amount)
    {
        // 유형 분기
        switch (type)
        {
            // 0인 경우
            case 0:
                // 대상 경험치 초과 0 확인
                if (TargetExperience > 0)
                {
                    // 경험치 추가
                    _levelUp.AddExperience(amount * (1f + (Skills.GetPassiveBonus(11) + TalentValue(TalentEffectType.ExperienceGain) + EquipmentValue(GearEffect.ExperienceGain)) / 1000f));
                    // 레벨 Ups 처리 확인
                    if (ProcessLevelUps())
                    {
                        // 참 반환
                        return true;
                    }
                }
                // 현재 반복 또는 분기 종료
                break;
            // 1인 경우
            case 1:
                // 은자 수집
                _drops.CollectSilver(amount, Skills.GetPassiveBonus(10) + TalentValue(TalentEffectType.SilverGain));
                // 현재 반복 또는 분기 종료
                break;
            // 2인 경우
            case 2:
                // 금자 수집
                _drops.CollectGold(amount, Skills.GetPassiveBonus(10) + TalentValue(TalentEffectType.GoldGain) + EquipmentValue(GearEffect.GoldGain));
                // 현재 반복 또는 분기 종료
                break;
        }
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 레벨 상승 처리
    /// </summary>
    /// <returns>
    /// 레벨 상승 처리 여부
    /// </returns>
    private bool ProcessLevelUps() => _levelUp.Process(DrawChoices, _input.ResetStick);

    // 씬을 처음 열 때 종류별 초기 수량을 준비한다.
    // 위치와 표시 속성을 초기화해 이전 대여 상태가 남지
    // 않게 한다.
    // 로비에서 운명 개변을 습득했을 때만 전투 중 새로고침을
    // 허용한다.
    // 갱신 특성 여부
    private bool HasRefreshTalent => _game.Talents.IsLearned(SKILL_REFRESH_TALENT_ID);

    /// <summary>
    /// 선택지목록 추첨
    /// </summary>
    /// <returns>
    /// 선택지목록 추첨 여부
    /// </returns>
    private bool DrawChoices()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 선택지목록에 캐릭터목록 여부 테스트 모드 활성화 그리고
        // 사용 테스트 선택지목록에 따라 값 선택 설정
        _choices = _game.Characters.IsTestModeEnabled && _useTestChoices ? Skills.DrawChoices(new[]
        {
            // 전투 스킬목록 선택지 생성 계산
            new BattleSkills.Choice(_testChoice1.Id, _testChoice1.IsActive),
            // 전투 스킬목록 선택지 생성 계산
            new BattleSkills.Choice(_testChoice2.Id, _testChoice2.IsActive),
            // 전투 스킬목록 선택지 생성 계산
            new BattleSkills.Choice(_testChoice3.Id, _testChoice3.IsActive)
        // 스킬목록 처리
        }) : Skills.DrawChoices();
#else
        _choices = Skills.DrawChoices();
#endif
        // 선택지목록 개수 같음 0 확인
        if (_choices.Count == 0)
        {
            // 거짓 반환
            return false;
        }
        // 선택지목록 표시
        _hud.ShowChoices(_choices, HasRefreshTalent, _hasRefreshedChoices);
        // 참 반환
        return true;
    }

    // 선택지목록 갱신
    public void RefreshChoices()
    {
        if (_choices.Count > 0 && !_hasRefreshedChoices && HasRefreshTalent)
        {
            _hasRefreshedChoices = true;
            DrawChoices();
        }
    }

    /// <summary>
    /// 스킬 선택
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    public void ChooseSkill(int index)
    {
        // 인덱스 미만 0 또는 인덱스 이상 선택지목록 개수 확인
        if (index < 0 || index >= _choices.Count)
        {
            // 함수 실행 종료
            return;
        }
        // 이전
        float previous = MaxHealth;
        // 선택지
        BattleSkills.Choice choice = _choices[index];
        // Learn 스킬목록
        Skills.Learn(choice);
        // Increase 플레이어 체력
        _playerHealth.Increase(MaxHealth - previous);
        // 선택지목록 비우기
        _choices.Clear();
        // 모달 닫기
        _hud.CloseModal();
        // 반대 선택지 여부 액티브 확인
        if (!choice.IsActive)
        {
            // 전투 스킬 효과 재생
            BattleSkillEffect.Play(this, _player.transform, 19, _hud.GetSkillIcon(choice.Id, false),
                // 트랜스폼 위치 인수 전달
                _player.transform.position, .75f, .65f, 1);
        }
        if (_dungeonChoicesRemaining > 0)
        {
            _dungeonChoicesRemaining--;
            DrawDungeonChoice();
        }

        // 전투화면 갱신
        RefreshHud();
    }

    // 해금한 각성기를 전투에서 한 번만 발동한다.
    // 각성기 발동
    public void ActivateAwakening()
    {
        // 계산값 또는 계산값 또는 여부 일시정지중 By 앱 또는
        // 캐릭터 각성기 ID 패턴 일치 여부 확인
        if (Skills == null || !_character.HasAwakening || _awakening.HasCast || _result.IsFinished
            // 전투화면도 대안으로 검사
            || _hud.HasModal || _isPausedByApp || _character.AwakeningId is < 19 or > 24)
        {
            // 함수 실행 종료
            return;
        }

        // 연출이 시작되면 이전 터치를 해제하고 이동 애니메이션을
        // 멈춘다.
        // ID
        int id = _character.AwakeningId;
        // 풀
        var pool = GetAwakeningPool(id, _useParticleSystemAwakenings && id is 19 or 20);
        // 반대 시작 시도 확인
        if (!_awakening.TryBegin(pool, _player.sprite, () => _skillCombat.CalculateSkillDamage(id, Skills.GetAttack(id).Damage)))
        {
            // 함수 실행 종료
            return;
        }

        // Stick 초기화
        _input.ResetStick();
        // Bool 설정
        _playerAnimator.SetBool(_isMovingParameter, false);
        // 전투화면 갱신
        RefreshHud();
    }

    // 연출마다 정해진 타격 순간에 한 번 피해를 적용하고
    // 종료 시 풀에 반환한다.
    /// <summary>
    /// 각성기 갱신
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    private void UpdateAwakening(float delta)
    {
        // allow Repeat 여부
        bool allowRepeat = false;
#if UNITY_EDITOR
        allowRepeat = _game.Characters.IsTestModeEnabled && _enableAwakeningForTesting;
#endif
        if (_awakening.Advance(delta, HitAwakeningTargets, allowRepeat))
        {
            _input.ResetStick();
            RefreshHud();
        }
    }

    // 각성기 Targets 타격
    private void HitAwakeningTargets() => _skillCombat.HitAwakeningTargets(_character.AwakeningId, _awakening.Damage);

    // 전투화면 갱신
    private void RefreshHud()
    {
        // 대상
        int target = TargetExperience;
        _hud.Refresh(_levelUp.Level, target > 0 ? Mathf.Clamp01(_levelUp.Experience / target) : 1f, _playerHealth.Current / MaxHealth, _drops.Silver, _drops.Gold,
            _character.HasAwakening, _awakening.HasCast);
        if (_game.IsDungeonBattle)
        {
            _hud.SetDungeonTime(_dungeonTimeRemaining);
        }
        else
        {
            _hud.SetWaveStatus(_waves.Wave, BattleWaveProgression.FINAL_WAVE, _waves.Remaining);
        }
    }

    /// <summary>
    /// 전투 세션 종료
    /// </summary>
    /// <param name="isVictory">
    /// 승리 여부
    /// </param>
    private void Finish(bool isVictory)
    {
        _dungeonEnemy.HideSafeZone();
        // 결과 종료
        _result.Finish(isVictory);
        // Flights 종료
        _skillCombat.EndFlights();
        // 소리 매니저 인스턴스 존재 시 결과 재생
        SoundManager.Instance?.PlayResult(isVictory);
        // Bool 설정
        _playerAnimator.SetBool(_isMovingParameter, false);
        // 반대 여부 승리 확인
        if (!isVictory)
        {
            // 전환신호 설정
            _playerAnimator.SetTrigger(_deathTrigger);
        }
        // Stick 초기화
        _input.ResetStick();
        // 재시도 Settlement
        RetrySettlement();
    }

    // 재시도 Settlement
    public void RetrySettlement() => _result.RetrySettlement(_game, _hud, _stageId, _kills, _drops.Silver, _drops.Gold);

    /// <summary>
    /// 재도전
    /// </summary>
    /// <param name="isNext">
    /// 다음 여부
    /// </param>
    public void Replay(bool isNext)
    {
        if (_result.TryReplay(_game, _stageId, isNext))
        {
            BeginStage();
        }
    }

    /// <summary>
    /// 끝 로비 During 전투 반환
    /// </summary>
    /// <returns>
    /// 끝 로비 During 전투 반환 여부
    /// </returns>
    internal bool ReturnToLobbyDuringBattle() =>
        Skills != null && _result.ReturnToLobbyDuringBattle(_game, _drops.Silver, _drops.Gold);

    // Leave 전투
    public void LeaveBattle() => _result.LeaveBattle(_game);
}
