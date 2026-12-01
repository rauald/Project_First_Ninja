using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class TalentDetailsPopUp : MonoBehaviour
{
    // unlearned 색상
    [SerializeField] private Color _unlearnedColor = new(0.72f, 0.72f, 0.72f, 1f);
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
    // 선택
    private TalentService.Talent _selected;

    // 루트 특성의 고정 ID
    private const int ROOT_ID = 1;
    // 특성 데이터 서비스
    private TalentService Talents => GameManager.Instance.Talents;
    // 습득 후 트리 갱신 동작
    private System.Action _treeChanged;

    /// <summary>
    /// 특성 상세와 습득 입력을 연결한다.
    /// </summary>
    /// <param name="treeChanged">트리 갱신 동작</param>
    public void Initialize(System.Action treeChanged)
    {
        _treeChanged = treeChanged;
        _learn.onClick.AddListener(LearnSelected);
        _close.onClick.AddListener(CloseDetails);
    }

    /// <summary>
    /// 상세 열기
    /// </summary>
    /// <param name="node">
    /// 노드
    /// </param>
    public void OpenDetails(TalentNodeView node)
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
            _treeChanged();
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
    public void CloseDetails()
    {
        _details.SetActive(false);
        _selected = null;
    }
}
