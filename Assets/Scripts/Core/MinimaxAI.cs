using System;
using System.Collections.Generic;

namespace TicTacToe.Core
{
    /// <summary>
    /// Minimax evaluation result for a single candidate move.
    /// </summary>
    public readonly struct MoveEvaluation
    {
        public int MoveIndex { get; }
        public int Score { get; }

        public MoveEvaluation(int moveIndex, int score)
        {
            MoveIndex = moveIndex;
            Score = score;
        }
    }

    /// <summary>
    /// Full-tree Minimax AI engine for 3x3 Tic-Tac-Toe.
    /// Guarantees optimal play so the AI never loses against a human player.
    /// </summary>
    public static class MinimaxAI
    {
        public const int AiWinScore = 10;
        public const int HumanWinScore = -10;
        public const int DrawScore = 0;

        private static readonly int[][] WinningLines =
        {
            new[] { 0, 1, 2 }, // Top row
            new[] { 3, 4, 5 }, // Middle row
            new[] { 6, 7, 8 }, // Bottom row
            new[] { 0, 3, 6 }, // Left column
            new[] { 1, 4, 7 }, // Middle column
            new[] { 2, 5, 8 }, // Right column
            new[] { 0, 4, 8 }, // Main diagonal
            new[] { 2, 4, 6 }  // Anti-diagonal
        };

        /// <summary>
        /// Returns all valid move indices (0..8) for the given state.
        /// Returns an empty list if the state is already terminal.
        /// </summary>
        public static List<int> GetValidMoves(GameState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var moves = new List<int>(GameState.CellCount);
            if (IsTerminal(state))
            {
                return moves;
            }

            for (int i = 0; i < GameState.CellCount; i++)
            {
                if (state.GetCell(i) == CellPlayer.None)
                {
                    moves.Add(i);
                }
            }

            return moves;
        }

        /// <summary>
        /// Returns a new GameState with the specified move applied for the given player.
        /// </summary>
        public static GameState ApplyMove(GameState state, int move, CellPlayer player)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return state.WithMove(move, player);
        }

        /// <summary>
        /// Checks whether a player has formed a 3-in-a-row and outputs the winning line indices.
        /// </summary>
        public static CellPlayer CheckWinner(GameState state, out int[] winningLine)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            for (int i = 0; i < WinningLines.Length; i++)
            {
                int[] line = WinningLines[i];
                CellPlayer first = state.GetCell(line[0]);
                if (first != CellPlayer.None &&
                    first == state.GetCell(line[1]) &&
                    first == state.GetCell(line[2]))
                {
                    winningLine = line;
                    return first;
                }
            }

            winningLine = null;
            return CellPlayer.None;
        }

        /// <summary>
        /// Returns true if the game has ended (either win or draw).
        /// </summary>
        public static bool IsTerminal(GameState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (CheckWinner(state, out _) != CellPlayer.None)
            {
                return true;
            }

            return state.MoveCount >= GameState.CellCount;
        }

        /// <summary>
        /// Static terminal evaluation function:
        /// +10 if AI wins, -10 if Human wins, 0 for draw or non-terminal states.
        /// </summary>
        public static int Evaluate(GameState state)
        {
            CellPlayer winner = CheckWinner(state, out _);
            if (winner == CellPlayer.AI)
            {
                return AiWinScore;
            }

            if (winner == CellPlayer.Human)
            {
                return HumanWinScore;
            }

            return DrawScore;
        }

        /// <summary>
        /// Recursive Minimax search over the complete game tree.
        /// Uses depth adjustment on terminal scores so the AI prefers faster wins
        /// and delays losses while strictly preserving win (&gt; 0) &gt; draw (0) &gt; loss (&lt; 0).
        /// </summary>
        public static int Minimax(GameState state, int depth, bool isMaximizing)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            int ignoredNodes = 0;
            CellPlayer[] scratchBoard = ExtractBoard(state);
            return MinimaxSearch(scratchBoard, state.MoveCount, depth, isMaximizing, ref ignoredNodes);
        }

        /// <summary>
        /// Evaluates every legal move for the AI using Minimax and returns the optimal move index.
        /// </summary>
        public static int ChooseBestMove(GameState state, Random rng = null)
        {
            return ChooseBestMove(state, out _, out _, rng);
        }

        /// <summary>
        /// Evaluates every legal move for the AI using Minimax, returning the chosen move,
        /// per-move evaluations, and total tree nodes explored.
        /// </summary>
        public static int ChooseBestMove(
            GameState state,
            out List<MoveEvaluation> evaluations,
            out int nodesExplored,
            Random rng = null)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            List<int> validMoves = GetValidMoves(state);
            if (validMoves.Count == 0)
            {
                throw new InvalidOperationException("Cannot choose a move from a terminal game state.");
            }

            evaluations = new List<MoveEvaluation>(validMoves.Count);
            nodesExplored = 0;

            CellPlayer[] scratchBoard = ExtractBoard(state);
            int bestScore = int.MinValue;
            var bestMoves = new List<int>(validMoves.Count);

            for (int i = 0; i < validMoves.Count; i++)
            {
                int move = validMoves[i];
                scratchBoard[move] = CellPlayer.AI;
                int score = MinimaxSearch(scratchBoard, state.MoveCount + 1, 1, false, ref nodesExplored);
                scratchBoard[move] = CellPlayer.None;

                evaluations.Add(new MoveEvaluation(move, score));

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(move);
                }
                else if (score == bestScore)
                {
                    bestMoves.Add(move);
                }
            }

            if (rng != null && bestMoves.Count > 1)
            {
                return bestMoves[rng.Next(bestMoves.Count)];
            }

            // Deterministic tie-breaker: prefer center (4), then corners (0, 2, 6, 8), then first.
            if (bestMoves.Contains(4))
            {
                return 4;
            }

            int[] corners = { 0, 2, 6, 8 };
            for (int i = 0; i < corners.Length; i++)
            {
                if (bestMoves.Contains(corners[i]))
                {
                    return corners[i];
                }
            }

            return bestMoves[0];
        }

        private static CellPlayer[] ExtractBoard(GameState state)
        {
            var board = new CellPlayer[GameState.CellCount];
            for (int i = 0; i < GameState.CellCount; i++)
            {
                board[i] = state.GetCell(i);
            }

            return board;
        }

        private static CellPlayer CheckWinnerBoard(CellPlayer[] board)
        {
            for (int i = 0; i < WinningLines.Length; i++)
            {
                int[] line = WinningLines[i];
                CellPlayer first = board[line[0]];
                if (first != CellPlayer.None &&
                    first == board[line[1]] &&
                    first == board[line[2]])
                {
                    return first;
                }
            }

            return CellPlayer.None;
        }

        private static int MinimaxSearch(
            CellPlayer[] board,
            int moveCount,
            int depth,
            bool isMaximizing,
            ref int nodesExplored)
        {
            nodesExplored++;

            CellPlayer winner = CheckWinnerBoard(board);
            if (winner == CellPlayer.AI)
            {
                return AiWinScore - depth;
            }

            if (winner == CellPlayer.Human)
            {
                return HumanWinScore + depth;
            }

            if (moveCount >= GameState.CellCount)
            {
                return DrawScore;
            }

            if (isMaximizing)
            {
                int best = int.MinValue;
                for (int i = 0; i < GameState.CellCount; i++)
                {
                    if (board[i] != CellPlayer.None) continue;

                    board[i] = CellPlayer.AI;
                    int score = MinimaxSearch(board, moveCount + 1, depth + 1, false, ref nodesExplored);
                    board[i] = CellPlayer.None;

                    if (score > best)
                    {
                        best = score;
                    }
                }

                return best;
            }
            else
            {
                int best = int.MaxValue;
                for (int i = 0; i < GameState.CellCount; i++)
                {
                    if (board[i] != CellPlayer.None) continue;

                    board[i] = CellPlayer.Human;
                    int score = MinimaxSearch(board, moveCount + 1, depth + 1, true, ref nodesExplored);
                    board[i] = CellPlayer.None;

                    if (score < best)
                    {
                        best = score;
                    }
                }

                return best;
            }
        }
    }
}
