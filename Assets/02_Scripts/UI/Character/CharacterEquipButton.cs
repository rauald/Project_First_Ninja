using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterEquipButton : MonoBehaviour
{
    // 장착 요청 버튼
    [SerializeField] private Button _equip;

    /// <summary>
    /// 해금과 장착 상태에 맞게 버튼을 표시한다.
    /// </summary>
    /// <param name="characters">캐릭터 장착 정보</param>
    /// <param name="id">표시할 캐릭터 ID</param>
    public void Refresh(CharacterProgression characters, int id)
    {
        bool isEquipped = characters.EquippedCharacterId == id;
        _equip.interactable = characters.GetCharacter(id).IsAvailable && !isEquipped;
        _equip.GetComponentInChildren<TextMeshProUGUI>().text = isEquipped ? "장착 중" : "장착";
    }

    /// <summary>
    /// 선택한 캐릭터의 장착을 요청한다.
    /// </summary>
    /// <param name="id">장착할 캐릭터 ID</param>
    /// <returns>장착 처리 결과 문구</returns>
    public string Equip(int id)
    {
        GameManager.Instance.Characters.EquipCharacter(id, out string message);
        return message;
    }
}
