internal sealed class BattleResult
{
    // 종료상태 여부
    public bool IsFinished { get; private set; }
    // 승리 여부
    private bool _isVictory;
    // Settled 여부
    private bool _isSettled;

    // 전투 결과 초기화
    public void Reset() => IsFinished = _isVictory = _isSettled = false;

    /// <summary>
    /// 전투 결과 종료
    /// </summary>
    /// <param name="isVictory">
    /// 승리 여부
    /// </param>
    public void Finish(bool isVictory)
    {
        IsFinished = true;
        _isVictory = isVictory;
    }

    /// <summary>
    /// 재시도 Settlement
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    /// <param name="hud">
    /// 전투화면
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <param name="kills">
    /// 처치수
    /// </param>
    /// <param name="silver">
    /// 은자
    /// </param>
    /// <param name="gold">
    /// 금자
    /// </param>
    public void RetrySettlement(GameManager game, BattleHud hud, int stage, int kills, long silver, long gold)
    {
        // 반대 여부 종료상태 또는 여부 Settled 확인
        if (!IsFinished || _isSettled)
        {
            // 함수 실행 종료
            return;
        }

        // 여부 Settled에 정산 전투 시도 설정
        // settled 은자 추출 값
        // settled 금자 추출 값
        _isSettled = game.TrySettleBattle(_isVictory, silver, gold, out long settledSilver, out long settledGold);
        // 다음
        int next = GetNextStage(game, stage);
        bool canEnterNext = game.IsDungeonBattle
            ? game.Dungeons.CanEnter(game.ActiveDungeon, next, System.DateTime.Now)
            : next > 0 && game.Stages.CanEnter(next);
        // 결과 표시
        hud.ShowResult(_isVictory, kills, _isSettled ? settledSilver : silver, _isSettled ? settledGold : gold,
            // 여부 Settled 인수 전달
            _isSettled, _isVictory && canEnterNext,
            _isSettled && _isVictory && game.IsDungeonBattle
                ? game.Dungeons.GetMaterialReward(game.ActiveDungeon, stage) : null);
    }

    /// <summary>
    /// 재도전 시도
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <param name="isNext">
    /// 다음 여부
    /// </param>
    /// <returns>
    /// 재도전 성공 여부
    /// </returns>
    public bool TryReplay(GameManager game, int stage, bool isNext)
    {
        if (!_isSettled || (isNext && !_isVictory))
        {
            return false;
        }

        return game.TryRestartBattle(isNext ? GetNextStage(game, stage) : stage);
    }

    /// <summary>
    /// 끝 로비 During 전투 반환
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    /// <param name="silver">
    /// 은자
    /// </param>
    /// <param name="gold">
    /// 금자
    /// </param>
    /// <returns>
    /// 끝 로비 During 전투 반환 여부
    /// </returns>
    public bool ReturnToLobbyDuringBattle(GameManager game, long silver, long gold)
    {
        // 여부 종료상태 확인
        if (IsFinished)
        {
            // 거짓 반환
            return false;
        }

        if (game.IsDungeonBattle)
        {
            game.StartAsyncLoad(SceneType.Lobby);
            return true;
        }

        // 반대 여부 Settled 확인
        if (!_isSettled)
        {
            // 여부 Settled에 정산 전투 시도 설정
            _isSettled = game.TrySettleBattle(false, silver, gold, out _, out _);
        }
        // 반대 여부 Settled 확인
        if (!_isSettled)
        {
            // 거짓 반환
            return false;
        }

        // Leave 전투
        LeaveBattle(game);
        // 참 반환
        return true;
    }

    /// <summary>
    /// Leave 전투
    /// </summary>
    /// <param name="game">
    /// 게임
    /// </param>
    public void LeaveBattle(GameManager game)
    {
        if (_isSettled)
        {
            game.StartAsyncLoad(SceneType.Lobby);
        }
    }

    private static int GetNextStage(GameManager game, int stage) =>
        game.IsDungeonBattle ? stage + 1 : game.Stages.GetNextStage(stage);
}
