using System;

public sealed class ShopService
{
    // 은자
    private const int SILVER = 0;
    // 금자
    private const int GOLD = 1;
    // 최대 교환 REPETITIONS
    private const int MAX_EXCHANGE_REPETITIONS = 100;
    // 저장 오류
    private const string SAVE_ERROR = "저장하지 못했습니다. 다시 시도해 주세요.";
    // 데이터
    private readonly SaveLoadData _data;
    // 저장 콜백
    private readonly Func<bool> _save;
    // prices
    private readonly ShopPriceTable _prices;
    // 일반 풀
    private readonly ShopDrawPool _normalPool;
    // premium 풀
    private readonly ShopDrawPool _premiumPool;
    // 무작위
    private readonly Random _random = new();

    /// <summary>
    /// 상점 서비스 초기화
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="getTable">
    /// 조회 표 콜백
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public ShopService(SaveLoadData data, Func<string, CsvTable> getTable, Func<bool> save)
    {
        // 데이터에 데이터 설정
        _data = data;
        // 저장에 저장 설정
        _save = save;
        // 장비
        CsvTable equipment = getTable("EquipData");
        // prices에 상점 가격 표 생성 설정
        _prices = new ShopPriceTable(getTable("DefaultData"));
        // 일반 풀에 상점 뽑기 풀 생성 설정
        _normalPool = new ShopDrawPool(getTable("EquipNomalGacha"), equipment);
        // premium 풀에 상점 뽑기 풀 생성 설정
        _premiumPool = new ShopDrawPool(getTable("EquipSpecialGacha"), equipment);
    }

    /// <summary>
    /// 뽑기 비용 조회
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 뽑기 비용
    /// </returns>
    public long GetDrawCost(bool isPremium, int count) => _prices.GetDrawCost(isPremium, count);

    /// <summary>
    /// 교환 비용 조회
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 교환 비용
    /// </returns>
    public long GetExchangeCost(int count) => _prices.GetExchangeCost(count);

    /// <summary>
    /// 교환 비용 조회
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="repetitions">
    /// 반복횟수
    /// </param>
    /// <returns>
    /// 교환 비용
    /// </returns>
    public long GetExchangeCost(int count, int repetitions)
    {
        // 상품 비용
        long offerCost = GetExchangeCost(count);
        if (repetitions < 1 || repetitions > MAX_EXCHANGE_REPETITIONS ||
            offerCost > long.MaxValue / repetitions)
        {
            return 0;
        }

        return offerCost * repetitions;
    }

    /// <summary>
    /// 최대 교환 반복횟수 조회
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 최대 교환 반복횟수
    /// </returns>
    public int GetMaxExchangeRepetitions(int count)
    {
        // 상품 비용
        long offerCost = GetExchangeCost(count);
        // 은자
        long silver = FindCurrency(SILVER)?.Amount ?? 0;
        return offerCost > 0 ? (int)Math.Min(MAX_EXCHANGE_REPETITIONS, Math.Max(0, silver) / offerCost) : 0;
    }

    /// <summary>
    /// 확률 조회
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <returns>
    /// 확률
    /// </returns>
    public (int Id, decimal Probability)[] GetOdds(bool isPremium) => GetPool(isPremium).GetOdds();

    /// <summary>
    /// 풀 조회
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <returns>
    /// 풀
    /// </returns>
    private ShopDrawPool GetPool(bool isPremium) => isPremium ? _premiumPool : _normalPool;

    /// <summary>
    /// 뽑기 시도
    /// </summary>
    /// <param name="isPremium">
    /// 고급 여부
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="results">
    /// 결과목록 배열 출력
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 뽑기 성공 여부
    /// </returns>
    public bool TryDraw(bool isPremium, int count, out int[] results, out string message)
    {
        // results에 빈값 배열 설정
        results = Array.Empty<int>();
        // 재화
        int currency = isPremium ? GOLD : SILVER;
        // 비용
        long cost = GetDrawCost(isPremium, count);
        // 반대 Payment 조회 시도 확인
        // payment 추출 값
        if (!TryGetPayment(currency, cost, out var payment, out message))
        {
            // 거짓 반환
            return false;
        }

        // 풀
        ShopDrawPool pool = GetPool(isPremium);
        // 시작 인덱스
        int startIndex = _data.Equipment.Count;
        // ID목록
        int[] ids = new int[count];
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // ID
            int id = pool.Draw(_random);
            // 장비 장비 인스턴스 데이터 생성 추가
            _data.Equipment.Add(new EquipmentInstanceData { DefinitionId = id, Level = 1, Rank = 0 });
            // ID목록 항목에 ID 설정
            ids[i] = id;
        }

        // payment 수량에서 비용 차감
        payment.Amount -= cost;
        // 반대 저장 확인
        if (!_save())
        {
            // payment 수량에 비용 추가
            payment.Amount += cost;
            // 범위 제거
            _data.Equipment.RemoveRange(startIndex, count);
            // 메시지에 저장 오류 설정
            message = SAVE_ERROR;
            // 거짓 반환
            return false;
        }

        // results에 ID목록 설정
        results = ids;
        // 참 반환
        return true;
    }

    /// <summary>
    /// 교환 시도
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 교환 성공 여부
    /// </returns>
    public bool TryExchange(int count, out string message) => TryExchange(count, 1, out message);

    /// <summary>
    /// 교환 시도
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="repetitions">
    /// 반복횟수
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 교환 성공 여부
    /// </returns>
    public bool TryExchange(int count, int repetitions, out string message)
    {
        // 비용
        long cost = GetExchangeCost(count, repetitions);
        // 반대 Payment 조회 시도 확인
        // payment 추출 값
        if (!TryGetPayment(SILVER, cost, out var payment, out message))
        {
            // 거짓 반환
            return false;
        }

        // 금자 수량
        int goldAmount = count * repetitions;
        // 금자
        CharacterMaterialData gold = FindCurrency(GOLD);
        // 금자 다름 빈 참조 그리고 금자 수량 초과 계산값 빼기
        // 계산값 확인
        if (gold != null && gold.Amount > long.MaxValue - goldAmount)
        {
            // 메시지에 문자열 설정
            message = "보유할 수 있는 금자 한도를 초과합니다.";
            // 거짓 반환
            return false;
        }

        // New 여부
        bool isNew = gold == null;
        // 여부 New 확인
        if (isNew)
        {
            // 금자에 캐릭터 머티리얼 데이터 생성 설정
            gold = new CharacterMaterialData { ItemType = 0, DetailType = GOLD };
            // 캐릭터 재료목록 금자 추가
            _data.CharacterMaterials.Add(gold);
        }

        // payment 수량에서 비용 차감
        payment.Amount -= cost;
        // 금자 수량에 금자 수량 추가
        gold.Amount += goldAmount;
        // 반대 저장 확인
        if (!_save())
        {
            // payment 수량에 비용 추가
            payment.Amount += cost;
            // 금자 수량에서 금자 수량 차감
            gold.Amount -= goldAmount;
            // 여부 New 확인
            if (isNew)
            {
                // 캐릭터 재료목록 금자 제거
                _data.CharacterMaterials.Remove(gold);
            }

            // 메시지에 저장 오류 설정
            message = SAVE_ERROR;
            // 거짓 반환
            return false;
        }

        // 메시지에 식의 값 설정
        message = $"금자 {goldAmount:N0}개를 교환했습니다.";
        // 참 반환
        return true;
    }

    /// <summary>
    /// 재화 찾기
    /// </summary>
    /// <param name="detailType">
    /// 상세 유형
    /// </param>
    /// <returns>
    /// 재화
    /// </returns>
    private CharacterMaterialData FindCurrency(int detailType)
    {
        // 아이템 입력
        return _data.CharacterMaterials.Find(item => item.ItemType == 0 && item.DetailType == detailType);
    }

    /// <summary>
    /// 지불액 조회 시도
    /// </summary>
    /// <param name="currency">
    /// 재화
    /// </param>
    /// <param name="cost">
    /// 비용
    /// </param>
    /// <param name="payment">
    /// 지불액 출력
    /// </param>
    /// <param name="message">
    /// 메시지 출력
    /// </param>
    /// <returns>
    /// 조회 지불액 성공 여부
    /// </returns>
    private bool TryGetPayment(int currency, long cost, out CharacterMaterialData payment, out string message)
    {
        // payment에 재화 찾기 설정
        payment = FindCurrency(currency);
        // 비용 이하 0 확인
        if (cost <= 0)
        {
            // 메시지에 문자열 설정
            message = "가격이 설정되지 않았습니다.";
            // 거짓 반환
            return false;
        }

        // payment 같음 빈 참조 또는 payment 수량
        // 미만 비용 확인
        if (payment == null || payment.Amount < cost)
        {
            // 메시지에 재화 같음 금자에 따라 값 선택 설정
            message = currency == GOLD ? "금자가 부족합니다." : "은자가 부족합니다.";
            // 거짓 반환
            return false;
        }

        // 메시지에 빈값 설정
        message = string.Empty;
        // 참 반환
        return true;
    }
}
