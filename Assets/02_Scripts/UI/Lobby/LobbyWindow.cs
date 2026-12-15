using UnityEngine;
using TMPro;

public sealed class LobbyWindow : MonoBehaviour, IWindowable
{
    // 장착 캐릭터를 표시하는 컴포넌트
    [SerializeField] private LobbyCharacterDisplay _characterDisplay;
#if UNITY_EDITOR
    // 에디터 테스트 메뉴
    [SerializeField] private LobbyTestMenu _testMenu;
#endif

    // 기존 팝업을 닫고 로비를 갱신한다.
    public void ResetUI()
    {
        // 열려 있는 팝업을 닫는다.
        UIManager.Instance.PopUp.Close();
        // 장착 및 재화 정보를 읽는다.
        CharacterProgression characters = GameManager.Instance.Characters;
        // 현재 장착 캐릭터를 표시한다.
        _characterDisplay.Refresh(characters);
        // 보유 은자와 금자를 표시한다.
        RefreshCurrency();
#if UNITY_EDITOR
        // 에디터에서만 테스트 버튼을 켠다.
        _testMenu.gameObject.SetActive(true);
        // 에디터 버튼 상태를 맞춘다.
        _testMenu.RefreshTestMenu(characters.IsTestModeEnabled);
#endif
    }

    // 로비 상단바의 보유 재화를 갱신한다.
    internal void RefreshCurrency()
    {
        CharacterProgression characters = GameManager.Instance.Characters;
        CurrencyTopBar.Find(transform).Refresh(characters.GetAmount(0, 0), characters.GetAmount(0, 1));
    }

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


    // 공용 상단바에서 설정을 연다.
    public void OpenDungeon() => UIManager.Instance.Window.Open(WindowType.Dungeon);

    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
