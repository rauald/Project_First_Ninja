using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopWindow : MonoBehaviour, IWindowable
{
    // 교환 COUNTS 배열
    private static readonly int[] EXCHANGE_COUNTS = { 1, 10, 100 };

    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
    // 뽑기 버튼목록
    [SerializeField] private Button[] _drawButtons;
    // 확률 버튼목록
    [SerializeField] private Button[] _oddsButtons;
    // 교환 버튼목록
    [SerializeField] private Button[] _exchangeButtons;
    // 교환 팝업
    [SerializeField] private GameObject _exchangePopup;
    // 교환 Quantity
    [SerializeField] private TextMeshProUGUI _exchangeQuantity;
    // 교환 Summary
    [SerializeField] private TextMeshProUGUI _exchangeSummary;
    // 교환 최소
    [SerializeField] private Button _exchangeMin;
    // 교환 Decrease
    [SerializeField] private Button _exchangeDecrease;
    // 교환 Increase
    [SerializeField] private Button _exchangeIncrease;
    // 교환 최대
    [SerializeField] private Button _exchangeMax;
    // 교환 확인
    [SerializeField] private Button _exchangeConfirm;
    // 교환 Cancel
    [SerializeField] private Button _exchangeCancel;
    // skip 애니메이션 Toggles 배열
    [SerializeField] private Toggle[] _skipAnimationToggles;
    // 모달
    [SerializeField] private GameObject _modal;
    // 모달 제목
    [SerializeField] private TextMeshProUGUI _modalTitle;
    // 확률 두루마리
    [SerializeField] private ScrollRect _oddsScroll;
    // 확률 Headings 배열
    [SerializeField] private RectTransform[] _oddsHeadings;
    // 닫기
    [SerializeField] private Button _close;
    // 뽑기 표시
    [SerializeField] private ShopDrawPresentation _drawPresentation;
    // 장비 Art
    [SerializeField] private EquipmentIconCatalog _equipmentArt;
    // 상품 Prices 배열
    [Tooltip("이미지로 제목을 표시하는 버튼의 가격을 뽑기, 교환 순서로 연결합니다.")]
    [SerializeField] private TextMeshProUGUI[] _offerPrices;

    // 확률 행목록
    private readonly List<(RectTransform Row, Image Icon, TextMeshProUGUI Name, TextMeshProUGUI Probability)> _oddsRows = new();
    // 교환 상품
    private int _exchangeOffer;
    // 교환 Repetitions
    private int _exchangeRepetitions;
    // Skip 애니메이션 여부
    private bool _isSkipAnimation;
    // 상점
    private ShopService Shop => GameManager.Instance.Shop;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // 반복인덱스 미만 뽑기 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _drawButtons.Length; i++)
        {
            // Premium 여부
            bool isPremium = i < 2;
            // 개수
            int count = i % 2 == 0 ? 1 : 10;
            // 리스너 추가
            _drawButtons[i].onClick.AddListener(() => RequestDraw(isPremium, count));
        }

        // 리스너 추가
        _oddsButtons[0].onClick.AddListener(() => ShowOdds(true));
        // 리스너 추가
        _oddsButtons[1].onClick.AddListener(() => ShowOdds(false));
        // 반복인덱스 미만 교환 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _exchangeButtons.Length; i++)
        {
            // 개수
            int count = EXCHANGE_COUNTS[i];
            // 리스너 추가
            _exchangeButtons[i].onClick.AddListener(() => OpenExchange(count));
        }

        // 리스너 추가
        _exchangeMin.onClick.AddListener(() => SetExchangeRepetitions(1));
        // 리스너 추가
        _exchangeDecrease.onClick.AddListener(() => SetExchangeRepetitions(_exchangeRepetitions - 1));
        // 리스너 추가
        _exchangeIncrease.onClick.AddListener(() => SetExchangeRepetitions(_exchangeRepetitions + 1));
        // 리스너 추가
        _exchangeMax.onClick.AddListener(() => SetExchangeRepetitions(Shop.GetMaxExchangeRepetitions(_exchangeOffer)));
        // 리스너 추가
        _exchangeConfirm.onClick.AddListener(ConfirmExchange);
        // 리스너 추가
        _exchangeCancel.onClick.AddListener(CloseExchange);
        // 전환 순회 항목
        foreach (Toggle toggle in _skipAnimationToggles)
        {
            // 리스너 추가
            toggle.onValueChanged.AddListener(SetSkipAnimation);
        }
        // Skip 애니메이션 설정
        SetSkipAnimation(false);

        // 리스너 추가
        _close.onClick.AddListener(CloseModal);
        // 재시도 동작 설정
        _drawPresentation.SetRetryAction(RequestDraw);
    }

    // 상점 창 비활성화 처리
    private void OnDisable()
    {
        CloseExchange();
        CloseModal();
        _drawPresentation.Close();
    }

    // 화면 초기화
    public void ResetUI()
    {
        UIManager.Instance.PopUp.Close();
        CloseExchange();
        CloseModal();
        RefreshShop();
    }

    // 상점 갱신
    private void RefreshShop()
    {
        // 재화 Labels 연결
        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 은자 문구에 재화 표시형식 표시형식변환 설정
        _silver.text = CurrencyFormatter.Format(characters.GetAmount(0, 0));
        // 금자 문구에 재화 표시형식 표시형식변환 설정
        _gold.text = CurrencyFormatter.Format(characters.GetAmount(0, 1));
        // 반복인덱스 미만 뽑기 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _drawButtons.Length; i++)
        {
            // Premium 여부
            bool isPremium = i < 2;
            // 개수
            int count = i % 2 == 0 ? 1 : 10;
            // 상품 설정
            SetOffer(_drawButtons[i], _offerPrices[i], Shop.GetDrawCost(isPremium, count));
        }

        // 반복인덱스 미만 교환 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _exchangeButtons.Length; i++)
        {
            // 개수
            int count = EXCHANGE_COUNTS[i];
            // 상품 설정
            SetOffer(_exchangeButtons[i], _offerPrices[_drawButtons.Length + i],
                // 교환 비용 조회 인수 전달
                Shop.GetExchangeCost(count));
        }
    }

    /// <summary>
    /// 상품 설정
    /// </summary>
    /// <param name="button">
    /// 버튼
    /// </param>
    /// <param name="priceLabel">
    /// 가격 문구
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    private static void SetOffer(Button button, TextMeshProUGUI priceLabel, long cost)
    {
        button.interactable = cost > 0;
        priceLabel.text = cost > 0 ? $"{cost:N0}" : "가격 미설정";
    }

    /// <summary>
    /// 요청 뽑기
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void RequestDraw(bool isPremium, int count)
    {
        // 뽑기 표시 여부 Playing 확인
        if (_drawPresentation.IsPlaying)
        {
            // 함수 실행 종료
            return;
        }

        // 재화
        string currency = isPremium ? "금자" : "은자";
        // 모드
        string mode = isPremium ? "고급 뽑기" : "일반 뽑기";
        // 선택지 표시
        UIManager.Instance.PopUp.ShowChoice(
            // 식의 값 인수 전달
            $"{mode} {count}회\n{Shop.GetDrawCost(isPremium, count):N0} {currency}를 사용하시겠습니까?",
            // 식의 값 인수 전달
            () => DrawEquipment(isPremium, count));
    }

    /// <summary>
    /// 장비 추첨
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void DrawEquipment(bool isPremium, int count)
    {
        // 뽑기 표시 여부 Playing 확인
        if (_drawPresentation.IsPlaying)
        {
            // 함수 실행 종료
            return;
        }

        // 반대 뽑기 시도 확인
        // results 추출 값
        // 메시지 추출 값
        if (!Shop.TryDraw(isPremium, count, out int[] results, out string message))
        {
            // 알림 표시
            UIManager.Instance.PopUp.ShowNotice(message);
            // 함수 실행 종료
            return;
        }

        // 모달 닫기
        CloseModal();
        // 상점 갱신
        RefreshShop();
        // 뽑기 표시 재생
        _drawPresentation.Play(isPremium, results, GameManager.Instance.Equipment.Definitions, _isSkipAnimation);
    }

    /// <summary>
    /// 건너뛰기 애니메이션 설정
    /// </summary>
    /// <param name="isSkipAnimation">
    /// 건너뛰기 애니메이션 여부
    /// </param>
    private void SetSkipAnimation(bool isSkipAnimation)
    {
        _isSkipAnimation = isSkipAnimation;
        // 전환 순회 항목
        foreach (Toggle toggle in _skipAnimationToggles)
        {
            toggle.SetIsOnWithoutNotify(isSkipAnimation);
        }
    }

    /// <summary>
    /// 교환 열기
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    private void OpenExchange(int count)
    {
        _exchangeOffer = count;
        SetExchangeRepetitions(1);
        _exchangePopup.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(_exchangeCancel.gameObject);
    }

    /// <summary>
    /// 교환 반복횟수 설정
    /// </summary>
    /// <param name="repetitions">
    /// 반복횟수
    /// </param>
    private void SetExchangeRepetitions(int repetitions)
    {
        // 최대
        int max = Shop.GetMaxExchangeRepetitions(_exchangeOffer);
        // 교환 Repetitions에 제한 설정
        _exchangeRepetitions = Mathf.Clamp(repetitions, 1, Mathf.Max(1, max));
        // 비용
        long cost = Shop.GetExchangeCost(_exchangeOffer, _exchangeRepetitions);
        // 교환 Quantity 문구에 문자열 변환 설정
        _exchangeQuantity.text = _exchangeRepetitions.ToString();
        // 교환 Summary 문구에 최대 초과 0에 따라 값
        // 선택 설정
        _exchangeSummary.text = max > 0
            // 조건이 참일 때 사용할 값
            ? $"은자 {cost:N0} → 금자 {_exchangeOffer * _exchangeRepetitions:N0}개"
            // 조건이 거짓일 때 사용할 값
            : "은자가 부족합니다.";
        // 교환 최소 interactable에 교환
        // Decrease interactable 설정값 교환
        // Repetitions 초과 1 설정
        _exchangeMin.interactable = _exchangeDecrease.interactable = _exchangeRepetitions > 1;
        // 교환 Increase interactable에 교환
        // 최대 interactable 설정값 교환
        // Repetitions 미만 최대 설정
        _exchangeIncrease.interactable = _exchangeMax.interactable = _exchangeRepetitions < max;
        // 교환 확인 interactable에 최대 초과 0 설정
        _exchangeConfirm.interactable = max > 0;
    }

    // 확인 교환
    private void ConfirmExchange()
    {
        CloseExchange();
        // 메시지 추출 값
        Shop.TryExchange(_exchangeOffer, _exchangeRepetitions, out string message);
        RefreshShop();
        UIManager.Instance.PopUp.ShowNotice(message);
    }

    // 교환 닫기
    private void CloseExchange()
    {
        _exchangePopup.SetActive(false);
    }

    /// <summary>
    /// 확률 표시
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    private void ShowOdds(bool isPremium)
    {
        // 확률 행목록 개수 같음 0 확인
        if (_oddsRows.Count == 0)
        {
            // 행 순회 항목
            foreach (RectTransform row in _oddsScroll.content)
            {
                // probability 트랜스폼
                Transform probability = row.Find("Probability");
                // probability 다름 빈 참조 확인
                if (probability != null)
                {
                    // 확률 행목록 여러 값을 묶음 추가
                    _oddsRows.Add((row, row.Find("Icon").GetComponent<Image>(),
                        //  컴포넌트 조회 인수 전달
                        row.Find("Name").GetComponent<TextMeshProUGUI>(), probability.GetComponent<TextMeshProUGUI>()));
                }
            }
        }

        // 확률
        // 항목 입력
        // 항목 입력
        var odds = Shop.GetOdds(isPremium).ToDictionary(entry => entry.Id, entry => entry.Probability);
        // 장비
        CsvTable equipment = GameManager.Instance.Equipment.Definitions;
        // ID목록
        // ID 입력
        int[] ids = equipment.GetIds().OrderBy(id => id).ToArray();
        // 인덱스
        int index = 0;
        // 위
        float top = 0f;
        // 그룹 미만 확률 Headings 길이 동안 반복
        // 그룹
        for (int group = 0; group < _oddsHeadings.Length; group++)
        {
            // heading
            RectTransform heading = _oddsHeadings[group];
            // heading anchored 위치에 벡터 2 아래
            // 곱하기 위 설정
            heading.anchoredPosition = Vector2.down * top;
            // 위에 크기 프레임경과시간 세로 추가
            top += heading.sizeDelta.y;
            // ID 순회 항목
            foreach (int id in ids)
            {
                // 장비 정수 열 조회 다름 그룹 확인
                if (equipment.GetInt(id, 2) != group)
                {
                    // 다음 반복 항목으로 이동
                    continue;
                }

                // 식의 값에 확률 행목록 항목 설정
                // 행 추출 값
                // 아이콘 추출 값
                // 이름 추출 값
                // 확률 추출 값
                var (row, icon, name, chance) = _oddsRows[index++];
                // 행 anchored 위치에 벡터 2 아래 곱하기 위
                // 설정
                row.anchoredPosition = Vector2.down * top;
                // 위에 크기 프레임경과시간 세로 추가
                top += row.sizeDelta.y;
                // 아이콘 스프라이트에 아이콘 조회 설정
                icon.sprite = _equipmentArt.GetIcon(id);
                // 이름 문구에 장비 문자열 열 조회 설정
                name.text = equipment.GetString(id, 0);
                // 확률 문구에 식의 값 설정
                chance.text = $"{odds.GetValueOrDefault(id):0.###%}";
                // 게임 객체 활성화
                row.gameObject.SetActive(true);
            }
        }

        // 반복인덱스 미만 확률 행목록 개수 동안 반복
        // 반복인덱스
        for (int i = index; i < _oddsRows.Count; i++)
        {
            // 게임 객체 비활성화
            _oddsRows[i].Row.gameObject.SetActive(false);
        }

        // 크기 With 현재 Anchors 설정
        _oddsScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, top);
        // 모달 제목 문구에 여부 Premium에 따라 값 선택
        // 설정
        _modalTitle.text = isPremium ? "고급 뽑기 확률" : "일반 뽑기 확률";
        // 게임 객체 활성화
        _oddsScroll.gameObject.SetActive(true);
        // 모달 활성화
        _modal.SetActive(true);
        // 이동 중지
        _oddsScroll.StopMovement();
        // 확률 두루마리 세로 정규화 위치에 1 설정
        _oddsScroll.verticalNormalizedPosition = 1f;
    }
    // 설정 열기
    public void OpenSettings()
    {
        UIManager.Instance.PopUp.Open(PopUpType.Settings);
    }

    // 모달 닫기
    private void CloseModal()
    {
        _modal.SetActive(false);
    }
}
