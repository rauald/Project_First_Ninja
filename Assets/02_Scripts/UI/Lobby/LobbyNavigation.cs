using UnityEngine;

public sealed class LobbyNavigation : MonoBehaviour
{
    // 스테이지 선택 화면을 연다.
    public void OpenStageSelect() => UIManager.Instance.Window.Open(WindowType.StageSelect);
}
