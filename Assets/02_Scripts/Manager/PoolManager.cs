using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PoolManager : Singleton<PoolManager>
{
    // 씬을 넘겨 공유하는 프리팹 풀만 싱글턴에서 보관한다.
    // 풀목록 조회표
    private readonly Dictionary<Component, object> _pools = new();

    /// <summary>
    /// 풀 조회
    /// </summary>
    /// <param name="prefab">
    /// 프리팹
    /// </param>
    /// <returns>
    /// 풀
    /// </returns>
    public ObjectPool<T> GetPool<T>(T prefab) where T : Component, IPoolable
    {
        // 반대 풀목록 프리팹 키 조회 확인
        // 풀 추출 값
        if (!_pools.TryGetValue(prefab, out object pool))
        {
            // 풀에 객체 풀 생성 설정
            // 루트 입력
            pool = new ObjectPool<T>(root =>
            {
                // 인스턴스
                T instance = UnityEngine.Object.Instantiate(prefab, root);
                // 인스턴스 이름에 프리팹 이름 설정
                instance.name = prefab.name;
                // 인스턴스 반환
                return instance;
            // 트랜스폼 처리
            }, transform);
            // 풀목록 프리팹 추가
            _pools.Add(prefab, pool);
        }
        // 풀 타입 변환 반환
        return (ObjectPool<T>)pool;
    }

    // 전투와 UI 풀은 대상 씬의 루트 아래에 두어 씬과
    // 함께 정리한다.
    /// <summary>
    /// 씬 풀 생성
    /// </summary>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    /// <param name="create">
    /// 생성 콜백
    /// </param>
    /// <param name="prewarm">
    /// prewarm
    /// </param>
    /// <returns>
    /// 씬 풀
    /// </returns>
    public ObjectPool<T> CreateScenePool<T>(Transform root, Func<Transform, T> create, int prewarm)
        where T : Component
    {
        // 풀
        var pool = new ObjectPool<T>(create, root);
        pool.Prewarm(prewarm);
        return pool;
    }
}
