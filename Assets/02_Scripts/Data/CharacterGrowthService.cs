using System;
using System.Collections.Generic;

internal sealed class CharacterGrowthService
{
    // 데이터
    private readonly SaveLoadData _data;
    // 비용 표
    private readonly CharacterGrowthCostTable _costTable;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 캐릭터 성장 서비스 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="costTable">
    /// 비용 표
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public CharacterGrowthService(SaveLoadData data, CharacterGrowthCostTable costTable, Func<bool> save)
    {
        _data = data;
        _costTable = costTable;
        _save = save;
    }

    /// <summary>
    /// 수량 조회
    /// </summary>
    /// <param name="itemType">
    /// 아이템 유형
    /// </param>
    /// <param name="detailType">
    /// 상세 유형
    /// </param>
    /// <returns>
    /// 수량
    /// </returns>
    public long GetAmount(int itemType, int detailType)
    {
        return FindMaterial(itemType, detailType)?.Amount ?? 0;
    }

    /// <summary>
    /// Grow 캐릭터
    /// </summary>
    /// <param name="characters">
    /// 캐릭터목록
    /// </param>
    /// <param name="state">
    /// 상태
    /// </param>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// Grow 캐릭터 여부
    /// </returns>
    public bool GrowCharacter(CsvTable characters, CharacterProgressData state, CharacterGrowthType type, out string message)
    {
        // 반대 성장 비용 조회 확인
        // 비용 추출 값
        if (!_costTable.GetGrowthCost(characters, state, type, out List<CharacterMaterialData> cost, out message))
        {
            // 거짓 반환
            return false;
        }

        // 아이템 순회 항목
        foreach (CharacterMaterialData item in cost)
        {
            // 수량 조회 미만 아이템 수량 확인
            if (GetAmount(item.ItemType, item.DetailType) < item.Amount)
            {
                // 메시지에 아이템 아이템 유형 같음 0에 따라 값 선택
                // 설정
                message = item.ItemType == 0 ? "재화가 부족합니다." : "재료가 부족합니다.";
                // 거짓 반환
                return false;
            }
        }

        // 이전 레벨
        int previousLevel = state.Level;
        // 이전 성급
        int previousStars = state.Stars;
        // 이전 순위
        int previousRank = state.Rank;
        // 아이템 순회 항목
        foreach (CharacterMaterialData item in cost)
        {
            // 수량에서 아이템 수량 차감
            FindMaterial(item.ItemType, item.DetailType).Amount -= item.Amount;
        }

        // 유형 분기
        switch (type)
        {
            // 캐릭터 성장 유형 레벨인 경우
            case CharacterGrowthType.Level: state.Level++; break;
            // 캐릭터 성장 유형 성급인 경우
            case CharacterGrowthType.Star: state.Stars++; break;
            // 캐릭터 성장 유형 순위인 경우
            case CharacterGrowthType.Rank: state.Rank++; break;
        }

        // 반대 저장 확인
        if (!_save())
        {
            // 상태 레벨에 이전 레벨 설정
            state.Level = previousLevel;
            // 상태 성급에 이전 성급 설정
            state.Stars = previousStars;
            // 상태 순위에 이전 순위 설정
            state.Rank = previousRank;
            // 아이템 순회 항목
            foreach (CharacterMaterialData item in cost)
            {
                // 수량에 아이템 수량 추가
                FindMaterial(item.ItemType, item.DetailType).Amount += item.Amount;
            }

            // 메시지에 문자열 설정
            message = "저장하지 못했습니다. 변경을 취소했습니다.";
            // 거짓 반환
            return false;
        }

        // 메시지에 문자열 설정
        message = "성장했습니다.";
        // 참 반환
        return true;
    }

    /// <summary>
    /// 머티리얼 찾기
    /// </summary>
    /// <param name="itemType">
    /// 아이템 유형
    /// </param>
    /// <param name="detailType">
    /// 상세 유형
    /// </param>
    /// <returns>
    /// 머티리얼
    /// </returns>
    private CharacterMaterialData FindMaterial(int itemType, int detailType)
    {
        // 값 입력
        return _data.CharacterMaterials.Find(value => value.ItemType == itemType && value.DetailType == detailType);
    }
}
