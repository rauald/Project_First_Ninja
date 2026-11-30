using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentFusionView : MonoBehaviour
{
    // 순위 이름목록
    private static readonly string[] RANK_NAMES = { "노말", "레어", "유니크", "에픽" };

    // 대상 아이콘
    [SerializeField] private Image _targetIcon;
    // 대상 이름
    [SerializeField] private TextMeshProUGUI _targetName;
    // 대상 순위 배경
    [SerializeField] private Image _targetRankBackground;
    // 대상 Special Badge
    [SerializeField] private GameObject _targetSpecialBadge;
    // 결과 아이콘
    [SerializeField] private Image _resultIcon;
    // 결과 이름
    [SerializeField] private TextMeshProUGUI _resultName;
    // 결과 순위 배경
    [SerializeField] private Image _resultRankBackground;
    // 결과 Special Badge
    [SerializeField] private GameObject _resultSpecialBadge;
    // 필요 비용
    [SerializeField] private GrowthMaterialRow _requiredCost;
    // additional 비용
    [SerializeField] private GrowthMaterialRow _additionalCost;
    // 선택
    [SerializeField] private TextMeshProUGUI _selection;
    // status
    [SerializeField] private TextMeshProUGUI _status;
    // 확인
    [SerializeField] private Button _confirm;
    // 초기화
    [SerializeField] private Button _reset;
    // 묶음
    [SerializeField] private Button _batch;

    // 필요
    private readonly HashSet<EquipmentInstanceData> _required = new();
    // additional
    private readonly HashSet<EquipmentInstanceData> _additional = new();
    // 창
    private EquipmentWindow _window;
    // 대상
    private EquipmentInstanceData _target;
    // 비용
    private EquipmentInventory.RankUpCost _cost;

    // 인벤토리
    private EquipmentInventory Inventory => GameManager.Instance.Equipment;

    /// <summary>
    /// 장비 합성 표시 객체 초기화
    /// </summary>
    /// <param name="window">
    /// 창
    /// </param>
    internal void Initialize(EquipmentWindow window)
    {
        // 창에 창 설정
        _window = window;
        // 리스너 추가
        _confirm.onClick.AddListener(RequestFusion);
        // 리스너 추가
        _batch.onClick.AddListener(() => UIManager.Instance.PopUp.ShowChoice("일괄 합성하시겠습니까?", ConfirmBatch));
        // 리스너 추가
        _reset.onClick.AddListener(() =>
        {
            // 선택 초기화
            ResetSelection();
            // 장비 갱신
            _window.RefreshEquipment();
        // 이어진 식을 마무리
        });
    }

    // 선택 초기화
    internal void ResetSelection()
    {
        _target = null;
        _cost = null;
        _required.Clear();
        _additional.Clear();
        Refresh("");
    }

    /// <summary>
    /// 슬롯 문구 조회
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <returns>
    /// 슬롯 문구
    /// </returns>
    internal string GetSlotLabel(EquipmentInstanceData item)
    {
        if (item == _target)
        {
            return "대상";
        }
        if (_required.Contains(item))
        {
            return "필수";
        }
        return _additional.Contains(item) ? "추가" : "";
    }

    /// <summary>
    /// 장비 합성 표시 객체 변환
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    internal void Select(EquipmentInstanceData item)
    {
        // 메시지
        string message = "";
        // 대상 같음 빈 참조 확인
        if (_target == null)
        {
            // 비용에 순위 위 비용 조회 설정
            _cost = Inventory.GetRankUpCost(item);
            // 비용 같음 빈 참조 확인
            if (_cost == null)
            {
                // 갱신
                Refresh("더 이상 등급업할 수 없습니다.");
                // 함수 실행 종료
                return;
            }
            // 대상에 아이템 설정
            _target = item;
        }
        // 앞선 조건과 다른 경우
        else if (_target == item)
        {
            // 선택 초기화
            ResetSelection();
            // 장비 갱신
            _window.RefreshEquipment();
            // 함수 실행 종료
            return;
        }
        // 앞선 조건과 다른 경우
        else if (!_required.Remove(item) && !_additional.Remove(item))
        {
            // 필요 개수 미만 비용 필요 개수 그리고  아이템
            // 포함여부 확인
            if (_required.Count < _cost.RequiredCount
                // 인벤토리도 검사
                && Inventory.GetRankUpCandidates(_target, _cost, true).Contains(item))
            {
                // 필요 아이템 추가
                _required.Add(item);
            }
            // 앞선 조건과 다른 경우
            else if (_additional.Count < _cost.AdditionalCount
                // 인벤토리도 검사
                && Inventory.GetRankUpCandidates(_target, _cost, false).Contains(item))
            {
                // additional 아이템 추가
                _additional.Add(item);
            }
            // 앞선 조건과 다른 경우
            else
            {
                // 메시지에 문자열 설정
                message = "필수 재료와 추가 재료를 각각 수량에 맞게 선택해 주세요.";
            }
        }
        // 갱신
        Refresh(message);
        // 장비 갱신
        _window.RefreshEquipment();
    }

    /// <summary>
    /// 장비 합성 표시 객체 갱신
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    private void Refresh(string message)
    {
        // 대상 여부
        bool hasTarget = _target != null;
        // 아이템 이미지 적용
        _window.ApplyItemImage(_targetIcon, _target);
        // 아이템 이미지 적용
        _window.ApplyItemImage(_resultIcon, _target);
        // 순위 이미지 적용
        _window.ApplyRankImage(_targetRankBackground, hasTarget ? Inventory.GetRank(_target) : -1);
        // 순위 이미지 적용
        _window.ApplyRankImage(_resultRankBackground, hasTarget ? Inventory.GetRankUpResult(_target) : -1);
        // Special 여부
        bool isSpecial = hasTarget && Inventory.Definitions.GetInt(_target.DefinitionId, 2) == 1;
        // 대상 Special Badge 활성 상태 설정
        _targetSpecialBadge.SetActive(isSpecial);
        // 결과 Special Badge 활성 상태 설정
        _resultSpecialBadge.SetActive(isSpecial);
        // 대상 이름 문구에 보유 대상에 따라 값 선택 설정
        _targetName.text = hasTarget ? Inventory.Definitions.GetString(_target.DefinitionId, 0) : "합성할 장비를 선택해 주세요.";
        // 결과 이름 문구에 보유 대상에 따라 값 선택 설정
        _resultName.text = hasTarget ? FormatItem(_target, Inventory.GetRankUpResult(_target)) : "합성 결과";
        // 게임 객체 활성 상태 설정
        _selection.gameObject.SetActive(hasTarget);
        // 초기화 interactable에 보유 대상 설정
        _reset.interactable = hasTarget;
        // 확인 interactable에 보유 대상 그리고 계산값
        // 같음 계산값 그리고 additional 개수 같음 비용
        // Additional 개수 설정
        _confirm.interactable = hasTarget && _required.Count == _cost.RequiredCount
            // additional도 검사
            && _additional.Count == _cost.AdditionalCount;
        // status 문구에 메시지 설정
        _status.text = message;
        // 반대 보유 대상 확인
        if (!hasTarget)
        {
            // 필요 비용 숨기기
            _requiredCost.Hide();
            // additional 비용 숨기기
            _additionalCost.Hide();
            // 함수 실행 종료
            return;
        }

        // 필요 Candidates
        var requiredCandidates = Inventory.GetRankUpCandidates(_target, _cost, true).Except(_additional).ToArray();
        // additional Candidates
        var additionalCandidates = Inventory.GetRankUpCandidates(_target, _cost, false).Except(_required).ToHashSet();
        // fulfilled By 필요 Only
        // 아이템 입력
        int fulfilledByRequiredOnly = requiredCandidates.Count(item => !additionalCandidates.Contains(item));
        // reserved For 필요
        // 아이템 입력
        int reservedForRequired = requiredCandidates.Count(item => additionalCandidates.Contains(item));
        // reserved For 필요에 제한 설정
        reservedForRequired = Mathf.Clamp(_cost.RequiredCount - fulfilledByRequiredOnly, 0, reservedForRequired);
        // 필요 비용 표시
        _requiredCost.Show(_targetIcon.sprite, requiredCandidates.Length, _cost.RequiredCount);
        // additional 비용 표시
        _additionalCost.Show(_window.GetRankSprite(_cost.AdditionalRank),
            // additional Candidates 개수 빼기
            // reserved For 필요 인수 전달
            additionalCandidates.Count - reservedForRequired, _cost.AdditionalCount);
        // 선택 문구에 식의 값 설정
        _selection.text = $"필수 선택 {_required.Count} / {_cost.RequiredCount}    추가 선택 {_additional.Count} / {_cost.AdditionalCount}";
    }

    // 요청 합성
    private void RequestFusion()
    {
        UIManager.Instance.PopUp.ShowChoice("합성하시겠습니까?", Confirm,
            (_targetIcon.sprite, _required.Count, _cost.RequiredCount, false),
            (_window.GetRankSprite(_cost.AdditionalRank), _additional.Count, _cost.AdditionalCount, false));
    }

    // 확인
    private void Confirm()
    {
        // 순위 위 시도 확인
        // 메시지 추출 값
        if (Inventory.TryRankUp(_target, _required, _additional, out string message))
        {
            // 선택 초기화
            ResetSelection();
            // 장비 갱신
            _window.RefreshEquipment();
            // status 문구에 메시지 설정
            _status.text = message;
            // 함수 실행 종료
            return;
        }

        // 알림 표시
        UIManager.Instance.PopUp.ShowNotice(message);
    }

    // 확인 묶음
    private void ConfirmBatch()
    {
        // plans
        IReadOnlyList<EquipmentInventory.RankUpPlan> plans = Inventory.PlanBatchRankUp();
        // plans 개수 같음 0 확인
        if (plans.Count == 0)
        {
            // 알림 표시
            UIManager.Instance.PopUp.ShowNotice("합성할 수 있는 장비가 없습니다.");
            // 함수 실행 종료
            return;
        }

        // 반대 묶음 순위 위 시도 확인
        if (!Inventory.TryBatchRankUp(plans))
        {
            // 알림 표시
            UIManager.Instance.PopUp.ShowNotice("합성에 실패했습니다. 다시 시도해 주세요.");
            // 함수 실행 종료
            return;
        }

        // 선택 초기화
        ResetSelection();
        // 장비 갱신
        _window.RefreshEquipment();
        // 갱신
        Refresh($"합성 {plans.Count}개 완료");
    }

    /// <summary>
    /// 아이템 표시형식변환
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    /// <param name="rank">
    /// 순위
    /// </param>
    /// <returns>
    /// 아이템 표시형식변환 결과
    /// </returns>
    private string FormatItem(EquipmentInstanceData item, int rank)
    {
        return $"{Inventory.Definitions.GetString(item.DefinitionId, 0)} ({RANK_NAMES[rank]} Lv.{Inventory.GetLevel(item)})";
    }
}
