// 六子棋 GitHub Pages 靜態版共用狀態（對應原後端 HomeController 的猜拳與排行榜資料）
window.Connect6Store = (function () {
    const STORAGE_KEY = "connect6_finalexam_state_v1";

    function createDefaultState() {
        return {
            yourMoraScore: 0,
            comMoraScore: 0,
            playerGameWins: 0,
            comGameWins: 0,
            playerStats: {
                "棋聖阿明": { name: "棋聖阿明", wins: 5, bestMoves: 15, lastPlayed: Date.now() - 172800000 },
                "六子達人小華": { name: "六子達人小華", wins: 3, bestMoves: 21, lastPlayed: Date.now() - 86400000 },
                "新手小美": { name: "新手小美", wins: 1, bestMoves: 29, lastPlayed: Date.now() - 18000000 }
            },
            rankingDict: {
                1: "棋聖阿明（5 勝）",
                2: "六子達人小華（3 勝）",
                3: "新手小美（1 勝）"
            },
            recentMatches: []
        };
    }

    function loadState() {
        try {
            const raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) return createDefaultState();
            const parsed = JSON.parse(raw);
            return Object.assign(createDefaultState(), parsed);
        } catch (e) {
            return createDefaultState();
        }
    }

    function saveState(state) {
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
        } catch (e) {
            // 忽略無痕模式儲存限制
        }
    }

    // 保留 WebApplication7 的勝負判定方法
    function whoWin(youSelect, comSelect) {
        if (youSelect === 1 && comSelect === 1) return "沒有人";
        if (youSelect === 1 && comSelect === 2) return "電腦";
        if (youSelect === 1 && comSelect === 3) return "你";
        if (youSelect === 2 && comSelect === 1) return "你";
        if (youSelect === 2 && comSelect === 2) return "沒有人";
        if (youSelect === 2 && comSelect === 3) return "電腦";
        if (youSelect === 3 && comSelect === 1) return "電腦";
        if (youSelect === 3 && comSelect === 2) return "你";
        if (youSelect === 3 && comSelect === 3) return "沒有人";
        return "";
    }

    function convertSymbol(select) {
        switch (select) {
            case 1: return "剪刀";
            case 2: return "石頭";
            case 3: return "布";
            default: return "?";
        }
    }

    function playMora(yourChoice) {
        const state = loadState();
        const comChoice = Math.floor(Math.random() * 3) + 1;
        const winner = whoWin(yourChoice, comChoice);
        if (winner === "你") state.yourMoraScore++;
        if (winner === "電腦") state.comMoraScore++;
        saveState(state);

        const yourSym = convertSymbol(yourChoice);
        const comSym = convertSymbol(comChoice);
        return {
            yourChoice,
            yourSymbol: yourSym,
            computerChoice: comChoice,
            computerSymbol: comSym,
            winner,
            message: `你出${yourSym}，電腦出${comSym}。贏的是${winner}！`,
            yourMoraScore: state.yourMoraScore,
            comMoraScore: state.comMoraScore
        };
    }

    function rebuildRankingDict(state) {
        const list = Object.values(state.playerStats).sort((a, b) => {
            if (b.wins !== a.wins) return b.wins - a.wins;
            const am = a.bestMoves > 0 ? a.bestMoves : Number.MAX_SAFE_INTEGER;
            const bm = b.bestMoves > 0 ? b.bestMoves : Number.MAX_SAFE_INTEGER;
            if (am !== bm) return am - bm;
            return (b.lastPlayed || 0) - (a.lastPlayed || 0);
        });

        const rebuilt = {};
        list.forEach((p, idx) => {
            const movesNote = p.bestMoves > 0 ? `，最快 ${p.bestMoves} 手` : "";
            rebuilt[idx + 1] = `${p.name}（${p.wins} 勝${movesNote}）`;
        });
        state.rankingDict = rebuilt;
    }

    function getSortedRankingArray(state) {
        return Object.keys(state.rankingDict)
            .map(Number)
            .sort((a, b) => a - b)
            .map(rank => ({ rank, label: state.rankingDict[rank] }));
    }

    function formatTime(ts) {
        const d = new Date(ts);
        const pad = n => String(n).padStart(2, "0");
        return `${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`;
    }

    function recordWin(winnerName, loserName, mode, totalMoves, firstPlayer) {
        const state = loadState();
        const w = (winnerName || "").trim();
        const l = (loserName || "對手").trim();
        if (!w) return null;

        if (w.includes("電腦")) state.comGameWins++;
        else state.playerGameWins++;

        const existingKey = Object.keys(state.playerStats).find(k => k.toLowerCase() === w.toLowerCase());
        if (existingKey) {
            const rec = state.playerStats[existingKey];
            rec.wins++;
            if (totalMoves > 0 && (rec.bestMoves === 0 || totalMoves < rec.bestMoves)) {
                rec.bestMoves = totalMoves;
            }
            rec.lastPlayed = Date.now();
        } else {
            state.playerStats[w] = {
                name: w,
                wins: 1,
                bestMoves: totalMoves,
                lastPlayed: Date.now()
            };
        }

        rebuildRankingDict(state);

        state.recentMatches.unshift({
            winner: w,
            loser: l,
            mode: mode === "PvP" ? "雙人對戰" : "人機對戰",
            totalMoves,
            firstPlayer,
            playedAt: formatTime(Date.now())
        });
        if (state.recentMatches.length > 20) {
            state.recentMatches.pop();
        }

        saveState(state);
        return {
            playerGameWins: state.playerGameWins,
            comGameWins: state.comGameWins,
            ranking: getSortedRankingArray(state),
            recentMatches: state.recentMatches.slice(0, 6)
        };
    }

    function addOrUpdateRank(rankNum, playerName) {
        const state = loadState();
        const r = parseInt(rankNum, 10);
        const name = (playerName || "").trim();
        if (!Number.isInteger(r) || r <= 0 || !name) {
            return { ok: false, message: "請輸入正確的名次（正整數）與玩家名稱！" };
        }
        state.rankingDict[r] = name;
        saveState(state);
        return { ok: true, message: `已登錄第 ${r} 名：${name}`, ranking: getSortedRankingArray(state) };
    }

    return {
        loadState,
        playMora,
        recordWin,
        addOrUpdateRank,
        getSortedRankingArray
    };
})();
