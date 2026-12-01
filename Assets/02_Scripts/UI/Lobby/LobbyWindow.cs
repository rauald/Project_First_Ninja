using UnityEngine;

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

    // 공용 상단바에서 설정을 연다.
    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
