using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopOddsPopUp : MonoBehaviour
{
    // 확률 버튼목록
    [SerializeField] private Button[] _oddsButtons;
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
    // 장비 Art
    [SerializeField] private EquipmentIconCatalog _equipmentArt;
    // 확률 행목록
    private readonly List<(RectTransform Row, Image Icon, TextMeshProUGUI Name, TextMeshProUGUI Probability)> _oddsRows = new();

    // 현재 상점 데이터 서비스
    private ShopService Shop => GameManager.Instance.Shop;

    // 확률 안내 버튼을 연결한다.
    public void Initialize()
    {
        _oddsButtons[0].onClick.AddListener(() => ShowOdds(true));
        _oddsButtons[1].onClick.AddListener(() => ShowOdds(false));
        _close.onClick.AddListener(CloseModal);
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

    // 모달 닫기
    public void CloseModal()
    {
        _modal.SetActive(false);
    }
}
