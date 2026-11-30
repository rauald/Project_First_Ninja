using System.Collections.Generic;

internal sealed class CharacterSaveInitializer
{
    // 데이터
    private readonly SaveLoadData _data;

    /// <summary>
    /// 캐릭터 저장 Initializer 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    public CharacterSaveInitializer(SaveLoadData data)
    {
        _data = data;
    }

    /// <summary>
    /// 캐릭터 저장 Initializer 초기화
    /// </summary>
    /// <param name="characters">
    /// 캐릭터목록
    /// </param>
    public void Initialize(CsvTable characters)
    {
        // 데이터 캐릭터목록 연산 목록 생성
        _data.Characters ??= new List<CharacterProgressData>();
        // 데이터 캐릭터 재료목록 연산 목록 생성
        _data.CharacterMaterials ??= new List<CharacterMaterialData>();
        // ID 순회 항목
        foreach (int id in characters.GetIds())
        {
            // Exists 캐릭터목록 확인
            // 값 입력
            if (_data.Characters.Exists(value => value.CharacterId == id))
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 캐릭터목록 캐릭터 진행도 데이터 생성 추가
            _data.Characters.Add(new CharacterProgressData
            {
                // 캐릭터 ID 계산
                CharacterId = id,
                // 여부 해금 계산
                IsUnlocked = id == 1,
                // 레벨 계산
                Level = characters.GetInt(id, 4),
                // 성급 계산
                Stars = characters.GetInt(id, 5),
                // 순위 계산
                Rank = characters.GetInt(id, 6)
            // 이어진 식을 마무리
            });
        }

        // 반대 캐릭터목록 데이터 장착된 캐릭터 ID 포함여부
        // 또는 반대 Exists 캐릭터목록 확인
        if (!characters.Contains(_data.EquippedCharacterId)
            // 반대 Exists 캐릭터목록도 대안으로 검사
            // 값 입력
            || !_data.Characters.Exists(value => value.CharacterId == _data.EquippedCharacterId && value.IsAvailable))
        {
            // 데이터 장착된 캐릭터 ID에 캐릭터목록 찾기 존재 시
            // 식의 값 없으면 1 설정
            // 값 입력
            _data.EquippedCharacterId = _data.Characters.Find(value => value.IsAvailable)?.CharacterId ?? 1;
        }
    }
}
