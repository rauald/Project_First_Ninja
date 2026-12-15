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
    // 장착된 배열
    [SerializeField] private Button[] _equipped;
    // 순위 스프라이트목록
    [Tooltip("장착 및 인벤토리 슬롯의 등급 배경을 N, R, U, E 순서로 연결합니다.")]
    [SerializeField] private Sprite[] _rankSprites = System.Array.Empty<Sprite>();
    // 장비 보유 목록과 부위 필터
    [SerializeField] private EquipmentInventoryView _inventoryView;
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

    [SerializeField] private Sprite _selectedButtonSprite;
    [SerializeField] private Sprite _unselectedButtonSprite;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // 합성 초기화
        _fusion.Initialize(this);
        _inventoryView.Initialize(Bind, RefreshEquipment);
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
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 표시 적용
        CharacterDetailView.ApplyPresentation(_character,
            // 표시 조회 인수 전달
            _characterWindow.GetPresentation(characters.EquippedCharacterId));
        CurrencyTopBar.Find(transform).Refresh(characters.GetAmount(0, 0), characters.GetAmount(0, 1));
        // 합성 탭 설정
        SetFusionTab(false);
    }

    // 합성 탭 열기
    public void OpenFusionTab() => SetFusionTab(true);

    public void OpenEquipmentTab() => SetFusionTab(false);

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
        _equipmentTab.image.sprite = showFusion ? _unselectedButtonSprite : _selectedButtonSprite;
        _fusionTab.image.sprite = showFusion ? _selectedButtonSprite : _unselectedButtonSprite;
        // 장비 목록을 다시 표시한다.
        RefreshEquipment();
        // 두루마리 인벤토리 끝 위
        _inventoryView.ScrollInventoryToTop();
    }

    // 로딩 중 보유 장비 슬롯을 준비한다.
    internal void PrepareInventorySlots() => _inventoryView.PrepareInventorySlots();

    internal static bool IsSpecial(EquipmentInstanceData item, CsvTable definitions)
    {
        return item != null && definitions.GetInt(item.DefinitionId, 2) == 1;
    }

    // 장비 갱신
    public void RefreshEquipment()
    {
        // 인벤토리
        EquipmentInventory inventory = GameManager.Instance.Equipment;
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
            Bind(button, item, GetSlotName(slot), IsSpecial(item, inventory.Definitions), inventory, false);
        }

        _inventoryView.Refresh(inventory);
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
        EquipmentSlotView view = button.GetComponent<EquipmentSlotView>();
        view.Render(icon, rank, label, item != null && item.IsEquipped, isSpecial, selection);
        // 버튼 interactable에 아이템 다름 빈 참조
        // 그리고 계산값 또는 계산값 설정
        button.interactable = item != null && (!isFusion || isInventorySlot);
        view.BindClick(this, button.interactable ? item : null);
    }

    internal void SelectEquipment(EquipmentInstanceData item)
    {
        if (_fusion.gameObject.activeSelf)
        {
            _fusion.Select(item);
        }
        else
        {
            _equipmentPopUp.ShowEquipment(item);
        }
    }

    // 설정 열기
    public void OpenSettings()
    {
        UIManager.Instance.PopUp.Open(PopUpType.Settings);
    }
}
