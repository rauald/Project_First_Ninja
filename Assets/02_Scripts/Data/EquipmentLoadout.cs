using System;
using System.Collections.Generic;

internal sealed class EquipmentLoadout
{
    // 아이템목록
    private readonly List<EquipmentInstanceData> _items;
    // 조회 슬롯 콜백
    private readonly Func<EquipmentInstanceData, EquipmentSlotType> _getSlot;
    // 조회 장착된 콜백
    private readonly Func<EquipmentSlotType, EquipmentInstanceData> _getEquipped;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 장비 장착정보 초기화
    /// </summary>
    /// <param name="items">
    /// 아이템목록
    /// </param>
    /// <param name="getSlot">
    /// 조회 슬롯 콜백
    /// </param>
    /// <param name="getEquipped">
    /// 조회 장착된 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public EquipmentLoadout(List<EquipmentInstanceData> items, Func<EquipmentInstanceData, EquipmentSlotType> getSlot,
        Func<EquipmentSlotType, EquipmentInstanceData> getEquipped, Func<bool> save)
    {
        _items = items;
        _getSlot = getSlot;
        _getEquipped = getEquipped;
        _save = save;
    }

    /// <summary>
    /// 장착 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 장착 성공 여부
    /// </returns>
    public bool TryEquip(EquipmentInstanceData item)
    {
        // 슬롯
        EquipmentSlotType slot = _getSlot(item);
        // 슬롯 같음 장비 슬롯 유형 없음 또는 반대 아이템목록
        // 아이템 포함여부 확인
        if (slot == EquipmentSlotType.None || !_items.Contains(item))
        {
            // 거짓 반환
            return false;
        }

        // 이전
        EquipmentInstanceData previous = _getEquipped(slot);
        // 이전 같음 아이템 확인
        if (previous == item)
        {
            // 참 반환
            return true;
        }

        // 이전 다름 빈 참조 확인
        if (previous != null)
        {
            // 이전 여부 장착된에 거짓 설정
            previous.IsEquipped = false;
        }

        // 아이템 여부 장착된에 참 설정
        item.IsEquipped = true;
        // 저장 확인
        if (_save())
        {
            // 참 반환
            return true;
        }

        // 아이템 여부 장착된에 거짓 설정
        item.IsEquipped = false;
        // 이전 다름 빈 참조 확인
        if (previous != null)
        {
            // 이전 여부 장착된에 참 설정
            previous.IsEquipped = true;
        }

        // 거짓 반환
        return false;
    }

    /// <summary>
    /// Unequip 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// Unequip 성공 여부
    /// </returns>
    public bool TryUnequip(EquipmentInstanceData item)
    {
        // 계산값 같음 계산값 또는 반대 계산값 또는 반대
        // 아이템목록 아이템 포함여부 확인
        if (item == null || !item.IsEquipped || !_items.Contains(item))
        {
            // 거짓 반환
            return false;
        }

        // 아이템 여부 장착된에 거짓 설정
        item.IsEquipped = false;
        // 저장 확인
        if (_save())
        {
            // 참 반환
            return true;
        }

        // 아이템 여부 장착된에 참 설정
        item.IsEquipped = true;
        // 거짓 반환
        return false;
    }
}
