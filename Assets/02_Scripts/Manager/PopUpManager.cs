using System;
using UnityEngine;

public sealed class PopUpManager : MonoBehaviour
{
    // 팝업 종류별 루트 오브젝트
    [SerializeField] private GameObject[] _popUps = new GameObject[(int)PopUpType.Max];
    // 공용 확인 팝업
    [SerializeField] private ChoicePopUp _choice;
    // 공용 알림 팝업
    [SerializeField] private NoticePopUp _notice;

    // 현재 표시 중인 개별 팝업
    private GameObject _current;

    /// <summary>
    /// 공용 확인 팝업을 연다.
    /// </summary>
    /// <param name="message">확인 안내 문구</param>
    /// <param name="onConfirm">확인 시 실행할 동작</param>
    /// <param name="materials">아이콘과 보유·필요 수량</param>
    public void ShowChoice(string message, Action onConfirm,
        params (Sprite Icon, long Owned, long Required, bool IsCurrency)[] materials)
        => _choice.Show(message, onConfirm, materials);

    /// <summary>
    /// 공용 알림 팝업을 연다.
    /// </summary>
    /// <param name="message">알림 문구</param>
    public void ShowNotice(string message)
    {
        _choice.Clear();
        _notice.Display(message, false);
    }

    /// <summary>
    /// 지정한 종류의 팝업을 연다.
    /// </summary>
    /// <param name="type">열 팝업 종류</param>
    public void Open(PopUpType type)
    {
        // 인덱스
        int index = (int)type;
        // 인덱스 미만 0 또는 인덱스 이상 pop Ups 길이
        // 확인
        if (index < 0 || index >= _popUps.Length)
        {
            // 함수 실행 종료
            return;
        }

        // 팝업
        GameObject popUp = _popUps[index];
        // 팝업 같음 빈 참조 또는 팝업 같음 현재 확인
        if (popUp == null || popUp == _current)
        {
            // 함수 실행 종료
            return;
        }

        // 닫기
        Close();
        // 현재에 팝업 설정
        _current = popUp;
        // 현재 활성화
        _current.SetActive(true);
    }

    // 열려 있는 팝업을 모두 닫는다.
    public void Close()
    {
        _choice.Clear();
        _notice.Close();
        if (_current != null)
        {
            _current.SetActive(false);
        }

        _current = null;
    }
}
