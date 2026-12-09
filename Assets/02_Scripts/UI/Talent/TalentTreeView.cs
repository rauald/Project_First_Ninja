using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class TalentTreeView : MonoBehaviour
{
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
    // nodes By ID 조회표
    private Dictionary<int, TalentNodeView> _nodesById;

    // 시작 지점인 루트 특성 ID
    private const int ROOT_ID = 1;
    // 저장된 특성과 노드 데이터
    private TalentService Talents => GameManager.Instance.Talents;

    /// <summary>
    /// 특성 노드를 상세 화면과 연결한다.
    /// </summary>
    /// <param name="openDetails">노드 선택 처리</param>
    public void Initialize(System.Action<TalentNodeView> openDetails)
    {
        // 선행 특성을 번호로 찾을 수 있게 한다.
        _nodesById = _nodes.ToDictionary(node => node.Id);
        // 노드마다 선택 입력을 연결한다.
        foreach (TalentNodeView node in _nodes)
        {
            // 선택한 노드를 상세 화면에 넘긴다.
            node.Button.onClick.AddListener(() => openDetails(node));
        }
    }

    // 특성 아이콘과 노드 연결을 배치한다.
    public void ResetTree()
    {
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
        RefreshLearned();
    }

    // Tree 갱신
    public void RefreshLearned()
    {
        // node 순회 항목
        foreach (TalentNodeView node in _nodes)
        {
            node.SetLearned(Talents.IsLearned(node.Id), _unlearnedColor, _learnedAuraSprite);
        }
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
}
