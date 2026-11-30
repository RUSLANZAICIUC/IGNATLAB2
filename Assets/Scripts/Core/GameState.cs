using System;

namespace TicTacToe.Core
{
    /// <summary>
    /// Represents a complete 3x3 Tic-Tac-Toe game state.
    /// Cells are indexed 0..8 in row-major order:
    /// 0 1 2
    /// 3 4 5
    /// 6 7 8
    /// </summary>
    public sealed class GameState
    {
        public const int GridSize = 3;
        public const int CellCount = GridSize * GridSize;

        private readonly CellPlayer[] _cells;

        public CellPlayer CurrentTurn { get; private set; }
        public int MoveCount { get; private set; }

        public GameState(CellPlayer startingPlayer = CellPlayer.Human)
        {
            if (startingPlayer == CellPlayer.None)
            {
                throw new ArgumentException("Starting player must be Human or AI.", nameof(startingPlayer));
            }

            _cells = new CellPlayer[CellCount];
            CurrentTurn = startingPlayer;
            MoveCount = 0;
        }

        private GameState(CellPlayer[] cells, CellPlayer currentTurn, int moveCount)
        {
            _cells = new CellPlayer[CellCount];
            Array.Copy(cells, _cells, CellCount);
            CurrentTurn = currentTurn;
            MoveCount = moveCount;
        }

        public CellPlayer GetCell(int index)
        {
            if (index < 0 || index >= CellCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Cell index must be between 0 and 8.");
            }

            return _cells[index];
        }

        public CellPlayer GetCell(int row, int col)
        {
            if (row < 0 || row >= GridSize || col < 0 || col >= GridSize)
            {
                throw new ArgumentOutOfRangeException("Row and column must be between 0 and 2.");
            }

            return _cells[row * GridSize + col];
        }

        public bool IsEmpty(int index)
        {
            return GetCell(index) == CellPlayer.None;
        }

        /// <summary>
        /// Returns a deep copy of this state so simulated moves do not mutate the original board.
        /// </summary>
        public GameState Clone()
        {
            return new GameState(_cells, CurrentTurn, MoveCount);
        }

        internal GameState WithMove(int index, CellPlayer player)
        {
            if (index < 0 || index >= CellCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Move index must be between 0 and 8.");
            }

            if (player == CellPlayer.None)
            {
                throw new ArgumentException("Move player must be Human or AI.", nameof(player));
            }

            if (_cells[index] != CellPlayer.None)
            {
                throw new InvalidOperationException($"Cell {index} is already occupied.");
            }

            var nextCells = new CellPlayer[CellCount];
            Array.Copy(_cells, nextCells, CellCount);
            nextCells[index] = player;

            CellPlayer nextTurn = player == CellPlayer.AI ? CellPlayer.Human : CellPlayer.AI;
            return new GameState(nextCells, nextTurn, MoveCount + 1);
        }

        public static CellPlayer OpponentOf(CellPlayer player)
        {
            return player switch
            {
                CellPlayer.Human => CellPlayer.AI,
                CellPlayer.AI => CellPlayer.Human,
                _ => CellPlayer.None
            };
        }
    }
}
