using UnityEngine;

public sealed class StageEntryPopUp : MonoBehaviour
{
    /// <summary>
    /// 스테이지 항목 꺼내기 위 표시
    /// </summary>
    /// <param name="stageId">
    /// 스테이지 ID
    /// </param>
    /// <param name="stageName">
    /// 스테이지 이름
    /// </param>
    public void Show(int stageId, string stageName)
    {
        // 선택지 표시
        UIManager.Instance.PopUp.ShowChoice($"{stageId}. {stageName}\n입장하시겠습니까?", () =>
        {
            // Enter 스테이지 시도 확인
            if (GameManager.Instance.TryEnterStage(stageId))
            {
                // 소리 매니저 인스턴스 존재 시 확인 재생
                SoundManager.Instance?.PlayConfirm();
                // 함수 실행 종료
                return;
            }

            // 알림 표시
            UIManager.Instance.PopUp.ShowNotice("입장할 수 없습니다.");
        // 이어진 식을 마무리
        });
    }
}
