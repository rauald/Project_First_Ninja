public enum SceneType
{
    // 없음 구분 값
    None = -1,
    // 제목 구분 값
    Title = 0,
    // 로비 구분 값
    Lobby = 1,
    // 게임 구분 값
    Game = 2,
    // 최대 구분 값
    Max
}

public enum ElementType
{
    // 없음 구분 값
    None = -1,
    // 무속성 구분 값
    Neutral = 0,
    // 불 구분 값
    Fire = 1,
    // 물 구분 값
    Water = 2,
    // 나무 구분 값
    Wood = 3,
    // 땅 구분 값
    Earth = 4,
    // 바람 구분 값
    Wind = 5,
    // 최대 구분 값
    Max
}

public enum MonsterRankType
{
    // 없음 구분 값
    None = -1,
    // 일반 구분 값
    Normal = 1,
    // Named 구분 값
    Named = 2,
    // 보스 구분 값
    Boss = 3,
    // 최대 구분 값
    Max
}

public enum EquipmentSlotType
{
    // 없음 구분 값
    None = -1,
    // Weapon 구분 값
    Weapon = 0,
    // Helmet 구분 값
    Helmet = 1,
    // 위 구분 값
    Top = 2,
    // 아래 구분 값
    Bottom = 3,
    // Gloves 구분 값
    Gloves = 4,
    // Shoes 구분 값
    Shoes = 5,
    // Necklace 구분 값
    Necklace = 6,
    // 고리 구분 값
    Ring = 7,
    // 최대 구분 값
    Max
}

public enum WindowType
{
    // 없음 구분 값
    None = -1,
    // 제목 구분 값
    Title = 0,
    // 로비 구분 값
    Lobby,
    // 상점 구분 값
    Shop,
    // 장비 구분 값
    Equipment,
    // 스테이지 Select 구분 값
    StageSelect,
    // 캐릭터 구분 값
    Character,
    // 특성 구분 값
    Talent,
    // 전투 구분 값
    Battle,
    Dungeon,
    // 최대 구분 값
    Max
}

public enum PopUpType
{
    // 없음 구분 값
    None = -1,
    // 설정 구분 값
    Settings = 0,
    // 토스트 구분 값
    Toast,
    // 캐릭터 구분 값
    Character,
    // 장비 구분 값
    Equipment,
    // 최대 구분 값
    Max
}
