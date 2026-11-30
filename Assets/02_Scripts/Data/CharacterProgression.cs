using System;
using System.Collections.Generic;

public sealed class CharacterProgression
{
    // 조회 표 콜백
    private readonly Func<string, CsvTable> _getTable;
    // initializer
    private readonly CharacterSaveInitializer _initializer;
    // 스탯 Calculator
    private readonly CharacterStatCalculator _statCalculator;
    // 비용 표
    private readonly CharacterGrowthCostTable _costTable;
    // 성장 서비스
    private readonly CharacterGrowthService _growthService;
    // 장착정보
    private readonly CharacterLoadout _loadout;

    // 데이터
    public SaveLoadData Data { get; }
    // 캐릭터목록
    public CsvTable Characters => _getTable("CharacterData");
#if UNITY_EDITOR
    // 테스트 장착된 캐릭터 ID
    private int? _testEquippedCharacterId;
    // 테스트 모드 활성화 여부
    internal bool IsTestModeEnabled { get; private set; }
    // 장착된 캐릭터 ID
    public int EquippedCharacterId => _testEquippedCharacterId ?? Data.EquippedCharacterId;
#else
    // 테스트 모드 활성화 여부
    internal bool IsTestModeEnabled => false;
    // 장착된 캐릭터 ID
    public int EquippedCharacterId => Data.EquippedCharacterId;
#endif

    /// <summary>
    /// 캐릭터 성장 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public CharacterProgression(SaveLoadData data, Func<string, CsvTable> getTable, Func<bool> save)
    {
        // 데이터에 데이터 설정
        Data = data;
        // 조회 표에 조회 표 설정
        _getTable = getTable;
        // initializer에 캐릭터 저장
        // Initializer 생성 설정
        _initializer = new CharacterSaveInitializer(data);
        // 스탯 Calculator에 캐릭터 스탯
        // Calculator 생성 설정
        _statCalculator = new CharacterStatCalculator(getTable);
        // 비용 표에 캐릭터 성장 비용 표 생성 설정
        _costTable = new CharacterGrowthCostTable(getTable);
        // 성장 서비스에 캐릭터 성장 서비스 생성 설정
        _growthService = new CharacterGrowthService(data, _costTable, save);
        // 장착정보에 캐릭터 장착정보 생성 설정
        _loadout = new CharacterLoadout(data, save);
    }

    // 캐릭터 성장 초기화
    public void Initialize()
    {
        _initializer.Initialize(Characters);
    }

    /// <summary>
    /// 캐릭터 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 캐릭터
    /// </returns>
    public CharacterProgressData GetCharacter(int id)
    {
        // 값 입력
        return Data.Characters.Find(value => value.CharacterId == id);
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
        return _growthService.GetAmount(itemType, detailType);
    }

    /// <summary>
    /// 장착 캐릭터
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 장착 캐릭터 여부
    /// </returns>
    public bool EquipCharacter(int id, out string message)
    {
        // 캐릭터
        CharacterProgressData character = GetCharacter(id);
#if UNITY_EDITOR
        // 여부 테스트 모드 활성화 그리고 캐릭터 다름 빈 참조
        // 확인
        if (IsTestModeEnabled && character != null)
        {
            // 테스트 장착된 캐릭터 ID에 캐릭터 캐릭터 ID 설정
            _testEquippedCharacterId = character.CharacterId;
            // 메시지에 문자열 설정
            message = "캐릭터를 장착했습니다.";
            // 참 반환
            return true;
        }
#endif
        // 장착 캐릭터 반환
        return _loadout.EquipCharacter(character, out message);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 모드 설정
    /// </summary>
    /// <param name="isEnabled">
    /// 활성화 여부
    /// </param>
    internal void SetTestMode(bool isEnabled)
    {
        IsTestModeEnabled = isEnabled;
        _testEquippedCharacterId = null;
        // 캐릭터 순회 항목
        foreach (CharacterProgressData character in Data.Characters)
        {
            character.IsAvailableForTesting = isEnabled;
        }
    }
#endif

    /// <summary>
    /// 스탯목록 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 스탯목록
    /// </returns>
    public int[] GetStats(int id)
    {
        return _statCalculator.GetStats(Characters, GetCharacter(id));
    }

    /// <summary>
    /// 성장 비용 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="cost">
    /// 비용 목록 출력
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 성장 비용 조회 여부
    /// </returns>
    public bool GetGrowthCost(int id, CharacterGrowthType type, out List<CharacterMaterialData> cost, out string message)
    {
        return _costTable.GetGrowthCost(Characters, GetCharacter(id), type, out cost, out message);
    }

    /// <summary>
    /// Grow 캐릭터
    /// </summary>
    /// <param name="id">
    /// ID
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
    public bool GrowCharacter(int id, CharacterGrowthType type, out string message)
    {
        return _growthService.GrowCharacter(Characters, GetCharacter(id), type, out message);
    }
}
