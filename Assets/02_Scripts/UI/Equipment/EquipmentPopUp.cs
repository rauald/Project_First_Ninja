using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentPopUp : MonoBehaviour
{
    // 순위 LABELS 배열
    private static readonly string[] RANK_LABELS = { "노말", "레어", "유니크", "에픽" };
    // 스탯 이름목록
    private static readonly string[] STAT_NAMES =
    {
        "", "공격력", "방어력", "체력", "치명타 확률", "치명타 데미지", "재사용 대기 시간 감소", "회피율",
        "기본 스킬 데미지", "무속성 스킬 데미지", "화속성 스킬 데미지", "수속성 스킬 데미지", "목속성 스킬 데미지",
        "토속성 스킬 데미지", "풍속성 스킬 데미지", "화상 부여", "독 부여", "출혈 부여", "화상 데미지", "독 데미지",
        "출혈 데미지", "화상 대상 공격 데미지", "독 대상 공격 데미지", "출혈 대상 공격 데미지", "획득 골드",
        "저체력 시 데미지", "치명타 확률 및 데미지", "부활", "스킬 범위", "모든 스킬 데미지", "각성기 데미지",
        "전투 시작 보호막", "이동 속도", "저체력 적 처형", "아이템 획득 범위", "스킬 2회 사용 확률",
        "저체력 시 보호막", "흡혈", "경험치 획득량", "받는 데미지 감소", "적 방어력 무시", "일반 몬스터 대상 데미지",
        "보스 몬스터 대상 데미지", "상태이상 대상 데미지", "보호막 추가 생성량", "공격력", "방어력", "체력"
    };

    // 창
    [SerializeField] private EquipmentWindow _window;
    // 이름 줄
    [SerializeField] private TextMeshProUGUI _nameLine;
    // 슬롯 줄
    [SerializeField] private TextMeshProUGUI _slotLine;
    // 순위 줄
    [SerializeField] private TextMeshProUGUI _rankLine;
    // 레벨 줄
    [SerializeField] private TextMeshProUGUI _levelLine;
    // 첫 스탯 줄
    [SerializeField] private TextMeshProUGUI _firstStatLine;
    // second 스탯 줄
    [SerializeField] private TextMeshProUGUI _secondStatLine;
    // 순위 스탯 줄목록
    [Tooltip("노말, 레어, 유니크, 에픽 순서로 연결합니다.")]
    [SerializeField] private TextMeshProUGUI[] _rankStatLines;
    // special Badge
    [SerializeField] private GameObject _specialBadge;
    // 메시지
    [SerializeField] private TextMeshProUGUI _message;
    // 장착
    [SerializeField] private Button _equip;
    // 레벨 위 버튼
    [SerializeField] private Button _levelUpButton;
    // 순위 위 버튼
    [SerializeField] private Button _rankUpButton;
    // 순위 이미지
    [SerializeField] private Image _rankImage;
    // 아이템 이미지
    [SerializeField] private Image _itemImage;
    // 은자 아이콘 스프라이트
    [SerializeField] private Sprite _silverIcon;
    // 장비 Stone 아이콘 스프라이트
    [SerializeField] private Sprite _equipmentStoneIcon;

    // 선택
    private EquipmentInstanceData _selected;
    // 순위 스탯 Alphas 배열
    private float[] _rankStatAlphas;
    // 인벤토리
    private EquipmentInventory Inventory => GameManager.Instance.Equipment;

    /// <summary>
    /// 장비 표시
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    public void ShowEquipment(EquipmentInstanceData item)
    {
        // 선택에 아이템 설정
        _selected = item;
        // 인벤토리
        EquipmentInventory inventory = Inventory;
        // definitions
        CsvTable definitions = inventory.Definitions;
        // ID
        int id = item.DefinitionId;
        // 순위
        int rank = inventory.GetRank(item);
        // 레벨
        int level = inventory.GetLevel(item);
        // Special 여부
        bool isSpecial = definitions.GetInt(id, 2) == 1;
        // 슬롯
        EquipmentSlotType slot = inventory.GetSlot(item);
        // 장비 Images 갱신
        RefreshEquipmentImages(item, rank);

        // 이름 줄 문구에 definitions 문자열 열 조회
        // 설정
        _nameLine.text = definitions.GetString(id, 0);
        // 슬롯 줄 문구에 슬롯 이름 조회 설정
        _slotLine.text = EquipmentWindow.GetSlotName(slot);
        // 순위 줄 문구에 순위 이름 조회 설정
        _rankLine.text = CharacterDetailView.GetRankName(rank);
        // 레벨 줄 문구에 식의 값 설정
        _levelLine.text = $"Lv. {level}";
        // 첫 스탯 줄 문구에 스탯 표시형식변환 설정
        _firstStatLine.text = FormatStat(definitions, id, 5);
        // second 스탯 줄 문구에 스탯 표시형식변환 설정
        _secondStatLine.text = FormatStat(definitions, id, 7);
        // 게임 객체 활성 상태 설정
        _secondStatLine.gameObject.SetActive(_secondStatLine.text.Length > 0);
        // 순위 스탯목록 갱신
        RefreshRankStats(definitions, id, rank);
        // special Badge 활성 상태 설정
        _specialBadge.SetActive(isSpecial);

        // 메시지 문구에 문자열 설정
        _message.text = "";
        // 컴포넌트 안쪽 자식목록 조회 패턴 일치 여부 확인
        // 문구 추출 값
        if (_equip.GetComponentInChildren<TextMeshProUGUI>(true) is TextMeshProUGUI label)
        {
            // 문구 문구에 아이템 여부 장착된에 따라 값 선택 설정
            label.text = item.IsEquipped ? "해제" : inventory.GetEquipped(slot) == null ? "장착" : "교체";
        }
        // 레벨 위 버튼 interactable에 레벨 위 비용
        // 조회 설정
        _levelUpButton.interactable = inventory.GetLevelUpCost(item, out _);
        // 순위 위 버튼 interactable에 순위 위 비용
        // 조회 다름 빈 참조 설정
        _rankUpButton.interactable = inventory.GetRankUpCost(item) != null;
        // 팝업 열기
        UIManager.Instance.PopUp.Open(PopUpType.Equipment);
    }

    // 레벨 위 표시
    public void ShowLevelUp()
    {
        // 반대 레벨 위 비용 조회 확인
        // 비용목록 추출 값
        if (!Inventory.GetLevelUpCost(_selected, out CharacterMaterialData[] costs))
        {
            // 메시지 문구에 문자열 설정
            _message.text = "더 이상 레벨업할 수 없습니다.";
            // 함수 실행 종료
            return;
        }

        // 아이템
        EquipmentInstanceData item = _selected;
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
        UIManager.Instance.PopUp.ShowChoice($"레벨업  Lv. {level} → {level + 1}", () => ConfirmGrowth(item), materials);
    }

    // 순위 위 표시
    public void ShowRankUp()
    {
        Close();
        _window.OpenFusionTab();
    }

    /// <summary>
    /// 확인 성장
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    private void ConfirmGrowth(EquipmentInstanceData item)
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

        // 화면 초기화
        _window.ResetUI();
        // 장비 표시
        ShowEquipment(item);
        // 메시지 문구에 메시지 설정
        _message.text = message;
    }

    /// <summary>
    /// 장비 이미지목록 갱신
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="rank">
    /// 순위
    /// </param>
    private void RefreshEquipmentImages(EquipmentInstanceData item, int rank)
    {
        _window.ApplyRankImage(_rankImage, rank);
        _window.ApplyItemImage(_itemImage, item);
    }

    /// <summary>
    /// 순위 스탯목록 갱신
    /// </summary>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="rank">
    /// 순위
    /// </param>
    private void RefreshRankStats(CsvTable definitions, int id, int rank)
    {
        // 순위 스탯 Alphas 연산 배열 변환
        // 줄 입력
        _rankStatAlphas ??= _rankStatLines.Select(line => line.color.a).ToArray();
        // 인덱스 미만 순위 스탯 줄목록 길이 동안 반복
        // 인덱스
        for (int index = 0; index < _rankStatLines.Length; index++)
        {
            // 줄
            TextMeshProUGUI line = _rankStatLines[index];
            // 스탯
            string stat = FormatStat(definitions, id, 9 + index * 2);
            // 줄 문구에 식의 값 설정
            line.text = $"{RANK_LABELS[index]}  {(stat.Length > 0 ? stat : "없음")}";
            // 색상
            Color color = line.color;
            // 색상 첫번째에 인덱스 이하 순위에 따라 값 선택 설정
            color.a = index <= rank ? _rankStatAlphas[index] : _rankStatAlphas[index] * .45f;
            // 줄 색상에 색상 설정
            line.color = color;
        }
    }

    /// <summary>
    /// 스탯 표시형식변환
    /// </summary>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <returns>
    /// 스탯 표시형식변환 결과
    /// </returns>
    private static string FormatStat(CsvTable definitions, int id, int field)
    {
        // 유형
        int type = definitions.GetInt(id, field);
        // 유형 이하 0 또는 유형 이상 스탯 이름목록 길이 확인
        if (type <= 0 || type >= STAT_NAMES.Length)
        {
            // 문자열 반환
            return "";
        }

        // definitions 정수 열 조회 결과
        int value = definitions.GetInt(id, field + 1);
        // 단위
        string suffix = type >= 4 && type != 27 ? "%" : "";
        // 식의 값 반환
        return $"{STAT_NAMES[type]}  {value}{suffix}";
    }

    // 장착 선택
    public void EquipSelected()
    {
        // 선택 같음 빈 참조 확인
        if (_selected == null)
        {
            // 함수 실행 종료
            return;
        }

        // Unequipping 여부
        bool isUnequipping = _selected.IsEquipped;
        // 저장된 여부
        bool isSaved = isUnequipping ? Inventory.TryUnequip(_selected) : Inventory.TryEquip(_selected);
        // 반대 여부 저장된 확인
        if (!isSaved)
        {
            // 메시지 문구에 여부 Unequipping에 따라 값
            // 선택 설정
            _message.text = isUnequipping ? "해제 상태를 저장할 수 없습니다." : "장착 상태를 저장할 수 없습니다.";
            // 함수 실행 종료
            return;
        }

        // 장비 갱신
        _window.RefreshEquipment();
        // 닫기
        Close();
    }

    // 장비 Pop 위 닫기
    public void Close()
    {
        UIManager.Instance.PopUp.Close();
    }
}
