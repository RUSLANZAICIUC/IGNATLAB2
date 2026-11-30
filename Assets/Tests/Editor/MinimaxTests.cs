using System;
using System.Collections.Generic;
using NUnit.Framework;
using TicTacToe.Core;

namespace TicTacToe.Tests
{
    [TestFixture]
    public sealed class MinimaxTests
    {
        [Test]
        public void GetValidMoves_ReturnsAllNineOnEmptyBoard_AndZeroOnTerminal()
        {
            var state = new GameState(CellPlayer.Human);
            List<int> moves = MinimaxAI.GetValidMoves(state);
            Assert.AreEqual(9, moves.Count);

            // Create AI win on top row: 0, 1, 2
            state = MinimaxAI.ApplyMove(state, 3, CellPlayer.Human);
            state = MinimaxAI.ApplyMove(state, 0, CellPlayer.AI);
            state = MinimaxAI.ApplyMove(state, 4, CellPlayer.Human);
            state = MinimaxAI.ApplyMove(state, 1, CellPlayer.AI);
            state = MinimaxAI.ApplyMove(state, 6, CellPlayer.Human);
            state = MinimaxAI.ApplyMove(state, 2, CellPlayer.AI);

            Assert.IsTrue(MinimaxAI.IsTerminal(state));
            Assert.AreEqual(0, MinimaxAI.GetValidMoves(state).Count);
        }

        [Test]
        public void ApplyMove_DoesNotMutateOriginalState()
        {
            var initial = new GameState(CellPlayer.Human);
            GameState next = MinimaxAI.ApplyMove(initial, 4, CellPlayer.Human);

            Assert.IsTrue(initial.IsEmpty(4));
            Assert.AreEqual(0, initial.MoveCount);
            Assert.AreEqual(CellPlayer.Human, initial.CurrentTurn);

            Assert.AreEqual(CellPlayer.Human, next.GetCell(4));
            Assert.AreEqual(1, next.MoveCount);
            Assert.AreEqual(CellPlayer.AI, next.CurrentTurn);
        }

        [Test]
        public void Evaluate_ReturnsExactRequiredTerminalScores()
        {
            // AI win -> +10
            var aiWin = new GameState(CellPlayer.AI);
            aiWin = MinimaxAI.ApplyMove(aiWin, 0, CellPlayer.AI);
            aiWin = MinimaxAI.ApplyMove(aiWin, 3, CellPlayer.Human);
            aiWin = MinimaxAI.ApplyMove(aiWin, 4, CellPlayer.AI);
            aiWin = MinimaxAI.ApplyMove(aiWin, 6, CellPlayer.Human);
            aiWin = MinimaxAI.ApplyMove(aiWin, 8, CellPlayer.AI);
            Assert.IsTrue(MinimaxAI.IsTerminal(aiWin));
            Assert.AreEqual(10, MinimaxAI.Evaluate(aiWin));

            // Human win -> -10
            var humanWin = new GameState(CellPlayer.Human);
            humanWin = MinimaxAI.ApplyMove(humanWin, 0, CellPlayer.Human);
            humanWin = MinimaxAI.ApplyMove(humanWin, 3, CellPlayer.AI);
            humanWin = MinimaxAI.ApplyMove(humanWin, 1, CellPlayer.Human);
            humanWin = MinimaxAI.ApplyMove(humanWin, 4, CellPlayer.AI);
            humanWin = MinimaxAI.ApplyMove(humanWin, 2, CellPlayer.Human);
            Assert.IsTrue(MinimaxAI.IsTerminal(humanWin));
            Assert.AreEqual(-10, MinimaxAI.Evaluate(humanWin));

            // Draw -> 0
            // X O X
            // X O O
            // O X X
            var draw = new GameState(CellPlayer.Human);
            draw = MinimaxAI.ApplyMove(draw, 0, CellPlayer.Human);
            draw = MinimaxAI.ApplyMove(draw, 1, CellPlayer.AI);
            draw = MinimaxAI.ApplyMove(draw, 2, CellPlayer.Human);
            draw = MinimaxAI.ApplyMove(draw, 4, CellPlayer.AI);
            draw = MinimaxAI.ApplyMove(draw, 3, CellPlayer.Human);
            draw = MinimaxAI.ApplyMove(draw, 5, CellPlayer.AI);
            draw = MinimaxAI.ApplyMove(draw, 7, CellPlayer.Human);
            draw = MinimaxAI.ApplyMove(draw, 6, CellPlayer.AI);
            draw = MinimaxAI.ApplyMove(draw, 8, CellPlayer.Human);
            Assert.IsTrue(MinimaxAI.IsTerminal(draw));
            Assert.AreEqual(0, MinimaxAI.Evaluate(draw));
        }

        [Test]
        public void AI_TakesImmediateWin_AndBlocksImmediateThreat()
        {
            // AI has 0 and 1, Human has 3 and 4 -> AI must take 2 to win immediately (not 5 to block)
            var state = new GameState(CellPlayer.AI);
            state = MinimaxAI.ApplyMove(state, 0, CellPlayer.AI);
            state = MinimaxAI.ApplyMove(state, 3, CellPlayer.Human);
            state = MinimaxAI.ApplyMove(state, 1, CellPlayer.AI);
            state = MinimaxAI.ApplyMove(state, 4, CellPlayer.Human);

            int bestMove = MinimaxAI.ChooseBestMove(state);
            Assert.AreEqual(2, bestMove);

            // Human has 0 and 1, AI only has 4 -> AI must block at 2
            var blockState = new GameState(CellPlayer.Human);
            blockState = MinimaxAI.ApplyMove(blockState, 0, CellPlayer.Human);
            blockState = MinimaxAI.ApplyMove(blockState, 4, CellPlayer.AI);
            blockState = MinimaxAI.ApplyMove(blockState, 1, CellPlayer.Human);

            int blockMove = MinimaxAI.ChooseBestMove(blockState);
            Assert.AreEqual(2, blockMove);
        }

        [Test]
        public void AI_NeverLoses_AcrossAllPossibleHumanGames_WhenHumanStarts()
        {
            int terminalGames = 0;
            int aiWins = 0;
            int draws = 0;

            VerifyAllHumanBranches(new GameState(CellPlayer.Human), ref terminalGames, ref aiWins, ref draws);

            Assert.Greater(terminalGames, 0);
            Assert.AreEqual(terminalGames, aiWins + draws);
        }

        [Test]
        public void AI_NeverLoses_AcrossAllPossibleHumanGames_WhenAIStarts()
        {
            int terminalGames = 0;
            int aiWins = 0;
            int draws = 0;

            var initial = new GameState(CellPlayer.AI);
            int firstAiMove = MinimaxAI.ChooseBestMove(initial);
            GameState afterAi = MinimaxAI.ApplyMove(initial, firstAiMove, CellPlayer.AI);

            VerifyAllHumanBranches(afterAi, ref terminalGames, ref aiWins, ref draws);

            Assert.Greater(terminalGames, 0);
            Assert.AreEqual(terminalGames, aiWins + draws);
        }

        private static void VerifyAllHumanBranches(GameState state, ref int terminalGames, ref int aiWins, ref int draws)
        {
            if (MinimaxAI.IsTerminal(state))
            {
                terminalGames++;
                CellPlayer winner = MinimaxAI.CheckWinner(state, out _);
                Assert.AreNotEqual(CellPlayer.Human, winner, "AI lost a game!");
                if (winner == CellPlayer.AI) aiWins++;
                else draws++;
                return;
            }

            if (state.CurrentTurn == CellPlayer.Human)
            {
                List<int> humanMoves = MinimaxAI.GetValidMoves(state);
                for (int i = 0; i < humanMoves.Count; i++)
                {
                    GameState afterHuman = MinimaxAI.ApplyMove(state, humanMoves[i], CellPlayer.Human);
                    if (MinimaxAI.IsTerminal(afterHuman))
                    {
                        VerifyAllHumanBranches(afterHuman, ref terminalGames, ref aiWins, ref draws);
                        continue;
                    }

                    int aiMove = MinimaxAI.ChooseBestMove(afterHuman);
                    GameState afterAi = MinimaxAI.ApplyMove(afterHuman, aiMove, CellPlayer.AI);
                    VerifyAllHumanBranches(afterAi, ref terminalGames, ref aiWins, ref draws);
                }
            }
            else
            {
                int aiMove = MinimaxAI.ChooseBestMove(state);
                GameState afterAi = MinimaxAI.ApplyMove(state, aiMove, CellPlayer.AI);
                VerifyAllHumanBranches(afterAi, ref terminalGames, ref aiWins, ref draws);
            }
        }
    }
}
