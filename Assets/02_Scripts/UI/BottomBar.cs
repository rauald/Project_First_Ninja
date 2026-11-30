using UnityEngine;

public class BottomBar : MonoBehaviour
{
    // 상점 창 열기
    public void OpenShopWindow()
    {
        UIManager.Instance.PopUp.Close();
        UIManager.Instance.Window.Open(WindowType.Shop);
    }

    // 장비 창 열기
    public void OpenEquipmentWindow()
    {
        UIManager.Instance.PopUp.Close();
        UIManager.Instance.Window.Open(WindowType.Equipment);
    }

    // 로비 창 열기
    public void OpenLobbyWindow()
    {
        UIManager.Instance.PopUp.Close();
        UIManager.Instance.Window.Open(WindowType.Lobby);
    }

    // 캐릭터 창 열기
    public void OpenCharacterWindow()
    {
        UIManager.Instance.PopUp.Close();
        UIManager.Instance.Window.Open(WindowType.Character);
    }

    // 특성 창 열기
    public void OpenTalentWindow()
    {
        UIManager.Instance.PopUp.Close();
        UIManager.Instance.Window.Open(WindowType.Talent);
    }
}
