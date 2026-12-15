using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterGrowthControls : MonoBehaviour
{
    // 성장 버튼목록
    [SerializeField] private Button[] _growthButtons;
    // 은자 아이콘 스프라이트
    [Tooltip("캐릭터 성장 확인 창에서 은자 비용을 표시하는 아이콘입니다.")]
    [SerializeField] private Sprite _silverIcon;
    // 금자 아이콘 스프라이트
    [Tooltip("캐릭터 성장 확인 창에서 금자 비용을 표시하는 아이콘입니다.")]
    [SerializeField] private Sprite _goldIcon;
    // fragment Icons 배열
    [Tooltip("캐릭터 성장 확인 창의 조각 아이콘입니다. 재료 상세 타입이 배열 인덱스입니다.")]
    [SerializeField] private Sprite[] _fragmentIcons;
    // stone Icons 배열
    [Tooltip("캐릭터 성장 확인 창의 강화석 아이콘입니다. 재료 상세 타입이 배열 인덱스입니다.")]
    [SerializeField] private Sprite[] _stoneIcons;



    /// <summary>
    /// 요청 성장
    /// </summary>
    /// <param name="id">성장할 캐릭터 ID</param>
    /// <param name="onChanged">성장 후 갱신 동작</param>
    /// <param name="type">
    /// 유형
    /// </param>
    public void RequestGrowth(int id, int type, System.Action onChanged)
    {
        // 성장
        var growth = (CharacterGrowthType)type;
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 반대 성장 비용 조회 확인
        // 비용 추출 값
        // 메시지 추출 값
        if (!characters.GetGrowthCost(id, growth, out List<CharacterMaterialData> cost, out string message))
        {
            // 메시지 표시
            UIManager.Instance.PopUp.ShowNotice(message);
            // 함수 실행 종료
            return;
        }

        // 이름
        string name = growth switch { CharacterGrowthType.Level => "레벨업", CharacterGrowthType.Star => "성급업", _ => "등급업" };
        // 재료목록
        // 아이템 입력
        var materials = cost.Select(item => (
            // 머티리얼 아이콘 조회 인수 전달
            GetMaterialIcon(item), characters.GetAmount(item.ItemType, item.DetailType), item.Amount, item.ItemType == 0)).ToArray();
        // 선택지 표시
        UIManager.Instance.PopUp.ShowChoice($"{name} 하시겠습니까?", () => ConfirmGrowth(id, growth, onChanged), materials);
    }

    /// <summary>
    /// 머티리얼 아이콘 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 머티리얼 아이콘
    /// </returns>
    private Sprite GetMaterialIcon(CharacterMaterialData item)
    {
        return item.ItemType switch
        {
            0 => item.DetailType == 0 ? _silverIcon : _goldIcon,
            1 => _fragmentIcons[item.DetailType],
            _ => _stoneIcons[item.DetailType]
        };
    }

    /// <summary>
    /// 확인 성장
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="onChanged">성장 후 갱신 동작</param>
    /// <param name="growth">
    /// 성장
    /// </param>
    private void ConfirmGrowth(int id, CharacterGrowthType growth, System.Action onChanged)
    {
        // 메시지 추출 값
        GameManager.Instance.Characters.GrowCharacter(id, growth, out string message);
        onChanged();
        UIManager.Instance.PopUp.ShowNotice(message);
    }

    /// <summary>
    /// 성장 가능 여부로 버튼 상태를 갱신한다.
    /// </summary>
    /// <param name="characters">캐릭터 성장 서비스</param>
    /// <param name="id">표시할 캐릭터 ID</param>
    public void Refresh(CharacterProgression characters, int id)
    {
        // 반복인덱스 미만 성장 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _growthButtons.Length; i++)
        {
            // 성장 버튼목록 항목 interactable에 성장 비용
            // 조회 설정
            _growthButtons[i].interactable = characters.GetGrowthCost(id, (CharacterGrowthType)i, out _, out _);
        }
    }
}
