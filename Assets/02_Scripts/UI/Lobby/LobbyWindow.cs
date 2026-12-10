using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyWindow : MonoBehaviour, IWindowable
{
    // 공격 간격
    private const float ATTACK_INTERVAL = 5f;
    // 공격 전환신호
    private static readonly int ATTACK_TRIGGER = Animator.StringToHash("Attack");

    // 캐릭터 애니메이터
    [SerializeField] private Animator _characterAnimator;
    // 캐릭터 창
    [SerializeField] private CharacterWindow _characterWindow;
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
#if UNITY_EDITOR
    // 테스트 메뉴 버튼
    [SerializeField] private Button _testMenuButton;
    // 테스트 메뉴 패널
    [SerializeField] private GameObject _testMenuPanel;
    // 테스트 모드 버튼
    [SerializeField] private Button _testModeButton;
    // 테스트 모드 문구
    [SerializeField] private TextMeshProUGUI _testModeLabel;
    // 테스트 은자 버튼
    [SerializeField] private Button _testSilverButton;
    // 테스트 금자 버튼
    [SerializeField] private Button _testGoldButton;
    // 테스트 재료목록 버튼
    [SerializeField] private Button _testMaterialsButton;
    // 테스트 초기화 버튼
    [SerializeField] private Button _testResetButton;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // 테스트 메뉴 버튼 같음 빈 참조 확인
        if (_testMenuButton == null)
        {
            // 함수 실행 종료
            return;
        }

        // 리스너 추가
        _testMenuButton.onClick.AddListener(() => _testMenuPanel.SetActive(!_testMenuPanel.activeSelf));
        // 리스너 추가
        _testModeButton.onClick.AddListener(ToggleTestMode);
        // 리스너 추가
        _testSilverButton.onClick.AddListener(AddTestSilver);
        // 리스너 추가
        _testGoldButton.onClick.AddListener(AddTestGold);
        // 리스너 추가
        _testMaterialsButton.onClick.AddListener(AddTestMaterials);
        // 리스너 추가
        _testResetButton.onClick.AddListener(RequestAccountReset);
        // 게임 객체 활성화
        _testMenuButton.gameObject.SetActive(true);
    }

    // 로비 창 비활성화 처리
    private void OnDisable()
    {
        if (_testMenuPanel != null)
        {
            _testMenuPanel.SetActive(false);
        }
    }

    // 테스트 모드 전환
    private void ToggleTestMode()
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        characters.SetTestMode(!characters.IsTestModeEnabled);
        ResetUI();
    }

    /// <summary>
    /// 테스트 메뉴 갱신
    /// </summary>
    /// <param name="isEnabled">
    /// 활성화 여부
    /// </param>
    private void RefreshTestMenu(bool isEnabled)
    {
        // 테스트 모드 문구 같음 빈 참조 확인
        if (_testModeLabel == null)
        {
            // 함수 실행 종료
            return;
        }

        // 테스트 모드 문구 문구에 여부 활성화에 따라 값 선택
        // 설정
        _testModeLabel.text = isEnabled ? "테스트 모드 ON" : "테스트 모드 OFF";
        // 테스트 은자 버튼 interactable에 여부 활성화
        // 설정
        _testSilverButton.interactable = isEnabled;
        // 테스트 금자 버튼 interactable에 여부 활성화
        // 설정
        _testGoldButton.interactable = isEnabled;
        // 테스트 재료목록 버튼 interactable에 여부
        // 활성화 설정
        _testMaterialsButton.interactable = isEnabled;
    }

    // 테스트 은자 추가
    private void AddTestSilver()
    {
        ReportTestReward(LobbyTestRewards.AddCurrency(GameManager.Instance.Save, 0));
    }

    // 테스트 금자 추가
    private void AddTestGold()
    {
        ReportTestReward(LobbyTestRewards.AddCurrency(GameManager.Instance.Save, 1));
    }

    // 테스트 재료목록 추가
    private void AddTestMaterials()
    {
        ReportTestReward(LobbyTestRewards.AddMaterials(GameManager.Instance.Save, DataManager.Instance.GetTable));
    }

    /// <summary>
    /// Report 테스트 보상
    /// </summary>
    /// <param name="isSaved">
    /// 저장된 여부
    /// </param>
    private void ReportTestReward(bool isSaved)
    {
        if (isSaved)
        {
            RefreshCurrencyLabels(GameManager.Instance.Characters);
            return;
        }

        UIManager.Instance.PopUp.ShowNotice("테스트 지급에 실패했습니다.");
    }

    // 요청 Account 초기화
    private void RequestAccountReset()
    {
        UIManager.Instance.PopUp.ShowChoice("저장 정보를 모두 지우고 다시 시작할까요?", ResetAccount);
    }

    // Account 초기화
    private void ResetAccount()
    {
        if (!GameManager.Instance.TryResetAccountForTesting())
        {
            UIManager.Instance.PopUp.ShowNotice("저장하지 못했습니다. 다시 시도해 주세요.");
        }
    }
#endif

    // 공격 Timer
    private float _attackTimer;

    // 로비 창 활성화 처리
    private void OnEnable()
    {
        _attackTimer = 0f;
        _characterAnimator.Rebind();
        _characterAnimator.speed = 1.5f;
        _characterAnimator.Update(0f);
    }

    // 로비 창 매 프레임 갱신
    private void Update()
    {
        _attackTimer += Time.unscaledDeltaTime;
        if (_attackTimer < ATTACK_INTERVAL)
        {
            return;
        }

        _attackTimer %= ATTACK_INTERVAL;
        _characterAnimator.SetTrigger(ATTACK_TRIGGER);
    }

    // 화면 초기화
    public void ResetUI()
    {
        // 재화 Labels 연결
        BindCurrencyLabels(transform, ref _silver, ref _gold);
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 표시 적용
        CharacterDetailView.ApplyPresentation(_characterAnimator,
            // 표시 조회 인수 전달
            _characterWindow.GetPresentation(characters.EquippedCharacterId));
        // 재화 Labels 갱신
        RefreshCurrencyLabels(characters);
#if UNITY_EDITOR
        // 테스트 메뉴 갱신
        RefreshTestMenu(characters.IsTestModeEnabled);
#endif
    }

    /// <summary>
    /// 재화 문구목록 갱신
    /// </summary>
    /// <param name="characters">
    /// 캐릭터목록
    /// </param>
    private void RefreshCurrencyLabels(CharacterProgression characters)
    {
        _silver.text = CurrencyFormatter.Format(characters.GetAmount(0, 0));
        _gold.text = CurrencyFormatter.Format(characters.GetAmount(0, 1));
    }

    /// <summary>
    /// 재화 문구목록 연결
    /// </summary>
    /// <param name="window">
    /// 창 트랜스폼
    /// </param>
    /// <param name="silver">
    /// 은자
    /// </param>
    /// <param name="gold">
    /// 금자
    /// </param>
    internal static void BindCurrencyLabels(Transform window, ref TextMeshProUGUI silver, ref TextMeshProUGUI gold)
    {
        // 은자 다름 빈 참조 그리고 금자 다름 빈 참조 확인
        if (silver != null && gold != null)
        {
            // 함수 실행 종료
            return;
        }

        // 위 막대 트랜스폼
        Transform topBar = window.Find("TopBar");
        // 문구 순회 항목
        foreach (TextMeshProUGUI label in topBar.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            // 문구 이름 같음 문자열 확인
            if (label.name == "EunjaAmount")
            {
                // 은자에 문구 설정
                silver = label;
            }
            // 앞선 조건과 다른 경우
            else if (label.name == "GeumjaAmount")
            {
                // 금자에 문구 설정
                gold = label;
            }
        }
    }

    // 스테이지 Select 열기
    public void OpenStageSelect()
    {
        UIManager.Instance.Window.Open(WindowType.StageSelect);
    }

    public void OpenDungeon()
    {
        UIManager.Instance.Window.Open(WindowType.Dungeon);
    }

    // 설정 Pop 위 열기
    public void OpenSettingsPopUp()
    {
        UIManager.Instance.PopUp.Open(PopUpType.Settings);
    }
}
