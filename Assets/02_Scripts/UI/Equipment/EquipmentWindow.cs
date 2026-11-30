using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentWindow : MonoBehaviour, IWindowable
{
    // 슬롯 이름목록
    private static readonly string[] SLOT_NAMES = { "무기", "투구", "상의", "하의", "장갑", "신발", "목걸이", "반지" };

    // 캐릭터 창
    [SerializeField] private CharacterWindow _characterWindow;
    // 장비 Art
    [SerializeField] private EquipmentIconCatalog _equipmentArt;
    // 캐릭터
    [SerializeField] private Animator _character;
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
    // 장착된 배열
    [SerializeField] private Button[] _equipped;
    // 순위 스프라이트목록
    [Tooltip("장착 및 인벤토리 슬롯의 등급 배경을 N, R, U, E 순서로 연결합니다.")]
    [SerializeField] private Sprite[] _rankSprites = System.Array.Empty<Sprite>();
    // 인벤토리 템플릿
    [SerializeField] private Button _inventoryTemplate;
    // 빈값
    [SerializeField] private TextMeshProUGUI _empty;
    // 인벤토리 두루마리
    [SerializeField] private ScrollRect _inventoryScroll;
    // 장비 Pop 위
    [SerializeField] private EquipmentPopUp _equipmentPopUp;
    // 합성
    [SerializeField] private EquipmentFusionView _fusion;
    // 장비 Overview
    [SerializeField] private GameObject _equipmentOverview;
    // 장비 탭
    [SerializeField] private Button _equipmentTab;
    // 합성 탭
    [SerializeField] private Button _fusionTab;

    // 인벤토리 버튼목록
    private readonly List<Button> _inventoryButtons = new();
    // filter 버튼목록
    [SerializeField] private Button[] _filterButtons;
    // filter
    private EquipmentSlotType _filter = EquipmentSlotType.None;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // 합성 초기화
        _fusion.Initialize(this);
        // 리스너 추가
        _equipmentTab.onClick.AddListener(() => SetFusionTab(false));
        // 리스너 추가
        _fusionTab.onClick.AddListener(OpenFusionTab);
        // 인덱스 미만 filter 버튼목록 길이 동안 반복
        // 인덱스
        for (int index = 0; index < _filterButtons.Length; index++)
        {
            // 슬롯
            EquipmentSlotType slot = (EquipmentSlotType)(index - 1);
            // 리스너 추가
            _filterButtons[index].onClick.AddListener(() => SelectInventoryFilter(slot));
        }
        // Filter 색상목록 갱신
        RefreshFilterColors();
    }

    /// <summary>
    /// 슬롯 이름 조회
    /// </summary>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <returns>
    /// 슬롯 이름
    /// </returns>
    public static string GetSlotName(EquipmentSlotType slot)
    {
        return SLOT_NAMES[(int)slot];
    }

    // 화면 초기화
    public void ResetUI()
    {
        // 재화 Labels 연결
        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 표시 적용
        CharacterDetailView.ApplyPresentation(_character,
            // 표시 조회 인수 전달
            _characterWindow.GetPresentation(characters.EquippedCharacterId));
        // 은자 문구에 재화 표시형식 표시형식변환 설정
        _silver.text = CurrencyFormatter.Format(characters.GetAmount(0, 0));
        // 금자 문구에 재화 표시형식 표시형식변환 설정
        _gold.text = CurrencyFormatter.Format(characters.GetAmount(0, 1));
        // 합성 탭 설정
        SetFusionTab(false);
    }

    // 합성 탭 열기
    internal void OpenFusionTab() => SetFusionTab(true);

    /// <summary>
    /// 합성 탭 설정
    /// </summary>
    /// <param name="showFusion">
    /// 표시 합성 여부
    /// </param>
    private void SetFusionTab(bool showFusion)
    {
        // 게임 객체 활성 상태 설정
        _fusion.gameObject.SetActive(showFusion);
        // 장비 Overview 활성 상태 설정
        _equipmentOverview.SetActive(!showFusion);
        // 선택 초기화
        _fusion.ResetSelection();
        // 장비 탭 interactable에 표시 합성 설정
        _equipmentTab.interactable = showFusion;
        // 합성 탭 interactable에 반대 표시 합성 설정
        _fusionTab.interactable = !showFusion;
        // 장비 갱신
        RefreshEquipment();
        // 두루마리 인벤토리 끝 위
        ScrollInventoryToTop();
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

    // 장비 갱신
    public void RefreshEquipment()
    {
        // 인벤토리
        EquipmentInventory inventory = GameManager.Instance.Equipment;
        // 인벤토리 슬롯목록 준비
        PrepareInventorySlots();
        // 반복인덱스 미만 장착된 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _equipped.Length; i++)
        {
            // 슬롯
            EquipmentSlotType slot = (EquipmentSlotType)i;
            // 장착된 조회 결과
            EquipmentInstanceData item = inventory.GetEquipped(slot);
            // 버튼
            Button button = _equipped[i];
            // 연결
            Bind(button, item, GetSlotName(slot), false, inventory, false);
        }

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
            Bind(button, item, GetItemName(inventory, item), entry.IsSpecial, inventory, true);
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

    /// <summary>
    /// 순위 이미지 적용
    /// </summary>
    /// <param name="rankImage">
    /// 순위 이미지
    /// </param>
    /// <param name="rank">
    /// 순위
    /// </param>
    internal void ApplyRankImage(Image rankImage, int rank)
    {
        rankImage.sprite = GetRankSprite(rank);
        rankImage.enabled = rankImage.sprite != null;
    }

    /// <summary>
    /// 순위 스프라이트 조회
    /// </summary>
    /// <param name="rank">
    /// 순위
    /// </param>
    /// <returns>
    /// 순위 스프라이트
    /// </returns>
    internal Sprite GetRankSprite(int rank)
    {
        return (uint)rank < (uint)_rankSprites.Length ? _rankSprites[rank] : null;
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
    /// 아이템 이미지 적용
    /// </summary>
    /// <param name="icon">
    /// 아이콘
    /// </param>
    /// <param name="item">
    /// 아이템
    /// </param>
    internal void ApplyItemImage(Image icon, EquipmentInstanceData item)
    {
        icon.sprite = item != null ? GetItemIcon(item.DefinitionId) : null;
        icon.enabled = icon.sprite != null;
    }

    /// <summary>
    /// 아이템 아이콘 조회
    /// </summary>
    /// <param name="definitionId">
    /// definition ID
    /// </param>
    /// <returns>
    /// 아이템 아이콘
    /// </returns>
    internal Sprite GetItemIcon(int definitionId) => _equipmentArt.GetIcon(definitionId);

    /// <summary>
    /// 장비 창 연결
    /// </summary>
    /// <param name="button">
    /// 버튼
    /// </param>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="label">
    /// 문구
    /// </param>
    /// <param name="isSpecial">
    /// 특수 여부
    /// </param>
    /// <param name="inventory">
    /// 인벤토리
    /// </param>
    /// <param name="isInventorySlot">
    /// 인벤토리 슬롯 여부
    /// </param>
    private void Bind(Button button, EquipmentInstanceData item, string label, bool isSpecial,
        EquipmentInventory inventory, bool isInventorySlot)
    {
        // 아이콘 스프라이트
        Sprite icon = item != null ? GetItemIcon(item.DefinitionId) : null;
        // 순위 스프라이트
        Sprite rank = item != null ? GetRankSprite(inventory.GetRank(item)) : null;
        // 합성 여부
        bool isFusion = _fusion.gameObject.activeSelf;
        // 선택
        string selection = isFusion && isInventorySlot ? _fusion.GetSlotLabel(item) : "";
        // 그리기
        button.GetComponent<EquipmentSlotView>().Render(icon, rank, label, item != null && item.IsEquipped, isSpecial, selection);
        // 버튼 interactable에 아이템 다름 빈 참조
        // 그리고 계산값 또는 계산값 설정
        button.interactable = item != null && (!isFusion || isInventorySlot);
        // 전체 Listeners 제거
        button.onClick.RemoveAllListeners();
        // 버튼 interactable 확인
        if (button.interactable)
        {
            // 여부 합성 확인
            if (isFusion)
            {
                // 리스너 추가
                button.onClick.AddListener(() => _fusion.Select(item));
            }
            // 앞선 조건과 다른 경우
            else
            {
                // 리스너 추가
                button.onClick.AddListener(() => _equipmentPopUp.ShowEquipment(item));
            }
        }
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
        RefreshEquipment();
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
    private void ScrollInventoryToTop()
    {
        _inventoryScroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        _inventoryScroll.verticalNormalizedPosition = 1f;
    }

    // 설정 열기
    public void OpenSettings()
    {
        UIManager.Instance.PopUp.Open(PopUpType.Settings);
    }
}
