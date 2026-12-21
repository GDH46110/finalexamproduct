namespace finalexamproduct.Models
{
    public class PlayerRankRecord
    {
        public string Name { get; set; } = string.Empty;
        public int Wins { get; set; }
        public int BestMoves { get; set; }
        public DateTime LastPlayed { get; set; } = DateTime.Now;
    }

    public class MatchRecord
    {
        public string Winner { get; set; } = string.Empty;
        public string Loser { get; set; } = string.Empty;
        public string Mode { get; set; } = string.Empty;
        public int TotalMoves { get; set; }
        public string FirstPlayer { get; set; } = string.Empty;
        public DateTime PlayedAt { get; set; } = DateTime.Now;
    }

    public class MoraResult
    {
        public int YourChoice { get; set; }
        public string YourSymbol { get; set; } = string.Empty;
        public int ComputerChoice { get; set; }
        public string ComputerSymbol { get; set; } = string.Empty;
        public string Winner { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int YourMoraScore { get; set; }
        public int ComMoraScore { get; set; }
    }

    public class RecordWinRequest
    {
        public string WinnerName { get; set; } = string.Empty;
        public string LoserName { get; set; } = string.Empty;
        public string Mode { get; set; } = "PvE";
        public int TotalMoves { get; set; }
        public string FirstPlayer { get; set; } = string.Empty;
    }

    public class Connect6DashboardViewModel
    {
        public int YourMoraScore { get; set; }
        public int ComMoraScore { get; set; }
        public int PlayerGameWins { get; set; }
        public int ComGameWins { get; set; }
        public Dictionary<int, string> RankingDict { get; set; } = new();
        public List<PlayerRankRecord> DetailedRankings { get; set; } = new();
        public List<MatchRecord> RecentMatches { get; set; } = new();
    }
}
