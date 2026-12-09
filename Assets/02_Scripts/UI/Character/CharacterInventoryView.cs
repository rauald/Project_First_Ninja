using UnityEngine;

public sealed class CharacterInventoryView : MonoBehaviour
{
    // 캐릭터 인벤토리 슬롯
    [SerializeField] private CharacterInventorySlot[] _slots;

    /// <summary>
    /// 인벤토리 슬롯에 캐릭터를 표시한다.
    /// </summary>
    /// <param name="presentations">캐릭터별 표시 자료</param>
    /// <param name="window">캐릭터 팝업 연결 화면</param>
    public void Refresh(CharacterPresentation[] presentations, CharacterWindow window)
    {
        // 슬롯목록 같음 빈 참조 또는 Exists 배열 확인
        // 슬롯 입력
        if (_slots == null || System.Array.Exists(_slots, slot => slot == null))
        {
            // 슬롯목록에 Components 안쪽 자식목록 조회 설정
            _slots = GetComponentsInChildren<CharacterInventorySlot>(true);
        }

        // 반복인덱스 미만 슬롯목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _slots.Length; i++)
        {
            // 데이터 여부
            bool hasData = i < presentations.Length;
            // 게임 객체 활성 상태 설정
            _slots[i].gameObject.SetActive(hasData);
            // 보유 데이터 확인
            if (hasData)
            {
                // 캐릭터 갱신
                _slots[i].RefreshCharacter(presentations[i], window);
            }
        }
    }
}
