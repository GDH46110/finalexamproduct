using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using finalexamproduct.Models;

namespace finalexamproduct.Controllers
{
    public class HomeController : Controller
    {
        static int YourScore = 0;
        static int ComScore = 0;

        static Dictionary<int, string> RankList = new Dictionary<int, string>
        {
            { 1, "陳大頭 (3勝)" },
            { 2, "王阿花 (2勝)" },
            { 3, "張三 (1勝)" }
        };

        static Dictionary<string, int> WinCount = new Dictionary<string, int>
        {
            { "陳大頭", 3 },
            { "王阿花", 2 },
            { "張三", 1 }
        };

        public String WhoWin(int YouSelect, int ComSelect)
        {
            String winner = "";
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

        public String ConvertSymbol(int select)
        {
            String z = "";
            switch (select)
            {
                case 1: z = "剪刀"; break;
                case 2: z = "石頭"; break;
                case 3: z = "布"; break;
                default: z = "?"; break;
            }
            return z;
        }

        public IActionResult Index()
        {
            ViewBag.YourScore = YourScore;
            ViewBag.ComScore = ComScore;
            return View(RankList);
        }

        [HttpPost]
        public IActionResult PlayMoraApi(int yourChoice)
        {
            Random y = new Random();
            int comChoice = y.Next(3) + 1;
            string winner = WhoWin(yourChoice, comChoice);
            if (winner == "你") { YourScore++; }
            if (winner == "電腦") { ComScore++; }

            string msg = "你出" + ConvertSymbol(yourChoice) + "，電腦出" + ConvertSymbol(comChoice) + "。贏的是" + winner;
            return Json(new
            {
                winner = winner,
                message = msg,
                yourScore = YourScore,
                comScore = ComScore
            });
        }

        [HttpPost]
        public IActionResult RecordWin([FromBody] RecordWinRequest req)
        {
            string name = (req.WinnerName ?? "").Trim();
            if (name != "")
            {
                if (WinCount.ContainsKey(name))
                {
                    WinCount[name] = WinCount[name] + 1;
                }
                else
                {
                    WinCount.Add(name, 1);
                }

                var sorted = WinCount.OrderByDescending(x => x.Value).ToList();
                RankList.Clear();
                int r = 1;
                foreach (var item in sorted)
                {
                    RankList.Add(r, item.Key + " (" + item.Value + "勝)");
                    r++;
                }
            }

            var list = new List<object>();
            foreach (var kv in RankList)
            {
                list.Add(new { rank = kv.Key, name = kv.Value });
            }
            return Json(list);
        }

        public IActionResult Mora()
        {
            ViewBag.Msg = "來比比看！";
            ViewBag.Msg2 = YourScore;
            ViewBag.Msg3 = ComScore;
            return View();
        }

        [HttpPost]
        public IActionResult Mora(int YourChoice)
        {
            ViewBag.Msg = "你出" + ConvertSymbol(YourChoice);
            Random y = new Random();
            int ComputerChoice = y.Next(3) + 1;
            ViewBag.Msg = ViewBag.Msg + ", 電腦出" + ConvertSymbol(ComputerChoice);
            string Winner = WhoWin(YourChoice, ComputerChoice);
            ViewBag.Msg = ViewBag.Msg + "。贏的是" + Winner;
            if (Winner == "你") { YourScore++; }
            if (Winner == "電腦") { ComScore++; }
            ViewBag.Msg2 = YourScore;
            ViewBag.Msg3 = ComScore;
            return View();
        }

        public IActionResult Ranking()
        {
            return View(RankList);
        }

        [HttpPost]
        public IActionResult Add()
        {
            int r = Convert.ToInt16(Request.Form["rank"].ToString());
            string name = Request.Form["nation"].ToString();
            if (RankList.ContainsKey(r))
            {
                RankList[r] = name;
            }
            else
            {
                RankList.Add(r, name);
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
