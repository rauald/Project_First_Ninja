using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopDrawController : MonoBehaviour
{
    // 뽑기 버튼목록
    [SerializeField] private Button[] _drawButtons;
    // skip 애니메이션 Toggles 배열
    [SerializeField] private Toggle[] _skipAnimationToggles;
    // 뽑기 표시
    [SerializeField] private ShopDrawPresentation _drawPresentation;
    // Skip 애니메이션 여부
    private bool _isSkipAnimation;

    // 현재 상점 데이터 서비스
    private ShopService Shop => GameManager.Instance.Shop;
    // 거래 이후 상점을 갱신할 동작
    private System.Action _refreshShop;
    // 확률 팝업 닫기 동작
    private System.Action _closeOdds;

    /// <summary>
    /// 뽑기 버튼과 건너뛰기 설정을 연결한다.
    /// </summary>
    /// <param name="refreshShop">뽑기 후 화면 갱신</param>
    /// <param name="closeOdds">확률 팝업 닫기</param>
    public void Initialize(System.Action refreshShop, System.Action closeOdds)
    {
        // 뽑기 성공 후 갱신할 동작
        _refreshShop = refreshShop;
        // 확률표를 닫을 동작
        _closeOdds = closeOdds;
        // 뽑기 상품 버튼을 순회한다.
        for (int i = 0; i < _drawButtons.Length; i++)
        {
            // 앞의 두 상품은 고급 뽑기다.
            bool isPremium = i < 2;
            // 상품 순서에 맞는 뽑기 횟수
            int count = i % 2 == 0 ? 1 : 10;
            // 클릭 시 뽑기를 요청한다.
            _drawButtons[i].onClick.AddListener(() => RequestDraw(isPremium, count));
        }

        // 연출 생략 토글을 순회한다.
        foreach (Toggle toggle in _skipAnimationToggles)
        {
            // 모든 토글을 같은 상태로 맞춘다.
            toggle.onValueChanged.AddListener(SetSkipAnimation);
        }
        // 연출 생략을 기본 해제한다.
        SetSkipAnimation(false);
        // 결과의 재시도 버튼을 연결한다.
        _drawPresentation.SetRetryAction(RequestDraw);
    }

    // 현재 뽑기 연출과 결과를 닫는다.
    public void Close() => _drawPresentation.Close();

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
        _closeOdds();
        // 상점 갱신
        _refreshShop();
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
}
