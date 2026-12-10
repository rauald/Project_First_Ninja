using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameManager : Singleton<GameManager>
{
    // 제목
    [SerializeField] private TitleScreen _title;

    // 저장
    private readonly SaveLoadManager _save = new();
    // 준비완료 여부
    private bool _isReady;
    // 로딩 여부
    private bool _isLoading;
    // Settled 스테이지 여부
    private bool _hasSettledStage;
    // 로딩 오버레이
    [SerializeField] private SceneLoadingOverlay _loadingOverlay;
    // 최소 로딩 화면 SECONDS
    private const float MIN_LOADING_SCREEN_SECONDS = 1f;

    // 캐릭터목록
    public CharacterProgression Characters { get; private set; }
    // 장비
    public EquipmentInventory Equipment { get; private set; }
    // 상점
    public ShopService Shop { get; private set; }
    // 특성목록
    public TalentService Talents { get; private set; }
    // 스테이지목록
    public StageProgression Stages { get; private set; }
    // 액티브 스테이지 ID
    public int ActiveStageId { get; private set; }
    internal DungeonProgression Dungeons { get; private set; }
    internal int ActiveDungeon { get; private set; } = -1;
    internal bool IsDungeonBattle => ActiveDungeon >= 0;

    internal bool TryEnterDungeon(int dungeon, int stage)
    {
        if (_isLoading || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Lobby
            || Dungeons == null || !Dungeons.CanEnter(dungeon, stage, Dungeons.Now))
        {
            return false;
        }

        ActiveDungeon = dungeon;
        ActiveStageId = stage;
        _hasSettledStage = false;
        StartAsyncLoad(SceneType.Game);
        return true;
    }
    // 저장
    public SaveLoadManager Save => _save;

    // 첫 프레임 전에 초기 설정
    private void Start()
    {
        if (Instance != this)
        {
            return;
        }

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        ShowScenePresentation(SceneManager.GetActiveScene());
    }

    // 게임 매니저 종료 시 자원 해제
    protected override void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        base.OnDestroy();
    }

    /// <summary>
    /// 액티브 씬 Changed 이벤트 처리
    /// </summary>
    /// <param name="previous">
    /// 이전
    /// </param>
    /// <param name="current">
    /// 현재
    /// </param>
    private void OnActiveSceneChanged(Scene previous, Scene current)
    {
        ShowScenePresentation(current);
    }

    /// <summary>
    /// 씬 표시 표시
    /// </summary>
    /// <param name="scene">
    /// 씬
    /// </param>
    private void ShowScenePresentation(Scene scene)
    {
        // 씬 유형
        SceneType sceneType = (SceneType)scene.buildIndex;
        // 씬 배경음 재생
        SoundManager.Instance.PlaySceneBgm(sceneType);

        // 씬 유형 분기
        switch (sceneType)
        {
            // 씬 유형 제목인 경우
            case SceneType.Title:
                // 창 열기
                UIManager.Instance.Window.Open(WindowType.Title);
                // 현재 반복 또는 분기 종료
                break;
            // 씬 유형 로비인 경우
            case SceneType.Lobby:
                // 액티브 스테이지 ID에 0 설정
                ActiveStageId = 0;
                // 창 열기
                UIManager.Instance.Window.Open(WindowType.Lobby);
                // 현재 반복 또는 분기 종료
                break;
            // 씬 유형 게임인 경우
            case SceneType.Game:
                // 팝업 닫기
                UIManager.Instance.PopUp.Close();
                // 창 열기
                UIManager.Instance.Window.Open(WindowType.Battle);
                // 현재 반복 또는 분기 종료
                break;
        }
    }

    /// <summary>
    /// 입장 스테이지 시도
    /// </summary>
    /// <param name="stageId">
    /// 스테이지 ID
    /// </param>
    /// <returns>
    /// 입장 스테이지 성공 여부
    /// </returns>
    public bool TryEnterStage(int stageId)
    {
        // 계산값 또는 계산값 또는 계산값 같음 계산값 또는 반대
        // Enter 가능여부 확인
        if (_isLoading || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Lobby
            // 스테이지목록도 대안으로 검사
            || Stages == null || !Stages.CanEnter(stageId))
        {
            // 거짓 반환
            return false;
        }

        // 액티브 스테이지 ID에 스테이지 ID 설정
        ActiveDungeon = -1;
        ActiveStageId = stageId;
        // 보유 Settled 스테이지에 거짓 설정
        _hasSettledStage = false;
        // 비동기 로드 시작
        StartAsyncLoad(SceneType.Game);
        // 참 반환
        return true;
    }

    /// <summary>
    /// 완료 스테이지 시도
    /// </summary>
    /// <param name="silver">
    /// 은자 출력
    /// </param>
    /// <param name="gold">
    /// 금자 출력
    /// </param>
    /// <returns>
    /// 완료 스테이지 성공 여부
    /// </returns>
    public bool TryCompleteStage(out long silver, out long gold)
    {
        return TrySettleBattle(true, 0, 0, out silver, out gold);
    }

    /// <summary>
    /// 정산 전투 시도
    /// </summary>
    /// <param name="isVictory">
    /// 승리 여부
    /// </param>
    /// <param name="collectedSilver">
    /// 수집된 은자
    /// </param>
    /// <param name="collectedGold">
    /// 수집된 금자
    /// </param>
    /// <param name="silver">
    /// 은자 출력
    /// </param>
    /// <param name="gold">
    /// 금자 출력
    /// </param>
    /// <returns>
    /// 정산 전투 성공 여부
    /// </returns>
    public bool TrySettleBattle(bool isVictory, long collectedSilver, long collectedGold, out long silver, out long gold)
    {
        if (IsDungeonBattle)
        {
            silver = gold = 0;
            if (_hasSettledStage || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Game)
            {
                return false;
            }

            _hasSettledStage = Dungeons.TrySettle(ActiveDungeon, ActiveStageId, Dungeons.Now, isVictory,
                out silver, out gold);
            return _hasSettledStage;
        }

        // 은자에 금자 설정값 0 설정
        silver = gold = 0;
        // 계산값 또는 계산값 또는 계산값 다름 계산값 또는 반대
        // 결과 기록 시도 확인
        if (_hasSettledStage || ActiveStageId == 0
            // 씬 매니저도 대안으로 검사
            || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Game
            // 반대 결과 기록 시도도 대안으로 검사
            || !Stages.TryRecordResult(ActiveStageId, isVictory, collectedSilver, collectedGold, out silver, out gold))
        {
            // 거짓 반환
            return false;
        }

        // 보유 Settled 스테이지에 참 설정
        _hasSettledStage = true;
        // 참 반환
        return true;
    }

    /// <summary>
    /// Restart 전투 시도
    /// </summary>
    /// <param name="stageId">
    /// 스테이지 ID
    /// </param>
    /// <returns>
    /// Restart 전투 성공 여부
    /// </returns>
    public bool TryRestartBattle(int stageId)
    {
        if (IsDungeonBattle)
        {
            if (!_hasSettledStage || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Game
                || (stageId != ActiveStageId && stageId != ActiveStageId + 1)
                || !Dungeons.CanEnter(ActiveDungeon, stageId, Dungeons.Now))
            {
                return false;
            }

            ActiveStageId = stageId;
            _hasSettledStage = false;
            return true;
        }

        // 계산값 또는 계산값 또는 계산값 또는 반대 Enter
        // 가능여부 확인
        if (!_hasSettledStage || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Game
            // 계산값 다름 계산값 그리고 계산값 다름 계산값도
            // 대안으로 검사
            || (stageId != ActiveStageId && stageId != Stages.GetNextStage(ActiveStageId)) || !Stages.CanEnter(stageId))
        {
            // 거짓 반환
            return false;
        }

        // 액티브 스테이지 ID에 스테이지 ID 설정
        ActiveStageId = stageId;
        // 보유 Settled 스테이지에 거짓 설정
        _hasSettledStage = false;
        // 참 반환
        return true;
    }

    /// <summary>
    /// 비동기 로드 시작
    /// </summary>
    /// <param name="sceneType">
    /// 씬 유형
    /// </param>
    public void StartAsyncLoad(SceneType sceneType)
    {
        // 인덱스
        int index = (int)sceneType;
        // 계산값 또는 계산값 또는 계산값 또는 인덱스 같음 구성
        // 인덱스 확인
        if (_isLoading || index < 0 || index >= (int)SceneType.Max
            // 계산값 같음 계산값 그리고 반대 계산값도 대안으로 검사
            || (SceneManager.GetActiveScene().buildIndex == (int)SceneType.Title && !_title.CanStart)
            // 인덱스도 대안으로 검사
            || index == SceneManager.GetActiveScene().buildIndex)
        {
            // 함수 실행 종료
            return;
        }

        // 여부 로딩에 참 설정
        _isLoading = true;
        // Coroutine 시작
        StartCoroutine(LoadScene(index));
    }

#if UNITY_EDITOR
    /// <summary>
    /// Account 대상 테스트용 초기화 시도
    /// </summary>
    /// <returns>
    /// 초기화 Account 대상 테스트용 성공 여부
    /// </returns>
    internal bool TryResetAccountForTesting()
    {
        // 여부 로딩 또는 계산값 다름 계산값 또는 반대 For
        // Testing 초기화 시도 확인
        if (_isLoading || SceneManager.GetActiveScene().buildIndex != (int)SceneType.Lobby
            // 반대 For Testing 초기화 시도도 대안으로 검사
            || !_save.TryResetForTesting())
        {
            // 거짓 반환
            return false;
        }

        // 보유 Settled 스테이지에 거짓 설정
        _hasSettledStage = false;
        // 여부 준비완료에 거짓 설정
        _isReady = false;
        // 비동기 로드 시작
        StartAsyncLoad(SceneType.Title);
        // 참 반환
        return true;
    }
#endif

    /// <summary>
    /// 씬 불러오기
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private IEnumerator LoadScene(int index)
    {
        // 시작 제목 여부
        bool fromTitle = SceneManager.GetActiveScene().buildIndex == (int)SceneType.Title;
        // 시작 제목 확인
        if (fromTitle)
        {
            // 진행도 설정
            _title.SetProgress(0f);
        }

        // 오버레이 Started At
        float? overlayStartedAt = null;
        // 반대 시작 제목 확인
        if (!fromTitle)
            // 오버레이 Started At에 로딩 오버레이 표시 설정
            overlayStartedAt = ShowLoadingOverlay();

        // 다음 프레임에서 데이터를 읽기 전에 현재 로딩 UI를
        // 먼저 그린다.
        yield return null;

        // 반대 여부 준비완료 확인
        if (!_isReady)
        {
            // 예외가 날 수 있는 처리 시작
            try
            {
                // Tables 불러오기
                DataManager.Instance.LoadTables();
                // 데이터 불러오기
                _save.LoadData();
                // 캐릭터목록에 캐릭터 성장 생성 설정
                Characters = new CharacterProgression(_save.CurData, DataManager.Instance.GetTable, _save.SaveData);
                // 장비에 장비 인벤토리 생성 설정
                Equipment = new EquipmentInventory(_save.CurData, DataManager.Instance.GetTable, _save.SaveData);
                // 상점에 상점 서비스 생성 설정
                Shop = new ShopService(_save.CurData, DataManager.Instance.GetTable, _save.SaveData);
                // 특성목록에 특성 서비스 생성 설정
                Talents = new TalentService(DataManager.Instance.GetTable("AbilityData"), _save.CurData, _save.SaveData);
                // 스테이지목록에 스테이지 성장 생성 설정
                Stages = new StageProgression(DataManager.Instance.GetTable("StageData"), _save.CurData, _save.SaveData);
                Dungeons = new DungeonProgression(DataManager.Instance.GetTable, _save.CurData, _save.SaveData);
                // 캐릭터목록 초기화
                Characters.Initialize();
                // 인스턴스 초기화
                SoundManager.Instance.Initialize(_save);
                // 여부 준비완료에 참 설정
                _isReady = true;
            }
            // 발생한 예외 처리
            // 예외 예외
            catch (Exception exception)
            {
                // Log 예외
                Debug.LogException(exception, this);
                // 시작 제목 확인
                if (fromTitle)
                {
                    // 재시도 표시
                    _title.ShowRetry();
                }

                // 씬 로딩 종료
                EndSceneLoading();
                // 코루틴 종료
                yield break;
            }
        }

        // operation
        AsyncOperation operation = SceneManager.LoadSceneAsync(index);
        // operation 같음 빈 참조 확인
        if (operation == null)
        {
            // 시작 제목 확인
            if (fromTitle)
            {
                // 재시도 표시
                _title.ShowRetry();
            }

            // 씬 로딩 종료
            EndSceneLoading();
            // 코루틴 종료
            yield break;
        }

        // operation allow 씬 Activation에
        // 거짓 설정
        operation.allowSceneActivation = false;

        // operation 진행도 미만 0.9 동안 반복
        while (operation.progress < 0.9f)
        {
            // 시작 제목 그리고 구성 인덱스 같음 계산값 타입 변환
            // 확인
            if (fromTitle && SceneManager.GetActiveScene().buildIndex == (int)SceneType.Title)
            {
                // 진행도 설정
                _title.SetProgress(Mathf.Clamp01(operation.progress / 0.9f));
            }
            // 빈 참조까지 대기
            yield return null;
        }

        // 시작 제목 확인
        if (fromTitle)
        {
            // 진행도 설정
            _title.SetProgress(1f);
            // 빈 참조까지 대기
            yield return null;
            // 오버레이 Started At에 로딩 오버레이 표시 설정
            overlayStartedAt = ShowLoadingOverlay();
        }

        // 디스크가 빨라도 별도 화면을 최소 시간만큼 표시한 뒤
        // 씬을 활성화한다.
        while (overlayStartedAt.HasValue
            // 시간도 검사
            && Time.realtimeSinceStartup - overlayStartedAt.Value < MIN_LOADING_SCREEN_SECONDS)
            // 빈 참조까지 대기
            yield return null;

        // operation allow 씬 Activation에
        // 참 설정
        operation.allowSceneActivation = true;
        // operation까지 대기
        yield return operation;
        // 인덱스 같음 씬 유형 로비 타입 변환 확인
        if (index == (int)SceneType.Lobby)
        {
            // 로비 준비
            UIManager.Instance.Window.PrepareLobby();
        }
        // 인덱스 같음 씬 유형 게임 타입 변환 확인
        if (index == (int)SceneType.Game)
        {
            // 전투
            BattleSession battle = FindBattleSession(SceneManager.GetActiveScene());
            // 전투 같음 빈 참조 확인
            if (battle == null)
            {
                // Log 오류
                Debug.LogError("전투 씬에 BattleSession이 연결되지 않았습니다.", this);
                // 씬 로딩 종료
                EndSceneLoading();
                // 비동기 로드 시작
                StartAsyncLoad(SceneType.Lobby);
                // 코루틴 종료
                yield break;
            }

            // work 인스턴스
            var work = new Stack<IEnumerator>();
            // work 밀기
            work.Push(battle.PrepareForEntry(this));
            // work 개수 초과 0 동안 반복
            while (work.Count > 0)
            {
                // 이동단위
                IEnumerator step = work.Peek();
                // 다음 여부
                bool hasNext;
                // 예외가 날 수 있는 처리 시작
                try
                {
                    // 보유 다음에 다음 이동 설정
                    hasNext = step.MoveNext();
                }
                // 발생한 예외 처리
                // 예외 예외
                catch (Exception exception)
                {
                    // Log 예외
                    Debug.LogException(exception, battle);
                    // 씬 로딩 종료
                    EndSceneLoading();
                    // 비동기 로드 시작
                    StartAsyncLoad(SceneType.Lobby);
                    // 코루틴 종료
                    yield break;
                }

                // 반대 보유 다음 확인
                if (!hasNext)
                {
                    // work 꺼내기
                    work.Pop();
                }
                // 앞선 조건과 다른 경우
                // nested 추출 값
                else if (step.Current is IEnumerator nested)
                {
                    // work 밀기
                    work.Push(nested);
                }
                // 앞선 조건과 다른 경우
                else
                {
                    // 이동단위 현재까지 대기
                    yield return step.Current;
                }
            }

            // 씬 로딩 종료
            EndSceneLoading();
            // 준비완료 전투 시작
            battle.StartPreparedBattle();
            // 코루틴 종료
            yield break;
        }
        // 빈 참조까지 대기
        yield return null;
        // 씬 로딩 종료
        EndSceneLoading();
    }

    /// <summary>
    /// 전투 세션 찾기
    /// </summary>
    /// <param name="scene">
    /// 씬
    /// </param>
    /// <returns>
    /// 전투 세션
    /// </returns>
    private static BattleSession FindBattleSession(Scene scene)
    {
        // 루트 순회 항목
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            // 전투 추출 값
            if (root.TryGetComponent(out BattleSession battle))
            {
                return battle;
            }
        }
        return null;
    }

    // 타이틀 진행 표시와 독립적으로 사용하는 씬 공통 로딩
    // 화면이다.
    /// <summary>
    /// 로딩 오버레이 표시
    /// </summary>
    /// <returns>
    /// 로딩 오버레이 표시 결과
    /// </returns>
    private float? ShowLoadingOverlay()
    {
        if (_loadingOverlay == null)
        {
            Debug.LogWarning("로딩 화면이 연결되지 않아 씬 전환을 바로 진행합니다.", this);
            return null;
        }

        _loadingOverlay.Show(GetComponent<SceneLoadingArtwork>());
        return Time.realtimeSinceStartup;
    }

    // 씬 로딩 종료
    private void EndSceneLoading()
    {
        if (_loadingOverlay != null)
            _loadingOverlay.gameObject.SetActive(false);
        _isLoading = false;
    }
}
