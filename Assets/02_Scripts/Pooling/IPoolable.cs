public interface IPoolable
{
    // 풀 대여 시 상태 초기화
    void OnRent();
    // 풀 반납 시 상태 정리
    void OnReturn();
}
