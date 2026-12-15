using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentGrowthButton : MonoBehaviour
{
    // 은자 아이콘 스프라이트
    [SerializeField] private Sprite _silverIcon;
    // 장비 Stone 아이콘 스프라이트
    [SerializeField] private Sprite _equipmentStoneIcon;

    // 장비 인벤토리 서비스
    private EquipmentInventory Inventory => GameManager.Instance.Equipment;

    /// <summary>
    /// 장비 강화 비용을 표시하고 확인받는다.
    /// </summary>
    /// <param name="item">강화할 장비</param>
    /// <param name="onChanged">강화 성공 알림</param>
    /// <param name="onBlocked">강화 불가 문구 표시</param>
    public void ShowLevelUp(EquipmentInstanceData item, System.Action<EquipmentInstanceData, string> onChanged, System.Action<string> onBlocked)
    {
        // 반대 레벨 위 비용 조회 확인
        // 비용목록 추출 값
        if (!Inventory.GetLevelUpCost(item, out CharacterMaterialData[] costs))
        {
            // 메시지 문구에 문자열 설정
            onBlocked("더 이상 레벨업할 수 없습니다.");
            // 함수 실행 종료
            return;
        }

        // 레벨
        int level = Inventory.GetLevel(item);
        // 재료목록
        // 비용 입력
        // 비용 입력
        var materials = costs.Where(cost => cost.Amount > 0).Select(cost => (
            // 비용 아이템 유형 같음 0에 따라 값 선택 인수 전달
            cost.ItemType == 0 ? _silverIcon : _equipmentStoneIcon,
            // 수량 조회 인수 전달
            GameManager.Instance.Characters.GetAmount(cost.ItemType, cost.DetailType),
            // 비용 수량 인수 전달
            cost.Amount, cost.ItemType == 0)).ToArray();
        // 선택지 표시
        UIManager.Instance.PopUp.ShowChoice($"레벨업  Lv. {level} → {level + 1}", () => ConfirmGrowth(item, onChanged), materials);
    }     /// <summary>
    /// 확인 성장
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="onChanged">강화 성공 알림</param>
    private void ConfirmGrowth(EquipmentInstanceData item, System.Action<EquipmentInstanceData, string> onChanged)
    {
        // 반대 레벨 위 시도 확인
        // 메시지 추출 값
        if (!Inventory.TryLevelUp(item, out string message))
        {
            // 알림 표시
            UIManager.Instance.PopUp.ShowNotice(message);
            // 함수 실행 종료
            return;
        }

        onChanged(item, message);
    }
}
