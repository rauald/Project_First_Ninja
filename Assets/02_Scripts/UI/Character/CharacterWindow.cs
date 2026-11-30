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
    // 슬롯목록
    [SerializeField] private CharacterInventorySlot[] _slots;
    // 캐릭터 Pop 위
    [SerializeField] private CharacterPopUp _characterPopUp;
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;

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
        // 재화 Labels 연결
        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // ID
        int id = characters.EquippedCharacterId;
        // 캐릭터 갱신
        // 슬롯 입력
        _detail.RefreshCharacter(GetPresentation(id), slot => _characterPopUp.ShowSkill(id, slot, false));
        // 슬롯목록 같음 빈 참조 또는 Exists 배열 확인
        // 슬롯 입력
        if (_slots == null || System.Array.Exists(_slots, slot => slot == null))
        {
            // 슬롯목록에 Components 안쪽 자식목록 조회 설정
            _slots = transform.Find("Inventory").GetComponentsInChildren<CharacterInventorySlot>(true);
        }

        // 반복인덱스 미만 슬롯목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _slots.Length; i++)
        {
            // 데이터 여부
            bool hasData = i < _characters.Length;
            // 게임 객체 활성 상태 설정
            _slots[i].gameObject.SetActive(hasData);
            // 보유 데이터 확인
            if (hasData)
            {
                // 캐릭터 갱신
                _slots[i].RefreshCharacter(_characters[i], this);
            }
        }

        // 은자 문구에 재화 표시형식 표시형식변환 설정
        _silver.text = CurrencyFormatter.Format(characters.GetAmount(0, 0));
        // 금자 문구에 재화 표시형식 표시형식변환 설정
        _gold.text = CurrencyFormatter.Format(characters.GetAmount(0, 1));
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
