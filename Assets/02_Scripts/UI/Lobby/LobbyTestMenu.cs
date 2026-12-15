using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyTestMenu : MonoBehaviour
{
#if UNITY_EDITOR
    // 로비 화면 갱신 진입점
    [SerializeField] private LobbyWindow _lobby;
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

    public void ToggleTestMenu() => _testMenuPanel.SetActive(!_testMenuPanel.activeSelf);

    // 로비 창 비활성화 처리
    private void OnDisable()
    {
        if (_testMenuPanel != null)
        {
            _testMenuPanel.SetActive(false);
        }
    }

    // 테스트 모드 전환
    public void ToggleTestMode()
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        characters.SetTestMode(!characters.IsTestModeEnabled);
        _lobby.ResetUI();
    }

    /// <summary>
    /// 테스트 메뉴 갱신
    /// </summary>
    /// <param name="isEnabled">
    /// 활성화 여부
    /// </param>
    public void RefreshTestMenu(bool isEnabled)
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
    public void AddTestSilver()
    {
        ReportTestReward(LobbyTestRewards.AddCurrency(GameManager.Instance.Save, 0));
    }

    // 테스트 금자 추가
    public void AddTestGold()
    {
        ReportTestReward(LobbyTestRewards.AddCurrency(GameManager.Instance.Save, 1));
    }

    // 테스트 재료목록 추가
    public void AddTestMaterials()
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
            _lobby.RefreshCurrency();
            return;
        }

        UIManager.Instance.PopUp.ShowNotice("테스트 지급에 실패했습니다.");
    }

    // 요청 Account 초기화
    public void RequestAccountReset()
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
}
