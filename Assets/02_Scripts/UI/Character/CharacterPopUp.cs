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

    // 캐릭터 성장 버튼과 확인 요청
    [SerializeField] private CharacterGrowthControls _growth;
    // 스킬 표시 팝업
    [SerializeField] private CharacterSkillView _skill;
    // 캐릭터 장착 버튼
    [SerializeField] private CharacterEquipButton _equipButton;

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
        // 선택한 캐릭터 ID를 저장한다.
        _characterId = id;
        // 보유 Info에 참 설정
        _hasInfo = true;
        // info 패널 활성화
        _infoPanel.SetActive(true);
        // 스킬 패널 비활성화
        _skill.Hide();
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
        _equipButton.Refresh(characters, _characterId);
        _growth.Refresh(characters, _characterId);
    }

    // 선택한 캐릭터를 장착하고 갱신한다.
    public void EquipCharacter()
    {
        string message = _equipButton.Equip(_characterId);
        RefreshAfterChange();
        ShowMessage(message);
    }

    // 캐릭터 화면과 팝업을 함께 갱신한다.
    private void RefreshAfterChange()
    {
        _window.RefreshUI();
        RefreshInfo();
    }

    /// <summary>
    /// 선택 중인 캐릭터의 성장을 요청한다.
    /// </summary>
    /// <param name="type">성장 종류</param>
    public void RequestGrowth(int type) => _growth.RequestGrowth(_characterId, type, RefreshAfterChange);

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
        // 선택한 캐릭터 ID를 저장한다.
        _characterId = id;
        // 보유 Info에 보유 Info 설정
        _hasInfo = hasInfo;
        // info 패널 활성 상태 설정
        _infoPanel.SetActive(hasInfo);
        _skill.Show(id, slot, _window.GetPresentation(id));
    }

    // 스킬 닫기
    public void CloseSkill()
    {
        _skill.Hide();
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
