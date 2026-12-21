using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using finalexamproduct.Models;

namespace finalexamproduct.Controllers
{
    public class HomeController : Controller
    {
        private static readonly object _lock = new();

        // ===== 融合自 WebApplication7（剪刀石頭布）=====
        static int YourScore = 0;
        static int ComScore = 0;

        // ===== 六子棋對戰總戰績 =====
        static int PlayerGameWins = 0;
        static int ComGameWins = 0;

        // ===== 融合自 WebApplication12（人口排名 -> 六子棋高手排名）=====
        static Dictionary<int, string> PlayerRanking = new()
        {
            { 1, "棋聖阿明（5 勝）" },
            { 2, "六子達人小華（3 勝）" },
            { 3, "新手小美（1 勝）" }
        };

        static Dictionary<string, PlayerRankRecord> PlayerStats = new(StringComparer.OrdinalIgnoreCase)
        {
            ["棋聖阿明"] = new PlayerRankRecord { Name = "棋聖阿明", Wins = 5, BestMoves = 15, LastPlayed = DateTime.Now.AddDays(-2) },
            ["六子達人小華"] = new PlayerRankRecord { Name = "六子達人小華", Wins = 3, BestMoves = 21, LastPlayed = DateTime.Now.AddDays(-1) },
            ["新手小美"] = new PlayerRankRecord { Name = "新手小美", Wins = 1, BestMoves = 29, LastPlayed = DateTime.Now.AddHours(-5) }
        };

        static List<MatchRecord> RecentMatches = new();

        // 保留 WebApplication7 的勝負判定方法
        public string WhoWin(int YouSelect, int ComSelect)
        {
            string winner = "";
            if ((YouSelect == 1) && (ComSelect == 1)) { winner = "沒有人"; }
            if ((YouSelect == 1) && (ComSelect == 2)) { winner = "電腦"; }
            if ((YouSelect == 1) && (ComSelect == 3)) { winner = "你"; }
            if ((YouSelect == 2) && (ComSelect == 1)) { winner = "你"; }
            if ((YouSelect == 2) && (ComSelect == 2)) { winner = "沒有人"; }
            if ((YouSelect == 2) && (ComSelect == 3)) { winner = "電腦"; }
            if ((YouSelect == 3) && (ComSelect == 1)) { winner = "電腦"; }
            if ((YouSelect == 3) && (ComSelect == 2)) { winner = "你"; }
            if ((YouSelect == 3) && (ComSelect == 3)) { winner = "沒有人"; }
            return winner;
        }

        // 保留 WebApplication7 的拳種轉換方法
        public string ConvertSymbol(int select)
        {
            return select switch
            {
                1 => "剪刀",
                2 => "石頭",
                3 => "布",
                _ => "?"
            };
        }

        private static void RebuildRankingDictLocked()
        {
            var sorted = PlayerStats.Values
                .OrderByDescending(p => p.Wins)
                .ThenBy(p => p.BestMoves == 0 ? int.MaxValue : p.BestMoves)
                .ThenByDescending(p => p.LastPlayed)
                .ToList();

            var rebuilt = new Dictionary<int, string>();
            int rank = 1;
            foreach (var p in sorted)
            {
                string movesNote = p.BestMoves > 0 ? $"，最快 {p.BestMoves} 手" : "";
                rebuilt[rank] = $"{p.Name}（{p.Wins} 勝{movesNote}）";
                rank++;
            }

            PlayerRanking = rebuilt;
        }

        private Connect6DashboardViewModel BuildDashboardModel()
        {
            lock (_lock)
            {
                return new Connect6DashboardViewModel
                {
                    YourMoraScore = YourScore,
                    ComMoraScore = ComScore,
                    PlayerGameWins = PlayerGameWins,
                    ComGameWins = ComGameWins,
                    RankingDict = PlayerRanking.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value),
                    DetailedRankings = PlayerStats.Values
                        .OrderByDescending(p => p.Wins)
                        .ThenBy(p => p.BestMoves == 0 ? int.MaxValue : p.BestMoves)
                        .ToList(),
                    RecentMatches = RecentMatches.Take(10).ToList()
                };
            }
        }

        // 主畫面：六子棋整合大廳（含開局猜拳 + 15x15 六子棋 + 即時排行榜）
        public IActionResult Index()
        {
            return View(BuildDashboardModel());
        }

        // ===== API：開局猜拳定先後手（融合自 WebApplication7）=====
        [HttpPost]
        public IActionResult PlayMoraApi(int yourChoice)
        {
            if (yourChoice < 1 || yourChoice > 3)
            {
                return BadRequest(new { error = "請選擇 1(剪刀)、2(石頭) 或 3(布)" });
            }

            MoraResult result;
            lock (_lock)
            {
                int computerChoice = Random.Shared.Next(1, 4);
                string winner = WhoWin(yourChoice, computerChoice);
                if (winner == "你") { YourScore++; }
                if (winner == "電腦") { ComScore++; }

                string yourSym = ConvertSymbol(yourChoice);
                string comSym = ConvertSymbol(computerChoice);
                string msg = $"你出{yourSym}，電腦出{comSym}。贏的是{winner}！";

                result = new MoraResult
                {
                    YourChoice = yourChoice,
                    YourSymbol = yourSym,
                    ComputerChoice = computerChoice,
                    ComputerSymbol = comSym,
                    Winner = winner,
                    Message = msg,
                    YourMoraScore = YourScore,
                    ComMoraScore = ComScore
                };
            }

            return Json(result);
        }

        // ===== API：六子棋勝場寫入排行榜（融合自 WebApplication12）=====
        [HttpPost]
        public IActionResult RecordWin([FromBody] RecordWinRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.WinnerName))
            {
                return BadRequest(new { error = "缺少勝者名稱" });
            }

            string winnerName = req.WinnerName.Trim();
            string loserName = string.IsNullOrWhiteSpace(req.LoserName) ? "對手" : req.LoserName.Trim();

            lock (_lock)
            {
                if (winnerName.Contains("電腦"))
                {
                    ComGameWins++;
                }
                else
                {
                    PlayerGameWins++;
                }

                if (PlayerStats.TryGetValue(winnerName, out var existing))
                {
                    existing.Wins++;
                    if (req.TotalMoves > 0 && (existing.BestMoves == 0 || req.TotalMoves < existing.BestMoves))
                    {
                        existing.BestMoves = req.TotalMoves;
                    }
                    existing.LastPlayed = DateTime.Now;
                }
                else
                {
                    PlayerStats[winnerName] = new PlayerRankRecord
                    {
                        Name = winnerName,
                        Wins = 1,
                        BestMoves = req.TotalMoves,
                        LastPlayed = DateTime.Now
                    };
                }

                RebuildRankingDictLocked();

                RecentMatches.Insert(0, new MatchRecord
                {
                    Winner = winnerName,
                    Loser = loserName,
                    Mode = req.Mode == "PvP" ? "雙人對戰" : "人機對戰",
                    TotalMoves = req.TotalMoves,
                    FirstPlayer = req.FirstPlayer,
                    PlayedAt = DateTime.Now
                });
                if (RecentMatches.Count > 20)
                {
                    RecentMatches.RemoveAt(RecentMatches.Count - 1);
                }

                return Json(new
                {
                    playerGameWins = PlayerGameWins,
                    comGameWins = ComGameWins,
                    ranking = PlayerRanking.OrderBy(kv => kv.Key).Select(kv => new { rank = kv.Key, label = kv.Value }),
                    recentMatches = RecentMatches.Take(6).Select(m => new
                    {
                        winner = m.Winner,
                        loser = m.Loser,
                        mode = m.Mode,
                        totalMoves = m.TotalMoves,
                        firstPlayer = m.FirstPlayer,
                        playedAt = m.PlayedAt.ToString("HH:mm:ss")
                    })
                });
            }
        }

        // ===== 獨立頁面：剪刀石頭布（完整保留 WebApplication7 路由與功能）=====
        [HttpGet]
        public IActionResult Mora()
        {
            lock (_lock)
            {
                ViewBag.Msg = "來比比看！";
                ViewBag.Msg2 = YourScore;
                ViewBag.Msg3 = ComScore;
            }
            return View();
        }

        [HttpPost]
        public IActionResult Mora(int YourChoice)
        {
            lock (_lock)
            {
                ViewBag.Msg = "你出" + ConvertSymbol(YourChoice);
                int ComputerChoice = Random.Shared.Next(1, 4);
                ViewBag.Msg = ViewBag.Msg + ", 電腦出" + ConvertSymbol(ComputerChoice);
                string Winner = WhoWin(YourChoice, ComputerChoice);
                ViewBag.Msg = ViewBag.Msg + "。贏的是" + Winner;
                if (Winner == "你") { YourScore++; }
                if (Winner == "電腦") { ComScore++; }
                ViewBag.Msg2 = YourScore;
                ViewBag.Msg3 = ComScore;
            }
            return View();
        }

        // ===== 獨立頁面：六子棋高手排行榜（完整保留 WebApplication12 Dictionary<int, string> 架構）=====
        [HttpGet]
        public IActionResult Ranking()
        {
            Dictionary<int, string> snapshot;
            lock (_lock)
            {
                snapshot = PlayerRanking.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value);
                ViewBag.RecentMatches = RecentMatches.Take(10).ToList();
            }
            return View(snapshot);
        }

        // 保留 WebApplication12 的 Add Action，並防呆避免重複名次拋例外
        [HttpPost]
        public IActionResult Add()
        {
            string rankRaw = Request.Form["rank"].ToString().Trim();
            string nameRaw = Request.Form["playerName"].ToString().Trim();
            if (string.IsNullOrEmpty(nameRaw))
            {
                nameRaw = Request.Form["nation"].ToString().Trim();
            }

            if (int.TryParse(rankRaw, out int rankNum) && rankNum > 0 && !string.IsNullOrWhiteSpace(nameRaw))
            {
                lock (_lock)
                {
                    PlayerRanking[rankNum] = nameRaw;
                }
                TempData["RankMsg"] = $"已登錄第 {rankNum} 名：{nameRaw}";
            }
            else
            {
                TempData["RankMsg"] = "請輸入正確的名次（正整數）與玩家名稱！";
            }

            return RedirectToAction("Ranking");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
