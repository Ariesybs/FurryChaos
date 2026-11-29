using System;

public static class MatchSettlementRules
{
    public static int CalculateShare(int cargo, int reward, int ransomPerPlayer, int free, int aboard, int captured, out int ransom)
    {
        var leftBehind = free + captured;
        var participants = aboard + leftBehind;
        ransom = ransomPerPlayer * leftBehind;
        var net = aboard > 0 ? Math.Max(0, cargo + reward - ransom) : 0;
        return participants > 0 ? net / participants : 0;
    }
}
