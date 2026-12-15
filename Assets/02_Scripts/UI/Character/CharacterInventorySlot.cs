using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterInventorySlot : MonoBehaviour
{
    // 초상화
    [SerializeField] private Image _portrait;
    // 문구
    [SerializeField] private TextMeshProUGUI _label;
    // 레벨
    [SerializeField] private CharacterLevelView _level;
    // 잠금
    [SerializeField] private GameObject _lock;
    // 장착된
    [SerializeField] private GameObject _equipped;
    [SerializeField] private Button _button;
    private CharacterWindow _window;
    private int _characterId;

    public void OpenCharacter()
    {
        if (_button.interactable)
        {
            _window?.OpenCharacter(_characterId);
        }
    }

    /// <summary>
    /// 캐릭터 갱신
    /// </summary>
    /// <param name="presentation">
    /// 표시
    /// </param>
    /// <param name="window">
    /// 창
    /// </param>
    public void RefreshCharacter(CharacterPresentation presentation, CharacterWindow window)
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // ID
        int id = presentation.CharacterId;
        // 상태
        CharacterProgressData state = characters.GetCharacter(id);
        // 초상화 스프라이트에 표시 초상화 설정
        _portrait.sprite = presentation.Portrait;
        // 초상화 색상에 상태 여부 사용가능에 따라 값 선택 설정
        _portrait.color = state.IsAvailable ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
        // 문구 문구에 캐릭터목록 문자열 열 조회 더하기 계산값에
        // 따라 값 선택 설정
        _label.text = characters.Characters.GetString(id, 0) + (state.IsAvailable ? "" : "\n미해금");
        // 게임 객체 활성 상태 설정
        _level.gameObject.SetActive(state.IsAvailable);
        // 상태 여부 사용가능 확인
        if (state.IsAvailable)
        {
            // 레벨 설정
            _level.SetLevel(state.Level);
        }
        // 잠금 활성 상태 설정
        _lock.SetActive(!state.IsAvailable);
        // 장착된 활성 상태 설정
        _equipped.SetActive(characters.EquippedCharacterId == id);
        _window = window;
        _characterId = id;
    }
}
