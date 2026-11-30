namespace TicTacToe.Core
{
    /// <summary>
    /// Represents the occupant of a board cell or the active player.
    /// </summary>
    public enum CellPlayer
    {
        None = 0,
        Human = 1,
        AI = 2
    }

    /// <summary>
    /// Visual mark displayed for a player.
    /// </summary>
    public enum BoardMark
    {
        X = 0,
        O = 1
    }
}
