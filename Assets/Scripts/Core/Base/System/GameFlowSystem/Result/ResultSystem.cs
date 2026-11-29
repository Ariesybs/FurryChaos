using System.Collections.Generic;

public class ResultSystem : SubSystem
{
    public MatchResult LastResult { get; private set; }

    public ResultSystem(ISystem mainSystem) : base(mainSystem)
    {
    }

    /// <summary>
    /// 服务端：只读取最终权威状态生成结算。
    /// 人均 = max(0, 车上货值 + 合约奖励 − 赎金 × 未上车人数) ÷ 参与人数。
    /// 被捕者也参与平分：赎金是全队共同损失，不能让队友被抓反而使其他人获利。
    /// </summary>
    public List<PlayerResultData> ServerBuildResults(InGameSession session, out int ransomTotal)
    {
        session.CountStatuses(out var free, out var aboard, out var captured);
        var share = MatchSettlementRules.CalculateShare(session.CargoValue, session.ContractReward,
            session.Config.RansomPerPlayer, free, aboard, captured, out ransomTotal);

        var players = session.Players;
        var results = new List<PlayerResultData>(players.Count);
        for (var i = 0; i < players.Count; i++)
        {
            var player = players[i];
            results.Add(new PlayerResultData
            {
                ClientId = player.ClientId,
                PlayerName = player.PlayerName,
                Status = player.Status,
                Share = player.Status == PlayerMatchStatus.Left ? 0 : share
            });
        }

        return results;
    }

    /// <summary>各端进入结算状态时调用，把复制来的结算数据拷贝到本地，并给本机玩家入账。</summary>
    public MatchResult CaptureFromSession(InGameSession session)
    {
        if (session == null)
        {
            return LastResult;
        }

        var result = new MatchResult
        {
            MatchId = session.MatchId,
            Reason = session.EndReason,
            CargoValue = session.CargoValue,
            ContractReward = session.ContractReward,
            RansomTotal = session.RansomTotal
        };

        var localClientId = GameRoot.Instance.GameNet.CurNetId;
        var localShare = 0;
        foreach (var player in session.Results)
        {
            result.Players.Add(player);
            result.HasEscaped |= player.Status == PlayerMatchStatus.Aboard;
            if (player.ClientId == localClientId)
            {
                localShare = player.Share;
            }
        }

        LastResult = result;

        // 本机入账：同一 MatchId 只会成功一次，重复进入结算不会重复发奖
        GameRoot.Instance.GameSave?.TryCreditMatch(result.MatchId, localShare);
        return result;
    }
}