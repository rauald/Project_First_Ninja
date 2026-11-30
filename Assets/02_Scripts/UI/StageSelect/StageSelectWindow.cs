using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class StageSelectWindow : MonoBehaviour, IWindowable
{
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
    // 두루마리
    [SerializeField] private ScrollRect _scroll;
    // 항목 Pop 위
    [SerializeField] private StageEntryPopUp _entryPopUp;
    // 전장 Previews 배열
    [Tooltip("스테이지 목록 카드에 표시하는 지도 미리보기입니다. 맵 타입 1은 Element 0입니다.")]
    [SerializeField] private Sprite[] _mapPreviews;

    // cards 배열
    private StageCardView[] _cards;

    // 화면 초기화
    public void ResetUI()
    {
        // 재화 Labels 연결
        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // 게임
        GameManager game = GameManager.Instance;
        // 은자 문구에 재화 표시형식 표시형식변환 설정
        _silver.text = CurrencyFormatter.Format(game.Characters.GetAmount(0, 0));
        // 금자 문구에 재화 표시형식 표시형식변환 설정
        _gold.text = CurrencyFormatter.Format(game.Characters.GetAmount(0, 1));
        // cards 연산 Components 안쪽 자식목록 조회
        _cards ??= _scroll.content.GetComponentsInChildren<StageCardView>(true);

        // 스테이지목록
        StageProgression stages = game.Stages;
        // highest 사용가능 Card
        RectTransform highestAvailableCard = null;
        // 반복인덱스 미만 cards 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _cards.Length; i++)
        {
            // 스테이지 Card
            StageCardView stageCard = _cards[i];
            // 반복인덱스 이상 스테이지 ID목록 개수 확인
            if (i >= stages.StageIds.Count)
            {
                // 게임 객체 비활성화
                stageCard.gameObject.SetActive(false);
                // 다음 반복 항목으로 이동
                continue;
            }

            // ID
            int id = stages.StageIds[i];
            // 전장 인덱스
            int mapIndex = stages.GetMapType(id) - 1;
            // preview 스프라이트
            Sprite preview = mapIndex >= 0 && mapIndex < _mapPreviews.Length ? _mapPreviews[mapIndex] : null;
            // Enter 여부
            bool canEnter = stages.CanEnter(id);
            // 스테이지 Card 연결
            stageCard.Bind(id, stages.GetStageName(id), preview, canEnter, stages.HasCleared(id), OpenEntryPopUp);
            // 게임 객체 활성화
            stageCard.gameObject.SetActive(true);
            // 가능 Enter 확인
            if (canEnter)
            {
                // highest 사용가능 Card에 스테이지 Card
                // 트랜스폼 타입 변환 설정
                highestAvailableCard = (RectTransform)stageCard.transform;
            }
        }

        // 이동 중지
        _scroll.StopMovement();
        // highest 사용가능 Card 다름 빈 참조 확인
        if (highestAvailableCard != null)
        {
            // 두루마리 끝 스테이지
            ScrollToStage(highestAvailableCard);
        }
    }

    /// <summary>
    /// 두루마리 끝 스테이지
    /// </summary>
    /// <param name="card">
    /// 카드
    /// </param>
    private void ScrollToStage(RectTransform card)
    {
        // 콘텐츠
        RectTransform content = _scroll.content;
        // 뷰포트
        RectTransform viewport = _scroll.viewport;
        // Force Rebuild 배치 Immediate
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        // scrollable 높이
        float scrollableHeight = content.rect.height - viewport.rect.height;
        // scrollable 높이 이하 0 확인
        if (scrollableHeight <= 0f)
        {
            // 두루마리 세로 정규화 위치에 1 설정
            _scroll.verticalNormalizedPosition = 1f;
            // 함수 실행 종료
            return;
        }

        // card 중심
        float cardCenter = content.InverseTransformPoint(card.TransformPoint(card.rect.center)).y;
        // 오프셋 시작 위
        float offsetFromTop = content.rect.yMax - cardCenter - viewport.rect.height * 0.5f;
        // 두루마리 세로 정규화 위치에 1 빼기 01 제한 설정
        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offsetFromTop / scrollableHeight);
    }

    /// <summary>
    /// 항목 꺼내기 위 열기
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    private void OpenEntryPopUp(int id)
    {
        // 스테이지목록
        StageProgression stages = GameManager.Instance.Stages;
        if (stages.CanEnter(id))
        {
            _entryPopUp.Show(id, stages.GetStageName(id));
        }
    }

    // 설정 Pop 위 열기
    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
