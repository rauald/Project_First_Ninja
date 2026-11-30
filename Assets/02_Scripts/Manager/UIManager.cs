using UnityEngine;

public sealed class UIManager : Singleton<UIManager>
{
    // 창
    [SerializeField] private WindowManager _window;
    // 팝업
    [SerializeField] private PopUpManager _popUp;

    // 창
    public WindowManager Window => _window;
    // 팝업
    public PopUpManager PopUp => _popUp;
}
