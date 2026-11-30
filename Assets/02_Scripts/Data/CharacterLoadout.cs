using System;

internal sealed class CharacterLoadout
{
    // 데이터
    private readonly SaveLoadData _data;
    // 저장 콜백
    private readonly Func<bool> _save;

    /// <summary>
    /// 캐릭터 장착정보 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public CharacterLoadout(SaveLoadData data, Func<bool> save)
    {
        _data = data;
        _save = save;
    }

    /// <summary>
    /// 장착 캐릭터
    /// </summary>
    /// <param name="state">
    /// 상태
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 장착 캐릭터 여부
    /// </returns>
    public bool EquipCharacter(CharacterProgressData state, out string message)
    {
        // 반대 상태 여부 사용가능 확인
        if (!state.IsAvailable)
        {
            // 메시지에 문자열 설정
            message = "아직 해금하지 않은 캐릭터입니다.";
            // 거짓 반환
            return false;
        }

        // 이전
        int previous = _data.EquippedCharacterId;
        // 데이터 장착된 캐릭터 ID에 상태 캐릭터 ID 설정
        _data.EquippedCharacterId = state.CharacterId;
        // 반대 저장 확인
        if (!_save())
        {
            // 데이터 장착된 캐릭터 ID에 이전 설정
            _data.EquippedCharacterId = previous;
            // 메시지에 문자열 설정
            message = "저장하지 못했습니다. 다시 시도해 주세요.";
            // 거짓 반환
            return false;
        }

        // 메시지에 문자열 설정
        message = "캐릭터를 장착했습니다.";
        // 참 반환
        return true;
    }
}
