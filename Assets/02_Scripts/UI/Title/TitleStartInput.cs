using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TitleStartInput : MonoBehaviour
{
    // 타이틀 클릭 또는 터치 알림
    public event Action Pressed;

    // 새 클릭 또는 터치를 감지한다.
    private void Update()
    {
        if (Mouse.current?.leftButton.wasPressedThisFrame == true
            || Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true)
        {
            Pressed?.Invoke();
        }
    }
}
