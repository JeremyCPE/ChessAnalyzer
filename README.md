# ChessAnalyzer

ChessAnalyzer finds the inaccuracies, mistakes and blunders in your chess games. It downloads your games from
chess.com or reads a PGN file, replays every move with its own rules engine, and compares each move with the best
move of [Stockfish](https://stockfishchess.org/).

It comes as a **command line tool** (Windows, Linux, macOS) and a small **Windows app** that replays a game on a board.

## Example

```console
$ chessanalyzer --file samples/opera-game.pgn --player "Paul Morphy"
Analysing 1 game(s) at depth 12 with 1 worker(s)...
Game 1: Paul Morphy - Duke Karl / Count Isouard, 1-0
  White          accuracy  95.4%  average loss  34.8 cp  inaccuracies 0, mistakes 0, blunders 1  (17 moves)
  Black          accuracy  87.8%  average loss  62.0 cp  inaccuracies 4, mistakes 1, blunders 0  (16 moves)
    4...   Bxf3     Inaccuracy  +1.81  best: Nc6
    6...   Nf6      Inaccuracy  +2.71  best: Qd7
    9...   b5       Mistake     +4.59  best: Na6
    10...  cxb5     Inaccuracy  +6.39  best: Qb4+
    12...  Rd8      Inaccuracy  +8.04  best: Qc5
    15.    Bxd7+    Blunder     +3.03  best: Bxf6
```

Scores are in pawns and seen by White. "cp" means hundredths of a pawn.

The same game in the Windows app (screenshot taken by the CI):

![The Windows app shows the board after 9... b5, graded as a mistake, with Na6 as the best move](docs/windows-app.png)

## Install

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and
[Stockfish](https://stockfishchess.org/download/). Set `STOCKFISH_PATH` to the Stockfish executable, or put
`stockfish` on your `PATH`.

```bash
git clone https://github.com/JeremyCPE/ChessAnalyzer.git
cd ChessAnalyzer

# Games of a chess.com player for one month, two games at a time
dotnet run --project ChessAnalyzer.Cli -c Release -- --user <name> --month 2024-11 --workers 2

# Games of a PGN file
dotnet run --project ChessAnalyzer.Cli -c Release -- --file samples/opera-game.pgn
```

`--help` lists every option.

The Windows app needs Windows and the MAUI workload:

```powershell
dotnet workload install maui-windows
dotnet run --project ChessAnalyzer
```

## Architecture

```mermaid
flowchart LR
    CLI[ChessAnalyzer.Cli] --> Core
    App[ChessAnalyzer<br>Windows app, .NET MAUI] --> Core
    subgraph Core[ChessAnalyzer.Core]
        ChessCom[ChessCom<br>API client] --> Chess[Chess<br>PGN, rules, positions]
        Chess --> Analysis[Analysis<br>scores and grades]
    end
    ChessCom -- HTTPS --> Api[(chess.com<br>public API)]
    Analysis -- UCI, stdin/stdout --> Stockfish[[Stockfish process]]
```

| Project | Content |
| --- | --- |
| `ChessAnalyzer.Core` | Rules and legal moves, PGN reader, chess.com client, Stockfish driver, analysis. No dependency. |
| `ChessAnalyzer.Cli` | Command line tool. |
| `ChessAnalyzer` | Windows app: list of games, board, previous and next move, analysis. |
| `ChessAnalyzer.Test` | xUnit tests. |

A move is graded by how much it lowers the chance to win: 5 points is an inaccuracy, 10 a mistake, 15 a blunder.
The win percentage and the accuracy of a move use the [formulas published by Lichess](https://lichess.org/page/accuracy).

Each game is analysed by one Stockfish process with one thread and a fixed depth, so the result is repeatable.
`--workers` analyses several games at once and gives the same result. On a laptop (Intel Core Ultra 7 155H, WSL 2),
20 games at depth 12 took 21.6 s with one worker and 12.4 s with two (median of three runs). Four or eight workers
brought almost nothing more there.

## Tests

```bash
dotnet test ChessAnalyzer.CrossPlatform.slnf
```

- The legal moves are counted on six reference positions and compared with the
  [published counts](https://www.chessprogramming.org/Perft_Results) (500,117 positions in total).
- 70 real chess.com games, without the names of the players, are replayed. The last position must be the one that
  chess.com gives.
- Three tests run a real Stockfish. They are skipped when `STOCKFISH_PATH` is not set.

The CI runs all of them on Linux. On Windows it builds the app, starts it, replays and analyses the sample game, and
keeps a screenshot.

## Limits

- The default depth of 12 is quick but shallow: a deeper search can grade a move differently.
- The accuracy of a game is the plain average of its moves. Lichess and chess.com use other averages, so their
  numbers differ.
- Only standard chess is supported. Variants such as Chess960 are left out.

## Stockfish licence

Stockfish is free software under the GPL v3. ChessAnalyzer does not contain or distribute it: you install it yourself,
and it runs as a separate process.
