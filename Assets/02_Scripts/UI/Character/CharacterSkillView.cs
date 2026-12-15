using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterSkillView : MonoBehaviour
{
    // 스킬 패널
    [SerializeField] private GameObject _skillPanel;
    // 스킬 제목
    [SerializeField] private TextMeshProUGUI _skillTitle;
    // 스킬 설명
    [SerializeField] private TextMeshProUGUI _skillDescription;
    // 스킬 아이콘
    [SerializeField] private Image _skillIcon;



    /// <summary>
    /// 스킬 설명과 개방 조건을 표시한다.
    /// </summary>
    /// <param name="id">캐릭터 ID</param>
    /// <param name="slot">스킬 슬롯 번호</param>
    /// <param name="presentation">캐릭터 표시 자료</param>
    public void Show(int id, int slot, CharacterPresentation presentation)
    {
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

    // 스킬 설명 팝업을 숨긴다.
    public void Hide() => _skillPanel.SetActive(false);
}
