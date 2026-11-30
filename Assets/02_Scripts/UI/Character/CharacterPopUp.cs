using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterPopUp : MonoBehaviour
{
    // 창
    [SerializeField] private CharacterWindow _window;
    // info 패널
    [SerializeField] private GameObject _infoPanel;
    // detail
    [SerializeField] private CharacterDetailView _detail;
    // 장착
    [SerializeField] private Button _equip;
    // 성장 버튼목록
    [SerializeField] private Button[] _growthButtons;
    // 스킬 패널
    [SerializeField] private GameObject _skillPanel;
    // 스킬 제목
    [SerializeField] private TextMeshProUGUI _skillTitle;
    // 스킬 설명
    [SerializeField] private TextMeshProUGUI _skillDescription;
    // 스킬 아이콘
    [SerializeField] private Image _skillIcon;
    // 은자 아이콘 스프라이트
    [Tooltip("캐릭터 성장 확인 창에서 은자 비용을 표시하는 아이콘입니다.")]
    [SerializeField] private Sprite _silverIcon;
    // 금자 아이콘 스프라이트
    [Tooltip("캐릭터 성장 확인 창에서 금자 비용을 표시하는 아이콘입니다.")]
    [SerializeField] private Sprite _goldIcon;
    // fragment Icons 배열
    [Tooltip("캐릭터 성장 확인 창의 조각 아이콘입니다. 재료 상세 타입이 배열 인덱스입니다.")]
    [SerializeField] private Sprite[] _fragmentIcons;
    // stone Icons 배열
    [Tooltip("캐릭터 성장 확인 창의 강화석 아이콘입니다. 재료 상세 타입이 배열 인덱스입니다.")]
    [SerializeField] private Sprite[] _stoneIcons;

    // 캐릭터 ID
    private int _characterId;
    // Info 여부
    private bool _hasInfo;

    /// <summary>
    /// 캐릭터 표시
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    public void ShowCharacter(int id)
    {
        // 팝업 열기
        UIManager.Instance.PopUp.Open(PopUpType.Character);
        // 캐릭터 ID에 ID 설정
        _characterId = id;
        // 보유 Info에 참 설정
        _hasInfo = true;
        // info 패널 활성화
        _infoPanel.SetActive(true);
        // 스킬 패널 비활성화
        _skillPanel.SetActive(false);
        // Info 갱신
        RefreshInfo();
    }

    // Info 갱신
    private void RefreshInfo()
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 캐릭터 갱신
        // 슬롯 입력
        _detail.RefreshCharacter(_window.GetPresentation(_characterId), slot => ShowSkill(_characterId, slot, true));
        // 상태
        CharacterProgressData state = characters.GetCharacter(_characterId);
        // 장착 interactable에 상태 여부 사용가능
        // 그리고 캐릭터목록 장착된 캐릭터 ID 다름 캐릭터 ID
        // 설정
        _equip.interactable = state.IsAvailable && characters.EquippedCharacterId != _characterId;
        // 문구에 캐릭터목록 장착된 캐릭터 ID 같음 캐릭터
        // ID에 따라 값 선택 설정
        _equip.GetComponentInChildren<TextMeshProUGUI>().text = characters.EquippedCharacterId == _characterId ? "장착 중" : "장착";
        // 반복인덱스 미만 성장 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _growthButtons.Length; i++)
        {
            // 성장 버튼목록 항목 interactable에 성장 비용
            // 조회 설정
            _growthButtons[i].interactable = characters.GetGrowthCost(_characterId, (CharacterGrowthType)i, out _, out _);
        }
    }

    // 장착 캐릭터
    public void EquipCharacter()
    {
        // 메시지 추출 값
        GameManager.Instance.Characters.EquipCharacter(_characterId, out string message);
        _window.RefreshUI();
        RefreshInfo();
        ShowMessage(message);
    }

    /// <summary>
    /// 요청 성장
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    public void RequestGrowth(int type)
    {
        // 성장
        var growth = (CharacterGrowthType)type;
        // ID
        int id = _characterId;
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 반대 성장 비용 조회 확인
        // 비용 추출 값
        // 메시지 추출 값
        if (!characters.GetGrowthCost(id, growth, out List<CharacterMaterialData> cost, out string message))
        {
            // 메시지 표시
            ShowMessage(message);
            // 함수 실행 종료
            return;
        }

        // 이름
        string name = growth switch { CharacterGrowthType.Level => "레벨업", CharacterGrowthType.Star => "성급업", _ => "등급업" };
        // 재료목록
        // 아이템 입력
        var materials = cost.Select(item => (
            // 머티리얼 아이콘 조회 인수 전달
            GetMaterialIcon(item), characters.GetAmount(item.ItemType, item.DetailType), item.Amount, item.ItemType == 0)).ToArray();
        // 선택지 표시
        UIManager.Instance.PopUp.ShowChoice($"{name} 하시겠습니까?", () => ConfirmGrowth(id, growth), materials);
    }

    /// <summary>
    /// 머티리얼 아이콘 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 머티리얼 아이콘
    /// </returns>
    private Sprite GetMaterialIcon(CharacterMaterialData item)
    {
        return item.ItemType switch
        {
            0 => item.DetailType == 0 ? _silverIcon : _goldIcon,
            1 => _fragmentIcons[item.DetailType],
            _ => _stoneIcons[item.DetailType]
        };
    }

    /// <summary>
    /// 확인 성장
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="growth">
    /// 성장
    /// </param>
    private void ConfirmGrowth(int id, CharacterGrowthType growth)
    {
        // 메시지 추출 값
        GameManager.Instance.Characters.GrowCharacter(id, growth, out string message);
        _window.RefreshUI();
        RefreshInfo();
        ShowMessage(message);
    }

    /// <summary>
    /// 메시지 표시
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    private void ShowMessage(string message) => UIManager.Instance.PopUp.ShowNotice(message);

    /// <summary>
    /// 스킬 표시
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <param name="hasInfo">
    /// 정보 여부
    /// </param>
    public void ShowSkill(int id, int slot, bool hasInfo)
    {
        // 팝업 열기
        UIManager.Instance.PopUp.Open(PopUpType.Character);
        // 캐릭터 ID에 ID 설정
        _characterId = id;
        // 보유 Info에 보유 Info 설정
        _hasInfo = hasInfo;
        // info 패널 활성 상태 설정
        _infoPanel.SetActive(hasInfo);
        // 표시
        CharacterPresentation presentation = _window.GetPresentation(id);
        // 표
        CsvTable table = DataManager.Instance.GetTable(slot == 3 ? "BattleActiveSkillData" : "CharacterPassiveSkillData");
        // 캐릭터 표
        CsvTable characterTable = GameManager.Instance.Characters.Characters;
        // 행
        int row = slot == 3 ? 19 + characterTable.GetInt(id, 22) : characterTable.GetInt(id, 16 + slot * 2);
        // 스킬 제목 문구에 표 행 포함여부에 따라 값 선택 설정
        _skillTitle.text = table.Contains(row) ? table.GetString(row, 1) : presentation.SkillNames[slot];
        // 스킬 아이콘 스프라이트에 표시 스킬 Icons 항목
        // 설정
        _skillIcon.sprite = presentation.SkillIcons[slot];
        // 스킬 설명 문구에 표 행 포함여부에 따라 값 선택 설정
        _skillDescription.text = table.Contains(row)
            // 조건이 참일 때 사용할 값
            ? (slot == 3 ? BattleSkills.GetActiveDescription(row) : BattleSkills.GetCharacterPassiveDescription(row))
            // 조건이 거짓일 때 사용할 값
            : "스킬 정보가 아직 연결되지 않았습니다.";
        // 조건
        int condition = GameManager.Instance.Characters.Characters.GetInt(id, 17 + Mathf.Min(slot, 2) * 2);
        // 스킬 설명 문구에 식의 값 더하기 계산값에 따라 값
        // 선택 추가
        _skillDescription.text += $"\n\n개방 조건: 캐릭터 해금 · {condition}성\n" +
            // 스킬 해금 여부에 따라 값 선택 계산
            (CharacterDetailView.IsSkillUnlocked(id, slot) ? "개방됨" : "잠금 상태");
        // 스킬 패널 활성화
        _skillPanel.SetActive(true);
    }

    // 스킬 닫기
    public void CloseSkill()
    {
        _skillPanel.SetActive(false);
        if (!_hasInfo)
        {
            Close();
        }
    }

    // 캐릭터 Pop 위 닫기
    public void Close()
    {
        UIManager.Instance.PopUp.Close();
    }
}
