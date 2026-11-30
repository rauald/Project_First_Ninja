using UnityEngine;
using UnityEngine.Events;

public sealed class PoolObject : MonoBehaviour, IPoolable
{
    // 시점 대여
    [SerializeField] private UnityEvent _onRent;
    // 시점 반환
    [SerializeField] private UnityEvent _onReturn;

    // 풀 대여 시 상태 초기화
    public void OnRent()
    {
        _onRent?.Invoke();
    }

    // 풀 반납 시 상태 정리
    public void OnReturn()
    {
        _onReturn?.Invoke();
    }
}
