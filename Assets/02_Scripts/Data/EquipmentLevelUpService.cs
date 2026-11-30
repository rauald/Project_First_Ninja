using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class EquipmentLevelUpService
{
    // 아이템목록
    private readonly List<EquipmentInstanceData> _items;
    // 데이터
    private readonly SaveLoadData _data;
    // definitions
    private readonly CsvTable _definitions;
    // 조회 표 콜백
    private readonly Func<string, CsvTable> _getTable;
    // 조회 슬롯 콜백
    private readonly Func<EquipmentInstanceData, EquipmentSlotType> _getSlot;
    // 조회 레벨 콜백
    private readonly Func<EquipmentInstanceData, int> _getLevel;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 장비 레벨 위 서비스 초기화
    /// </summary>
    /// <param name="items">
    /// 아이템목록
    /// </param>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <param name="getSlot">
    /// 조회 슬롯 콜백
    /// </param>
    /// <param name="getLevel">
    /// 조회 레벨 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public EquipmentLevelUpService(List<EquipmentInstanceData> items, SaveLoadData data, CsvTable definitions,
        Func<string, CsvTable> getTable, Func<EquipmentInstanceData, EquipmentSlotType> getSlot,
        Func<EquipmentInstanceData, int> getLevel, Func<bool> save)
    {
        // 아이템목록에 아이템목록 설정
        _items = items;
        // 데이터에 데이터 설정
        _data = data;
        // definitions에 definitions 설정
        _definitions = definitions;
        // 조회 표에 조회 표 설정
        _getTable = getTable;
        // 조회 슬롯에 조회 슬롯 설정
        _getSlot = getSlot;
        // 조회 레벨에 조회 레벨 설정
        _getLevel = getLevel;
        // 저장에 저장 설정
        _save = save;
    }

    /// <summary>
    /// 레벨 위 비용 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="cost">
    /// 비용 배열 출력
    /// </param>
    /// <returns>
    /// 레벨 위 비용 조회 여부
    /// </returns>
    public bool GetLevelUpCost(EquipmentInstanceData item, out CharacterMaterialData[] cost)
    {
        // 비용에 빈값 배열 설정
        cost = Array.Empty<CharacterMaterialData>();
        // 슬롯 조회 같음 장비 슬롯 유형 없음 또는 반대
        // 아이템목록 아이템 포함여부 확인
        if (_getSlot(item) == EquipmentSlotType.None || !_items.Contains(item))
        {
            // 거짓 반환
            return false;
        }

        // 레벨
        int level = _getLevel(item);
        // birth 순위
        int birthRank = _definitions.GetInt(item.DefinitionId, 2);
        // 표
        CsvTable table = _getTable("EquipLevelUpMaterials");
        // 행 순회 항목
        foreach (int row in table.GetIds())
        {
            // 계산값 같음 계산값 그리고 계산값 이상 계산값 그리고
            // 레벨 이하 표 정수 열 조회 확인
            if (table.GetInt(row, 0) == birthRank && level >= table.GetInt(row, 1) && level <= table.GetInt(row, 2))
            {
                // 비용에 배열 생성 설정
                cost = new[] { ReadCost(table, row, 3), ReadCost(table, row, 6) };
                // 참 반환
                return true;
            }
        }

        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 비용 읽기
    /// </summary>
    /// <param name="table">
    /// 표
    /// </param>
    /// <param name="row">
    /// 행
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <returns>
    /// 비용 읽기 결과
    /// </returns>
    private static CharacterMaterialData ReadCost(CsvTable table, int row, int field)
    {
        return new CharacterMaterialData
        {
            ItemType = table.GetInt(row, field),
            DetailType = table.GetInt(row, field + 1),
            Amount = table.GetInt(row, field + 2)
        };
    }

    /// <summary>
    /// 레벨 위 시도
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 레벨 위 성공 여부
    /// </returns>
    public bool TryLevelUp(EquipmentInstanceData item, out string message)
    {
        // 반대 레벨 위 비용 조회 확인
        // 비용목록 추출 값
        if (!GetLevelUpCost(item, out CharacterMaterialData[] costs))
        {
            // 메시지에 문자열 설정
            message = "더 이상 레벨업할 수 없습니다.";
            // 거짓 반환
            return false;
        }

        // payments 인스턴스
        var payments = new List<(CharacterMaterialData Balance, long Amount)>();
        // 비용 순회 항목
        // 값 입력
        // 값 입력
        foreach (var cost in costs.Where(value => value.Amount > 0).GroupBy(value => (value.ItemType, value.DetailType)))
        {
            // 수량
            // 값 입력
            long amount = cost.Sum(value => value.Amount);
            // balance
            // 값 입력
            CharacterMaterialData balance = _data.CharacterMaterials.Find(value =>
                // 값 계산
                value.ItemType == cost.Key.ItemType && value.DetailType == cost.Key.DetailType);
            // balance 같음 빈 참조 또는 balance 수량
            // 미만 수량 확인
            if (balance == null || balance.Amount < amount)
            {
                // 메시지에 문자열 설정
                message = "레벨업 재료가 부족합니다.";
                // 거짓 반환
                return false;
            }

            // payments 여러 값을 묶음 추가
            payments.Add((balance, amount));
        }

        // 이전 레벨
        int previousLevel = item.Level;
        // 아이템 레벨에 레벨 조회 더하기 1 설정
        item.Level = _getLevel(item) + 1;
        // payment 순회 항목
        foreach (var payment in payments)
        {
            // Balance 수량에서 payment 수량 차감
            payment.Balance.Amount -= payment.Amount;
        }
        // 저장 확인
        if (_save())
        {
            // 메시지에 문자열 설정
            message = "레벨업했습니다.";
            // 참 반환
            return true;
        }

        // 아이템 레벨에 이전 레벨 설정
        item.Level = previousLevel;
        // payment 순회 항목
        foreach (var payment in payments)
        {
            // Balance 수량에 payment 수량 추가
            payment.Balance.Amount += payment.Amount;
        }
        // 메시지에 문자열 설정
        message = "저장하지 못했습니다. 다시 시도해 주세요.";
        // 거짓 반환
        return false;
    }
}
