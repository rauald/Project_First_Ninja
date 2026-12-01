using UnityEngine;

public sealed class EquipmentEquipButton : MonoBehaviour
{
    /// <summary>
    /// 장비의 장착 또는 해제를 저장한다.
    /// </summary>
    /// <param name="item">선택한 장비</param>
    /// <param name="message">실패 시 표시할 문구</param>
    /// <returns>저장 성공 여부</returns>
    public bool TryToggle(EquipmentInstanceData item, out string message)
    {
        // 현재 인벤토리 서비스
        EquipmentInventory inventory = GameManager.Instance.Equipment;
        // 이미 장착한 장비는 해제 대상이다.
        bool isUnequipping = item.IsEquipped;
        // 새 장착 상태를 저장한다.
        bool saved = isUnequipping ? inventory.TryUnequip(item) : inventory.TryEquip(item);
        // 실패한 경우 해당 동작을 안내한다.
        message = saved ? string.Empty : isUnequipping ? "해제 상태를 저장할 수 없습니다." : "장착 상태를 저장할 수 없습니다.";
        // 저장 결과를 호출부에 알린다.
        return saved;
    }
}
