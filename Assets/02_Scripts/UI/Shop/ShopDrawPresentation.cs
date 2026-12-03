using TMPro;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopDrawPresentation : MonoBehaviour, IPointerDownHandler
{
    // SECONDS PER 아이템
    private const float SECONDS_PER_ITEM = 1f;
    // LAND 시간
    private const float LAND_TIME = 0.3f;
    // REVEAL 시간
    private const float REVEAL_TIME = 0.6f;

    // 콘텐츠
    [SerializeField] private RectTransform _content;
    // 안전영역
    [SerializeField] private RectTransform _safeArea;
    // 애니메이션
    [SerializeField] private GameObject _animation;
    // 두루마리
    [SerializeField] private Image _scroll;
    [SerializeField] private ShopScrollTransformation _transformation;
    [SerializeField] private ShopScrollLightning _lightning;
    // 연기
    [SerializeField] private Image _smoke;
    // revealed 아이템
    [SerializeField] private Image _revealedItem;
    // reveal Special Badge
    [SerializeField] private Image _revealSpecialBadge;
    // gray Closed 스프라이트
    [Tooltip("일반 결과 연출에 쓰는 닫힌 회색 두루마리입니다.")]
    [SerializeField] private Sprite _grayClosed;
    // gray 열기 스프라이트
    [Tooltip("일반 결과 연출에 쓰는 펼친 회색 두루마리입니다.")]
    [SerializeField] private Sprite _grayOpen;
    // 금자 Closed 스프라이트
    [Tooltip("특별 결과 연출에 쓰는 닫힌 금색 두루마리입니다.")]
    [SerializeField] private Sprite _goldClosed;
    // 금자 열기 스프라이트
    [Tooltip("특별 결과 연출에 쓰는 펼친 금색 두루마리입니다.")]
    [SerializeField] private Sprite _goldOpen;
    // 장비 Art
    [SerializeField] private EquipmentIconCatalog _equipmentArt;
    // results
    [SerializeField] private GameObject _results;
    // single 아이콘
    [SerializeField] private Image _singleIcon;
    // single Special Badge
    [SerializeField] private Image _singleSpecialBadge;
    // 격자 Icons 배열
    [SerializeField] private Image[] _gridIcons;
    // 격자 Special Badges 배열
    [SerializeField] private Image[] _gridSpecialBadges;
    // 반환
    [SerializeField] private Button _return;
    // 재시도
    [SerializeField] private Button _retry;
    // 오류
    [SerializeField] private TextMeshProUGUI _error;

    // 장비 ID목록
    private int[] _equipmentIds;
    // definitions
    private CsvTable _definitions;
    // 재시도 동작 콜백
    private Action<bool, int> _retryAction;
    // Premium 여부
    private bool _isPremium;
    // 경과시간
    private float _elapsed;
    // 아이템 인덱스
    private int _itemIndex;
    // Special 여부
    private bool _isSpecial;

    // Playing 여부
    public bool IsPlaying { get; private set; }

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        _return.onClick.AddListener(Close);
        _retry.onClick.AddListener(() => _retryAction(_isPremium, _equipmentIds.Length));
    }

    /// <summary>
    /// 재시도 동작 설정
    /// </summary>
    /// <param name="retryAction">
    /// 재시도 동작 콜백
    /// </param>
    public void SetRetryAction(Action<bool, int> retryAction)
    {
        _retryAction = retryAction;
    }

    /// <summary>
    /// 상점 뽑기 표시 재생
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="equipmentIds">
    /// 장비 ID목록
    /// </param>
    /// <param name="definitions">
    /// 정의목록
    /// </param>
    /// <param name="isSkipAnimation">
    /// 건너뛰기 애니메이션 여부
    /// </param>
    public void Play(bool isPremium, int[] equipmentIds, CsvTable definitions, bool isSkipAnimation = false)
    {
        // 여부 Premium에 여부 Premium 설정
        _isPremium = isPremium;
        // 장비 ID목록에 장비 ID목록 설정
        _equipmentIds = equipmentIds;
        // definitions에 definitions 설정
        _definitions = definitions;
        // 경과시간에 0 설정
        _elapsed = 0f;
        // 여부 Playing에 참 설정
        IsPlaying = true;
        // 게임 객체 활성화
        gameObject.SetActive(true);
        // Fit 콘텐츠
        FitContent();
        // results 비활성화
        _results.SetActive(false);
        // 오류 문구에 빈값 설정
        _error.text = string.Empty;
        // 여부 Skip 애니메이션 확인
        if (isSkipAnimation)
        {
            // Results 표시
            ShowResults();
            // 함수 실행 종료
            return;
        }

        // 애니메이션 활성화
        _animation.SetActive(true);
        // Reveal 갱신
        PrepareItem(0);
        UpdateReveal(0f);
    }

    // 상점 뽑기 표시 닫기
    public void Close()
    {
        IsPlaying = false;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 오류 표시
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    public void ShowError(string message)
    {
        _error.text = message;
    }

    /// <summary>
    /// 포인터 누름 처리
    /// </summary>
    /// <param name="eventData">
    /// 이벤트 데이터
    /// </param>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPlaying && eventData.button == PointerEventData.InputButton.Left)
        {
            ShowResults();
        }
    }

    // 상점 뽑기 표시 매 프레임 갱신
    private void Update()
    {
        // Fit 콘텐츠
        FitContent();
        // 반대 여부 Playing 확인
        if (!IsPlaying)
        {
            // 함수 실행 종료
            return;
        }

        // 현재 아이템의 경과 시간을 누적하고 다음 아이템으로 넘긴다.
        _elapsed += Time.unscaledDeltaTime;
        float itemDuration = SECONDS_PER_ITEM + (_isSpecial ? ShopScrollTransformation.DURATION : 0f);
        while (_elapsed >= itemDuration)
        {
            _elapsed -= itemDuration;
            int nextIndex = _itemIndex + 1;
            if (nextIndex >= _equipmentIds.Length)
            {
                ShowResults();
                return;
            }
            PrepareItem(nextIndex);
            itemDuration = SECONDS_PER_ITEM + (_isSpecial ? ShopScrollTransformation.DURATION : 0f);
        }
        UpdateReveal(_elapsed);
    }

    // Fit 콘텐츠
    private void FitContent()
    {
        _content.anchoredPosition = _safeArea.anchoredPosition;
        _content.sizeDelta = _safeArea.sizeDelta;
    }

    /// <summary>
    /// Reveal 갱신
    /// </summary>
    /// <param name="time">
    /// 시간
    /// </param>
    private void UpdateReveal(float time)
    {
        float transformationEnd = LAND_TIME + ShopScrollTransformation.DURATION;
        bool isTransforming = _isSpecial && time >= LAND_TIME && time < transformationEnd;
        _transformation.enabled = isTransforming;
        _lightning.enabled = isTransforming;
        if (isTransforming)
        {
            float transformationTime = time - LAND_TIME;
            _transformation.Render(_grayClosed, _goldClosed, transformationTime);
            _lightning.Render(_transformation.rectTransform, _transformation.GoldRect, transformationTime);
            SetOpacity(_scroll, 0f);
            SetOpacity(_smoke, 0f);
            SetOpacity(_revealedItem, 0f);
            SetOpacity(_revealSpecialBadge, 0f);
            return;
        }

        if (_isSpecial && time >= transformationEnd)
        {
            time = LAND_TIME + (time - transformationEnd);
        }

        // landing
        float landing = Mathf.Clamp01(time / LAND_TIME);
        // opening
        float opening = Mathf.Clamp01((time - LAND_TIME) / (REVEAL_TIME - LAND_TIME));
        // reveal
        float reveal = Mathf.Clamp01((time - REVEAL_TIME) / (SECONDS_PER_ITEM - REVEAL_TIME));
        // Landed 여부
        bool hasLanded = time >= LAND_TIME;
        // 두루마리 스프라이트에 보유 Landed에 따라 값 선택
        // 설정
        _scroll.sprite = hasLanded ? (_isSpecial ? _goldOpen : _grayOpen) : _grayClosed;
        // 두루마리
        RectTransform scroll = _scroll.rectTransform;
        // 두루마리 anchored 위치에 벡터 2 위 곱하기
        // 계산값 곱하기 계산값 설정
        scroll.anchoredPosition = Vector2.up * (_content.rect.height * 0.65f * (1f - landing * landing));
        // 두루마리 로컬 회전에 Euler Quaternion
        // 설정
        scroll.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-26f, 0f, landing));
        // 두루마리 로컬 비율에 벡터 3 생성 설정
        scroll.localScale = new Vector3(hasLanded ? Mathf.Lerp(0.38f, 1f, Mathf.SmoothStep(0f, 1f, opening)) : 0.78f, 1f, 1f);

        // 불투명도 설정
        SetOpacity(_scroll, 1f - Mathf.Clamp01(reveal * 4f));
        // 불투명도 설정
        SetOpacity(_smoke, opening * (1f - reveal));
        // 사각영역 트랜스폼 로컬 비율에 벡터 3 one 곱하기
        // 보간 설정
        _smoke.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.55f, Mathf.Max(opening * 0.62f, reveal));
        // 아이템 불투명도
        float itemOpacity = Mathf.Clamp01(reveal * 3f);
        // 불투명도 설정
        SetOpacity(_revealedItem, itemOpacity);
        // 불투명도 설정
        SetOpacity(_revealSpecialBadge, itemOpacity);
        // 사각영역 트랜스폼 로컬 비율에 벡터 3 one 곱하기
        // 보간 설정
        _revealedItem.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(reveal * 2f));
    }

    private void PrepareItem(int index)
    {
        _itemIndex = index;
        int id = _equipmentIds[index];
        _isSpecial = _definitions.GetInt(id, 2) == 1;
        _revealedItem.sprite = _equipmentArt.GetIcon(id);
        _revealSpecialBadge.gameObject.SetActive(_isSpecial);
    }

    // Results 표시
    private void ShowResults()
    {
        // 여부 Playing에 거짓 설정
        IsPlaying = false;
        // 애니메이션 비활성화
        _animation.SetActive(false);
        // Single 여부
        bool isSingle = _equipmentIds.Length == 1;
        // 게임 객체 활성 상태 설정
        _singleIcon.transform.parent.gameObject.SetActive(isSingle);
        // 게임 객체 활성 상태 설정
        _gridIcons[0].transform.parent.parent.gameObject.SetActive(!isSingle);
        // 여부 Single 확인
        if (isSingle)
        {
            // 결과 아이콘 설정
            SetResultIcon(_singleIcon, _singleSpecialBadge, _equipmentIds[0]);
        }
        // 앞선 조건과 다른 경우
        else
        {
            // 반복인덱스 미만 격자 Icons 길이 동안 반복
            // 반복인덱스
            for (int i = 0; i < _gridIcons.Length; i++)
            {
                // 결과 아이콘 설정
                SetResultIcon(_gridIcons[i], _gridSpecialBadges[i], _equipmentIds[i]);
            }
        }

        // results 활성화
        _results.SetActive(true);
    }

    /// <summary>
    /// 결과 아이콘 설정
    /// </summary>
    /// <param name="icon">
    /// 아이콘
    /// </param>
    /// <param name="specialBadge">
    /// 특수 배지
    /// </param>
    /// <param name="id">
    /// ID
    /// </param>
    private void SetResultIcon(Image icon, Image specialBadge, int id)
    {
        icon.sprite = _equipmentArt.GetIcon(id);
        // Special 여부
        bool isSpecial = _definitions.GetInt(id, 2) == 1;
        specialBadge.gameObject.SetActive(isSpecial);
        icon.transform.parent.GetComponent<Image>().color = isSpecial
            ? new Color(0.84f, 0.60f, 0.20f) : new Color(0.35f, 0.36f, 0.40f);
    }

    /// <summary>
    /// 불투명도 설정
    /// </summary>
    /// <param name="graphic">
    /// graphic
    /// </param>
    /// <param name="opacity">
    /// 불투명도
    /// </param>
    private static void SetOpacity(Graphic graphic, float opacity)
    {
        // 색상
        Color color = graphic.color;
        color.a = opacity;
        graphic.color = color;
    }
}
