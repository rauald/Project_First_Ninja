#if UNITY_EDITOR
using System;
using System.Collections.Generic;

internal static class LobbyTestRewards
{
    // 보상 수량
    private const int REWARD_AMOUNT = 1_000;

    /// <summary>
    /// 재화 추가
    /// </summary>
    /// <param name="save">
    /// 저장
    /// </param>
    /// <param name="currency">
    /// 재화
    /// </param>
    /// <returns>
    /// 재화 추가 여부
    /// </returns>
    public static bool AddCurrency(SaveLoadManager save, int currency)
    {
        return AddRewards(save, new[] { (Type: 0, Detail: currency) });
    }

    /// <summary>
    /// 재료목록 추가
    /// </summary>
    /// <param name="save">
    /// 저장
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <returns>
    /// 재료목록 추가 여부
    /// </returns>
    public static bool AddMaterials(SaveLoadManager save, Func<string, CsvTable> getTable)
    {
        // 재료목록
        var materials = new HashSet<(int Type, int Detail)>();
        // 재료목록 수집
        CollectMaterials(materials, getTable("CharacterLevelUpMaterialsData"), 0);
        // 재료목록 수집
        CollectMaterials(materials, getTable("CharacterStarUpMaterialsData"), 1);
        // 재료목록 수집
        CollectMaterials(materials, getTable("CharacterStarUpMaterialsData"), 4);
        // 재료목록 수집
        CollectMaterials(materials, getTable("CharacterRankUpMaterialsData"), 1);
        // 재료목록 수집
        CollectMaterials(materials, getTable("EquipLevelUpMaterials"), 3);
        // 재료목록 수집
        CollectMaterials(materials, getTable("EquipLevelUpMaterials"), 6);
        // 보상목록 추가 반환
        return AddRewards(save, materials);
    }

    /// <summary>
    /// 재료목록 수집
    /// </summary>
    /// <param name="materials">
    /// 재료목록
    /// </param>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="firstField">
    /// 첫 열
    /// </param>
    private static void CollectMaterials(HashSet<(int Type, int Detail)> materials, CsvTable table, int firstField)
    {
        // 행 순회 항목
        foreach (int row in table.GetIds())
        {
            // 유형
            int type = table.GetInt(row, firstField);
            if (type is 1 or 2 && table.GetInt(row, firstField + 2) > 0)
            {
                materials.Add((type, table.GetInt(row, firstField + 1)));
            }
        }
    }

    /// <summary>
    /// 보상목록 추가
    /// </summary>
    /// <param name="save">
    /// 저장
    /// </param>
    /// <param name="rewards">
    /// 보상목록
    /// </param>
    /// <returns>
    /// 보상목록 추가 여부
    /// </returns>
    private static bool AddRewards(SaveLoadManager save, IEnumerable<(int Type, int Detail)> rewards)
    {
        // 인벤토리
        var inventory = save.CurData.CharacterMaterials;
        // updates 인스턴스
        var updates = new List<(CharacterMaterialData Material, bool IsNew)>();
        // var 처리
        // 유형 추출 값
        // detail 추출 값
        foreach (var (type, detail) in rewards)
        {
            // 머티리얼
            // 아이템 입력
            CharacterMaterialData material = inventory.Find(item => item.ItemType == type && item.DetailType == detail);
            // 머티리얼 존재 시 식의 값 초과 최대 값 빼기 보상
            // 수량 확인
            if (material?.Amount > long.MaxValue - REWARD_AMOUNT)
            {
                // 거짓 반환
                return false;
            }

            // updates 여러 값을 묶음 추가
            updates.Add((material ?? new CharacterMaterialData { ItemType = type, DetailType = detail }, material == null));
        }

        // 갱신 순회 항목
        foreach (var update in updates)
        {
            // 머티리얼 수량에 보상 수량 추가
            update.Material.Amount += REWARD_AMOUNT;
            // 갱신 여부 New 확인
            if (update.IsNew)
            {
                // 인벤토리 갱신 머티리얼 추가
                inventory.Add(update.Material);
            }
        }
        // 데이터 저장 확인
        if (save.SaveData())
        {
            // 참 반환
            return true;
        }

        // 갱신 순회 항목
        foreach (var update in updates)
        {
            // 머티리얼 수량에서 보상 수량 차감
            update.Material.Amount -= REWARD_AMOUNT;
            // 갱신 여부 New 확인
            if (update.IsNew)
            {
                // 인벤토리 갱신 머티리얼 제거
                inventory.Remove(update.Material);
            }
        }
        // 거짓 반환
        return false;
    }
}
#endif
