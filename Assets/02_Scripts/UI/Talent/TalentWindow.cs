using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class TalentWindow : MonoBehaviour, IWindowable
{
    // 루트 ID
    private const int ROOT_ID = 1;

    // 뷰포트
    [SerializeField] private TalentPanViewport _viewport;
    // nodes 배열
    [SerializeField] private TalentNodeView[] _nodes;
    // 특성 Icons 배열
    [Tooltip("AbilityData의 특성 종류 순서입니다. 스킬 새로고침(1)은 Element 0입니다.")]
    [SerializeField] private Sprite[] _talentIcons = System.Array.Empty<Sprite>();
    // learned Aura 스프라이트
    [Tooltip("습득한 특성 노드 뒤에 표시하는 공용 오라 이미지입니다.")]
    [SerializeField] private Sprite _learnedAuraSprite;
    // unlearned 색상
    [SerializeField] private Color _unlearnedColor = new(0.72f, 0.72f, 0.72f, 1f);
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
    // details
    [SerializeField] private GameObject _details;
    // detail 아이콘
    [SerializeField] private Image _detailIcon;
    // detail 이름
    [SerializeField] private TextMeshProUGUI _detailName;
    // detail 효과
    [SerializeField] private TextMeshProUGUI _detailEffect;
    // detail Requirements
    [SerializeField] private TextMeshProUGUI _detailRequirements;
    // detail 비용
    [SerializeField] private TextMeshProUGUI _detailCost;
    // detail Status
    [SerializeField] private TextMeshProUGUI _detailStatus;
    // learn
    [SerializeField] private Button _learn;
    // 닫기
    [SerializeField] private Button _close;

    // nodes By ID 조회표
    private Dictionary<int, TalentNodeView> _nodesById;
    // 선택
    private TalentService.Talent _selected;
    // 특성목록
    private TalentService Talents => GameManager.Instance.Talents;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // node 입력
        _nodesById = _nodes.ToDictionary(node => node.Id);
        // node 순회 항목
        foreach (TalentNodeView node in _nodes)
        {
            node.Button.onClick.AddListener(() => OpenDetails(node));
        }

        _learn.onClick.AddListener(LearnSelected);
        _close.onClick.AddListener(CloseDetails);
    }

    // 화면 초기화
    public void ResetUI()
    {
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // Details 닫기
        CloseDetails();
        // node 순회 항목
        foreach (TalentNodeView node in _nodes)
        {
            // 특성
            TalentService.Talent talent = Talents.GetTalent(node.Id);
            // 아이콘 설정
            node.SetIcon(GetTalentIcon(talent.Type));
            // prerequisites
            IReadOnlyList<int> prerequisites = talent.Prerequisites;
            // 인덱스 미만 prerequisites 개수 동안 반복
            // 인덱스
            for (int index = 0; index < prerequisites.Count; index++)
            {
                // Place Link
                node.PlaceLink(index, _nodesById[prerequisites[index]].Position);
            }
        }

        // 위치 초기화
        _viewport.ResetPosition(_nodesById[ROOT_ID].Position, _nodes);
        // Tree 갱신
        RefreshTree();
    }

    /// <summary>
    /// 특성 아이콘 조회
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <returns>
    /// 특성 아이콘
    /// </returns>
    private Sprite GetTalentIcon(TalentService.EffectType type)
    {
        // 인덱스
        int index = (int)type - 1;
        return (uint)index < (uint)_talentIcons.Length ? _talentIcons[index] : null;
    }

    // Tree 갱신
    private void RefreshTree()
    {
        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        _silver.text = CurrencyFormatter.Format(Talents.GetBalance(0));
        _gold.text = CurrencyFormatter.Format(Talents.GetBalance(1));
        // node 순회 항목
        foreach (TalentNodeView node in _nodes)
        {
            node.SetLearned(Talents.IsLearned(node.Id), _unlearnedColor, _learnedAuraSprite);
        }
    }

    /// <summary>
    /// 상세 열기
    /// </summary>
    /// <param name="node">
    /// 노드
    /// </param>
    private void OpenDetails(TalentNodeView node)
    {
        // 선택에 특성 조회 설정
        _selected = Talents.GetTalent(node.Id);
        // detail 아이콘 스프라이트에 node 아이콘 설정
        _detailIcon.sprite = node.Icon;
        // detail 이름 문구에 선택 이름 설정
        _detailName.text = _selected.Name;
        // detail 효과 문구에 선택 ID 같음 루트 ID에
        // 따라 값 선택 설정
        _detailEffect.text = _selected.Id == ROOT_ID ? "스킬 새로고침" : $"{_selected.Effect} +{_selected.Value / 10f:0.#}%";
        // detail 비용 문구에 식의 값 설정
        _detailCost.text = $"비용  {(_selected.Currency == 0 ? "은자" : "금자")} {_selected.Cost:N0}";
        // details 활성화
        _details.SetActive(true);
        // Details 갱신
        RefreshDetails();
    }

    // Details 갱신
    private void RefreshDetails()
    {
        // detail 아이콘 색상에 Learned 여부에 따라
        // 값 선택 설정
        _detailIcon.color = Talents.IsLearned(_selected.Id) ? Color.white : _unlearnedColor;
        // detail Requirements 문구에
        // Prerequisites 개수 같음 0에 따라 값 선택
        // 설정
        _detailRequirements.text = _selected.Prerequisites.Count == 0
            // 조건이 참일 때 사용할 값
            ? "선행 특성 없음"
            // 조건이 거짓일 때 사용할 값
            // ID 입력
            : "선행 특성\n" + string.Join("\n", _selected.Prerequisites.Select(id =>
                // 식의 값 계산
                $"{Talents.GetTalent(id).Name}  {(Talents.IsLearned(id) ? "습득" : "미습득")}"));
        // reason
        string reason = Talents.GetBlockReason(_selected);
        // learn interactable에 reason 길이
        // 같음 0 설정
        _learn.interactable = reason.Length == 0;
        // detail Status 문구에 learn
        // interactable에 따라 값 선택 설정
        _detailStatus.text = _learn.interactable ? "습득 가능" : reason;
    }

    // Learn 선택
    private void LearnSelected()
    {
        // Learn 시도 확인
        // 메시지 추출 값
        if (Talents.TryLearn(_selected.Id, out string message))
        {
            // Tree 갱신
            RefreshTree();
            // Details 갱신
            RefreshDetails();
            // 함수 실행 종료
            return;
        }

        // Details 갱신
        RefreshDetails();
        // detail Status 문구에 메시지 설정
        _detailStatus.text = message;
    }

    // Details 닫기
    private void CloseDetails()
    {
        _details.SetActive(false);
        _selected = null;
    }

    // 설정 Pop 위 열기
    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
