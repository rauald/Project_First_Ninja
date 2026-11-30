using System;
using System.Collections.Generic;
using UnityEngine;

// 재사용 가능한 오브젝트와 대여 상태를 관리한다.
public sealed class ObjectPool<T> where T : Component
{
    // 생성 콜백
    private readonly Func<Transform, T> _create;
    // 루트 트랜스폼
    private readonly Transform _root;
    // 사용가능
    private readonly Stack<T> _available = new();
    // 대여중
    private readonly HashSet<T> _rented = new();

    /// <summary>
    /// 객체 풀 초기화
    /// </summary>
    /// <param name="create">
    /// 생성 콜백
    /// </param>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    internal ObjectPool(Func<Transform, T> create, Transform root)
    {
        _create = create;
        _root = root;
    }

    // 사용가능 개수
    public int AvailableCount => _available.Count;
    // 대여중 개수
    public int RentedCount => _rented.Count;

    // 전투 시작 전에 목표 수량까지 생성해 비활성화한다.
    /// <summary>
    /// 객체 풀 사전생성
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    public void Prewarm(int count)
    {
        while (_available.Count + _rented.Count < count)
        {
            _available.Push(Create());
        }
    }

    // 재사용 가능한 인스턴스가 모두 사용 중일 때만
    // 추가한다.
    /// <summary>
    /// 객체 풀 대여
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="rotation">
    /// 회전
    /// </param>
    /// <returns>
    /// 객체 풀 대여 결과
    /// </returns>
    public T Rent(Vector3 position, Quaternion rotation)
    {
        // 아이템
        T item = null;
        // 사용가능 개수 초과 0 그리고 아이템 같음 빈 참조
        // 동안 반복
        while (_available.Count > 0 && item == null)
        {
            // 아이템에 사용가능 꺼내기 설정
            item = _available.Pop();
        }
        // 아이템 같음 빈 참조 확인
        if (item == null)
        {
            // 아이템에 생성 설정
            item = Create();
        }

        // 위치 And 회전 설정
        item.transform.SetPositionAndRotation(position, rotation);
        // 대여중 아이템 추가
        _rented.Add(item);
        // 계산값 연산 계산값 존재 시 대여 이벤트처리
        (item as IPoolable)?.OnRent();
        // 게임 객체 활성화
        item.gameObject.SetActive(true);
        // 아이템 반환
        return item;
    }

    // 다른 풀의 객체나 두 번 반납하는 호출을 거부한다.
    /// <summary>
    /// 객체 풀 반환
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    public void Return(T item)
    {
        if (item == null || !_rented.Remove(item))
        {
            throw new InvalidOperationException("이 풀에서 대여한 오브젝트만 한 번 반납할 수 있습니다.");
        }

        Store(item);
    }

    // 재도전 전에 현재 대여분을 모두 회수한다.
    // 전체 반환
    public void ReturnAll()
    {
        // 아이템 순회 항목
        foreach (T item in _rented)
        {
            if (item != null)
            {
                Store(item);
            }
        }
        _rented.Clear();
    }

    /// <summary>
    /// 객체 풀 생성
    /// </summary>
    /// <returns>
    /// 객체 풀 생성 결과
    /// </returns>
    private T Create()
    {
        // 생성 결과
        T item = _create(_root);
        item.gameObject.SetActive(false);
        return item;
    }

    /// <summary>
    /// 객체 풀 보관
    /// </summary>
    /// <param name="item">
    /// 아이템
    /// </param>
    private void Store(T item)
    {
        (item as IPoolable)?.OnReturn();
        item.gameObject.SetActive(false);
        _available.Push(item);
    }
}
