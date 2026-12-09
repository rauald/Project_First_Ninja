using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterWindow : MonoBehaviour, IWindowable
{
    // 캐릭터목록
    [Tooltip("캐릭터 ID별 초상화, 애니메이터 컨트롤러와 스킬 아이콘을 편집합니다.")]
    [SerializeField] private CharacterPresentation[] _characters;
    // detail
    [SerializeField] private CharacterDetailView _detail;
    // 캐릭터 인벤토리 표시
    [SerializeField] private CharacterInventoryView _inventory;
    // 캐릭터 Pop 위
    [SerializeField] private CharacterPopUp _characterPopUp;

    /// <summary>
    /// 표시 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 표시
    /// </returns>
    public CharacterPresentation GetPresentation(int id)
    {
        // 값 입력
        return System.Array.Find(_characters, value => value.CharacterId == id);
    }

    // 화면 초기화
    public void ResetUI()
    {
        UIManager.Instance.PopUp.Close();
        RefreshUI();
    }

    // 화면 갱신
    public void RefreshUI()
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // ID
        int id = characters.EquippedCharacterId;
        // 캐릭터 갱신
        // 슬롯 입력
        _detail.RefreshCharacter(GetPresentation(id), slot => _characterPopUp.ShowSkill(id, slot, false));
        _inventory.Refresh(_characters, this);

        CurrencyTopBar.Find(transform).Refresh(characters.GetAmount(0, 0), characters.GetAmount(0, 1));
    }

    /// <summary>
    /// 캐릭터 열기
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    public void OpenCharacter(int id)
    {
        _characterPopUp.ShowCharacter(id);
    }

    // 설정 열기
    public void OpenSettings()
    {
        UIManager.Instance.PopUp.Open(PopUpType.Settings);
    }
}
