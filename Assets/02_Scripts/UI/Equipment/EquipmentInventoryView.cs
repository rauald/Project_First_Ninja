using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentInventoryView : MonoBehaviour
{
    // 인벤토리 템플릿
    [SerializeField] private Button _inventoryTemplate;
    // 빈값
    [SerializeField] private TextMeshProUGUI _empty;
    // 인벤토리 두루마리
    [SerializeField] private ScrollRect _inventoryScroll;
    // filter 버튼목록
    [SerializeField] private Button[] _filterButtons;
    // 인벤토리 버튼목록
    private readonly List<Button> _inventoryButtons = new();
    // filter
    private EquipmentSlotType _filter = EquipmentSlotType.None;

    // 장비 슬롯을 표시하고 동작을 연결한다.
    private System.Action<Button, EquipmentInstanceData, string, bool, EquipmentInventory, bool> _bind;
    // 필터 변경 시 화면 갱신 동작
    private System.Action _changed;

    /// <summary>
    /// 인벤토리 버튼과 갱신 요청을 연결한다.
    /// </summary>
    /// <param name="bind">장비 슬롯 표시 동작</param>
    /// <param name="changed">필터 변경 동작</param>
    public void Initialize(System.Action<Button, EquipmentInstanceData, string, bool, EquipmentInventory, bool> bind,
        System.Action changed)
    {
        // 슬롯을 표시할 동작을 저장한다.
        _bind = bind;
        // 필터 변경 알림을 저장한다.
        _changed = changed;
        // 부위 버튼을 순회한다.
        for (int index = 0; index < _filterButtons.Length; index++)
        {
            // 첫 버튼은 모든 부위를 선택한다.
            EquipmentSlotType slot = (EquipmentSlotType)(index - 1);
            // 버튼에 부위 선택을 연결한다.
            _filterButtons[index].onClick.AddListener(() => SelectInventoryFilter(slot));
        }
        // 선택한 부위의 색을 표시한다.
        RefreshFilterColors();
    }

    /// <summary>
    /// 선택한 부위의 인벤토리를 표시한다.
    /// </summary>
    /// <param name="inventory">보유 장비 데이터</param>
    public void Refresh(EquipmentInventory inventory)
    {
        // 보유 장비를 표시할 슬롯을 확보한다.
        PrepareInventorySlots();
        // 인덱스
        int index = 0;
        // visible 아이템목록
        var visibleItems = inventory.Items
            // Select 처리
            // 아이템 입력
            .Select(item => (Item: item, Slot: inventory.GetSlot(item)))
            // Where 처리
            // 항목 입력
            .Where(entry => entry.Slot != EquipmentSlotType.None
                // 계산값 같음 계산값 또는 계산값 같음 계산값도 검사
                && (_filter == EquipmentSlotType.None || entry.Slot == _filter))
            // Select 처리
            // 항목 입력
            .Select(entry => (entry.Item, entry.Slot, IsSpecial: inventory.Definitions.GetInt(entry.Item.DefinitionId, 2) == 1))
            // 순서 By Descending 처리
            // 항목 입력
            .OrderByDescending(entry => entry.Item.IsEquipped)
            // Then By Descending 처리
            // 항목 입력
            .ThenByDescending(entry => GetRank(entry.Item, inventory.Definitions))
            // Then By 처리
            // 항목 입력
            .ThenBy(entry => entry.Slot)
            // Then By Descending 처리
            // 항목 입력
            .ThenByDescending(entry => entry.IsSpecial)
            // Then By 처리
            // 항목 입력
            .ThenBy(entry => entry.Item.DefinitionId);

        // 항목 순회 항목
        foreach (var entry in visibleItems)
        {
            // 아이템
            EquipmentInstanceData item = entry.Item;

            // 버튼
            Button button = _inventoryButtons[index++];
            // 연결
            _bind(button, item, GetItemName(inventory, item), entry.IsSpecial, inventory, true);
            // 게임 객체 활성화
            button.gameObject.SetActive(true);
        }

        // 빈값 문구에 filter 같음 장비 슬롯 유형 없음에
        // 따라 값 선택 설정
        _empty.text = _filter == EquipmentSlotType.None ? "보유 장비가 없습니다." : "해당 부위의 장비가 없습니다.";
        // 게임 객체 활성 상태 설정
        _empty.gameObject.SetActive(index == 0);
        // 반복인덱스 미만 인벤토리 버튼목록 개수 동안 반복
        // 반복인덱스
        for (int i = index; i < _inventoryButtons.Count; i++)
        {
            // 게임 객체 비활성화
            _inventoryButtons[i].gameObject.SetActive(false);
        }
    }

    // 인벤토리 슬롯목록 준비
    internal void PrepareInventorySlots()
    {
        // 인벤토리 버튼목록 개수 같음 0 확인
        if (_inventoryButtons.Count == 0)
        {
            // 자식 트랜스폼 순회 항목
            foreach (Transform child in _inventoryScroll.content)
            {
                // 자식 컴포넌트 조회 확인
                // 슬롯 추출 값
                if (child.TryGetComponent(out Button slot))
                {
                    // 인벤토리 버튼목록 슬롯 추가
                    _inventoryButtons.Add(slot);
                }
            }
        }

        // 개수
        int count = GameManager.Instance.Equipment.Items.Count;
        // 인벤토리 버튼목록 개수 미만 개수 동안 반복
        while (_inventoryButtons.Count < count)
        {
            // 슬롯
            Button slot = Instantiate(_inventoryTemplate, _inventoryScroll.content);
            // 슬롯 이름에 식의 값 설정
            slot.name = $"Inventory_Slot_{_inventoryButtons.Count + 1:00}";
            // 게임 객체 비활성화
            slot.gameObject.SetActive(false);
            // 인벤토리 버튼목록 슬롯 추가
            _inventoryButtons.Add(slot);
        }
    }

    /// <summary>
    /// 순위 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <returns>
    /// 순위
    /// </returns>
    private static int GetRank(EquipmentInstanceData item, CsvTable definitions)
    {
        return item.Rank >= 0 ? item.Rank : definitions.GetInt(item.DefinitionId, 4);
    }

    /// <summary>
    /// 아이템 이름 조회
    /// </summary>
    /// <param name="inventory">
    /// 인벤토리
    /// </param>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 아이템 이름
    /// </returns>
    private static string GetItemName(EquipmentInventory inventory, EquipmentInstanceData item)
    {
        return inventory.Definitions.GetString(item.DefinitionId, 0);
    }

    /// <summary>
    /// 인벤토리 필터 변환
    /// </summary>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    private void SelectInventoryFilter(EquipmentSlotType slot)
    {
        // filter 같음 슬롯 확인
        if (_filter == slot)
        {
            // 함수 실행 종료
            return;
        }

        // filter에 슬롯 설정
        _filter = slot;
        // Filter 색상목록 갱신
        RefreshFilterColors();
        // 장비 갱신
        _changed();
        // 두루마리 인벤토리 끝 위
        ScrollInventoryToTop();
    }

    // Filter 색상목록 갱신
    private void RefreshFilterColors()
    {
        // 인덱스
        for (int index = 0; index < _filterButtons.Length; index++)
        {
            _filterButtons[index].image.color = index == (int)_filter + 1
                ? new Color(.49f, .30f, .12f)
                : new Color(.23f, .19f, .16f);
        }
    }

    // 두루마리 인벤토리 끝 위
    public void ScrollInventoryToTop()
    {
        _inventoryScroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        _inventoryScroll.verticalNormalizedPosition = 1f;
    }
}
