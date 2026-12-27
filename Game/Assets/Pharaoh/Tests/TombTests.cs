using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pharaoh.Core;

namespace Pharaoh.Tests
{
    public sealed class TombTests
    {
        private static readonly PuzzleKind[] Kinds = (PuzzleKind[])Enum.GetValues(typeof(PuzzleKind));
        private static readonly Cell Start = new(1, 7);
        private static TombMap Map => new(File.ReadAllText("Assets/Pharaoh/Level/tomb.txt"));

        [Test]
        public void EveryRoomCanBeReachedFromTheStart()
        {
            TombMap map = Map;
            foreach (char room in "AWSTBPH")
                Assert.IsTrue(map.OpenCells().Any(c => map[c] == room && map.Path(Start, c).Count > 0), room.ToString());
        }

        [Test]
        public void ThePortalIsOnlyBehindTheSealedDoor()
        {
            TombMap map = Map;
            Assert.IsEmpty(map.Path(Start, new Cell(17, 7), c => map[c] == TombMap.SealedDoor));
            foreach (char room in "AWSTB")
                Assert.IsTrue(map.OpenCells().Any(c => map[c] == room && map.Path(Start, c, d => map[d] == TombMap.SealedDoor).Count > 0), room.ToString());
        }

        [Test]
        public void StoryRunsInOrder()
        {
            var progress = new TombProgress();
            var steps = new List<Step>();
            progress.StepChanged += steps.Add;
            progress.ReachHall();
            progress.HearGuard();
            progress.RestoreSeal();
            foreach (PuzzleKind kind in Kinds) progress.TakePiece(kind);
            progress.EnterPortal();
            Assert.AreEqual(Step.RestoreSeal, progress.Step);
            progress.RestoreSeal();
            progress.EnterPortal();
            CollectionAssert.AreEqual(Enum.GetValues(typeof(Step)).Cast<Step>().Skip(1), steps);
        }

        [Test]
        public void PiecesTakenBeforeTheTalkStillCount()
        {
            var progress = new TombProgress();
            foreach (PuzzleKind kind in Kinds) progress.TakePiece(kind);
            Assert.AreEqual(Step.RestoreSeal, progress.Step);
        }

        [Test]
        public void FlamesOnlyStayLitInTheOrderOfThePrayer()
        {
            var flames = new FlamePuzzle();
            Assert.AreEqual(Outcome.Right, flames.Light(Sign.Scarab));
            Assert.AreEqual(Outcome.Nothing, flames.Light(Sign.Scarab));
            Assert.AreEqual(Outcome.Wrong, flames.Light(Sign.Eye));
            Assert.AreEqual(0, flames.Lit);
            Outcome last = Outcome.Nothing;
            foreach (Sign sign in FlamePuzzle.Order) last = flames.Light(sign);
            Assert.AreEqual(Outcome.Solved, last);
        }

        [Test]
        public void BeamStartsUnsolvedAndHasExactlyOneSolution()
        {
            TombMap map = Map;
            Assert.IsFalse(TombPuzzles.Beam(map).IsSolved);
            int solutions = 0, mirrors = TombPuzzles.Mirrors.Length;
            for (int code = 0; code < (int)Math.Pow(BeamPuzzle.Directions, mirrors); code++)
            {
                int rest = code;
                var turned = TombPuzzles.Mirrors.Select(m =>
                {
                    int facing = rest % BeamPuzzle.Directions;
                    rest /= BeamPuzzle.Directions;
                    return (m.cell, facing);
                }).ToArray();
                if (new BeamPuzzle(map.IsOpen, TombPuzzles.BeamSource, TombPuzzles.East, TombPuzzles.BeamCrystal, turned).IsSolved) solutions++;
            }

            Assert.AreEqual(1, solutions);
        }

        [Test]
        public void SolvedBeamCannotBeTurnedAway()
        {
            TombMap map = Map;
            BeamPuzzle beam = Solve(TombPuzzles.Beam(map));
            Assert.AreEqual(Outcome.Nothing, beam.Turn(TombPuzzles.Mirrors[0].cell));
            Assert.AreEqual(TombPuzzles.BeamCrystal, beam.Beam[^1]);
        }

        /// <summary>Turns the mirror the beam ends on until the beam gets longer, as a player would.</summary>
        private static BeamPuzzle Solve(BeamPuzzle beam)
        {
            foreach (Cell mirror in new[] { new Cell(9, 1), new Cell(9, 3), new Cell(7, 3), new Cell(7, 2), new Cell(10, 2) })
            {
                Cell next = mirror.Equals(new Cell(9, 1)) ? new Cell(9, 3) : mirror.Equals(new Cell(9, 3)) ? new Cell(7, 3)
                    : mirror.Equals(new Cell(7, 3)) ? new Cell(7, 2) : mirror.Equals(new Cell(7, 2)) ? new Cell(10, 2) : TombPuzzles.BeamCrystal;
                for (int i = 0; i < BeamPuzzle.Directions && !beam.Beam.Contains(next); i++) beam.Turn(mirror);
                Assert.IsTrue(beam.Beam.Contains(next), mirror.ToString());
            }

            return beam;
        }

        [Test]
        public void OnlyOneSetOfWeightsBalancesTheHeart()
        {
            int solutions = Enumerable.Range(0, 1 << TombPuzzles.Weights.Length)
                .Count(set => TombPuzzles.Weights.Where((_, i) => (set >> i & 1) == 1).Sum() == TombPuzzles.Heart);
            Assert.AreEqual(1, solutions);
            Assert.IsFalse(TombPuzzles.Scale().IsSolved);
        }

        [Test]
        public void WeightsCanBeTakenBackUntilItBalances()
        {
            ScalePuzzle scale = TombPuzzles.Scale();
            scale.Toggle(0);
            scale.Toggle(0);
            Assert.AreEqual(-TombPuzzles.Heart, scale.Difference);
            scale.Toggle(1);
            Assert.AreEqual(Outcome.Solved, scale.Toggle(3));
            Assert.AreEqual(Outcome.Nothing, scale.Toggle(3));
        }

        [Test]
        public void EveryTileRowHasExactlyOneSafeTile()
        {
            for (int row = 0; row < PathPuzzle.Order.Length; row++)
                Assert.AreEqual(1, PathPuzzle.Tiles[row].Count(s => s == PathPuzzle.Order[row]), $"row {row}");
        }

        [Test]
        public void WrongTileStartsThePathAgainAndClearedRowsAreSafe()
        {
            var path = new PathPuzzle();
            int Right(int row) => Array.IndexOf(PathPuzzle.Tiles[row], PathPuzzle.Order[row]);
            Assert.AreEqual(Outcome.Right, path.Step(0, Right(0)));
            Assert.AreEqual(Outcome.Nothing, path.Step(0, 0));
            Assert.AreEqual(Outcome.Wrong, path.Step(1, (Right(1) + 1) % 6));
            Assert.AreEqual(0, path.Cleared);
            Outcome last = Outcome.Nothing;
            for (int row = 0; row < 4; row++) last = path.Step(row, Right(row));
            Assert.AreEqual(Outcome.Solved, last);
        }

        [Test]
        public void TheFourRemarksLeaveOnlyTheFeather()
        {
            var left = new List<Sign>();
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    Sign sign = BarrelPuzzle.Grid[row, column];
                    bool corner = row != 1 && column != 1;
                    bool touchesWater = Math.Abs(row - 0) + Math.Abs(column - 2) <= 1;
                    bool alive = sign is Sign.Ibis or Sign.Cobra or Sign.Scarab or Sign.Seated;
                    if (!corner && !touchesWater && !alive && sign != Sign.Horizon) left.Add(sign);
                }
            }

            CollectionAssert.AreEqual(new[] { BarrelPuzzle.Answer }, left);
        }

        [Test]
        public void SealIsNeverWholeByLuckAndAcceptsAnyStart()
        {
            var seal = new SealPuzzle(5);
            for (int i = 0; i < 5; i++) seal.Place((i + 3) % 5);
            Assert.IsTrue(seal.IsFull);
            Assert.IsFalse(seal.IsWhole);
            Assert.AreEqual(Outcome.Solved, seal.Swap(0, 2));
            Assert.AreEqual(Outcome.Nothing, seal.Swap(0, 1));
        }

        [Test]
        public void EveryOrderOfTheSealCanBeSolvedBySwaps()
        {
            var seal = new SealPuzzle(5);
            foreach (int piece in new[] { 2, 0, 4, 1, 3 }) seal.Place(piece);
            for (int slot = 1; slot < 5 && !seal.IsWhole; slot++)
            {
                int wanted = (seal[slot - 1] + 1) % 5;
                seal.Swap(slot, Enumerable.Range(0, 5).First(i => seal[i] == wanted));
            }

            Assert.IsTrue(seal.IsWhole);
        }

        [Test]
        public void HintsGoFromAPushToTheAnswer()
        {
            var ladder = new HintLadder(new[] { "push", "clearer" }, () => "answer");
            CollectionAssert.AreEqual(new[] { "push", "clearer", "answer", "answer" }, Enumerable.Range(0, 4).Select(_ => ladder.Next()));
            Assert.AreEqual(3, ladder.Given);
        }

        [Test]
        public void BeamAnswerLeadsAllTheWayToTheCrystal()
        {
            // From the start and from 300 muddled states, following the answers must always end in the crystal.
            var random = new Random(7);
            TombMap map = Map;
            for (int round = 0; round <= 300; round++)
            {
                BeamPuzzle beam = TombPuzzles.Beam(map);
                for (int i = 0; i < (round == 0 ? 0 : 25); i++) beam.Turn(TombPuzzles.Mirrors[random.Next(TombPuzzles.Mirrors.Length)].cell);
                for (int step = 0; step < TombPuzzles.Mirrors.Length && !beam.IsSolved; step++)
                {
                    (Cell mirror, int place, int turns) = beam.NextStep();
                    Assert.Greater(turns, 0);
                    Assert.Greater(place, 0);
                    for (int i = 0; i < turns; i++) beam.Turn(mirror);
                }

                Assert.IsTrue(beam.IsSolved, $"round {round}");
            }
        }

        [Test]
        public void HelpIsOfferedAfterAWhileOrThreeMistakes()
        {
            var watch = new StuckWatch();
            Assert.IsFalse(watch.Tick(StuckWatch.DefaultPatience - 1f));
            watch.Progress();
            Assert.IsFalse(watch.Tick(2f));
            Assert.IsTrue(watch.Tick(StuckWatch.DefaultPatience));
            watch.Mistake();
            watch.Mistake();
            Assert.IsFalse(watch.Tick(0f));
            watch.Mistake();
            Assert.IsTrue(watch.Tick(0f));
            Assert.IsFalse(watch.Tick(0f));
        }

        [Test]
        public void OnEasyAMistakeKeepsWhatWasRight()
        {
            LevelRules easy = LevelRules.For(Level.Easy), normal = LevelRules.For(Level.Normal);
            Assert.IsTrue(easy.KeepsProgress);
            Assert.IsFalse(normal.KeepsProgress);

            var flames = new FlamePuzzle { KeepsProgress = true };
            flames.Light(FlamePuzzle.Order[0]);
            Assert.AreEqual(Outcome.Wrong, flames.Light(FlamePuzzle.Order[3]));
            Assert.AreEqual(1, flames.Lit);

            var path = new PathPuzzle { KeepsProgress = true };
            path.Step(0, Array.IndexOf(PathPuzzle.Tiles[0], PathPuzzle.Order[0]));
            Assert.AreEqual(Outcome.Wrong, path.Step(2, 0));
            Assert.AreEqual(1, path.Cleared);
            Assert.AreEqual(Outcome.Nothing, path.Step(0, 0));
        }

        [Test]
        public void OnHardNoHintTellsTheAnswer()
        {
            Assert.IsFalse(LevelRules.For(Level.Hard).GivesAnswer);
            var ladder = new HintLadder(new[] { "push", "clearer" }, () => "answer") { GivesAnswer = false };
            Assert.AreEqual("push", ladder.Next());
            for (int i = 0; i < 4; i++) Assert.AreEqual("clearer", ladder.Next());
            Assert.AreEqual(2, ladder.Given);
        }

        [Test]
        public void FollowingTheRaisedPiecesAlwaysMakesTheSealWhole()
        {
            var random = new Random(7);
            for (int round = 0; round < 200; round++)
            {
                var seal = new SealPuzzle(5);
                foreach (int piece in Enumerable.Range(0, 5).OrderBy(_ => random.Next())) seal.Place(piece);
                int swaps = 0;
                while (!seal.IsWhole)
                {
                    (int a, int b) = seal.NextSwap();
                    seal.Swap(a, b);
                    Assert.LessOrEqual(++swaps, 4);
                }
            }
        }

        [Test]
        public void ANoteIsWrittenOnlyOnce()
        {
            var notebook = new Notebook();
            Assert.IsTrue(notebook.Write("a"));
            Assert.IsFalse(notebook.Write("a"));
            Assert.AreEqual(1, notebook.Notes.Count);
        }

        [Test]
        public void RouteAvoidsColumnsUnlessThereIsNoOtherWay()
        {
            TombMap map = Map;
            foreach (Cell room in new[] { new Cell(2, 3), new Cell(11, 3), new Cell(15, 2), new Cell(11, 11), new Cell(4, 16) })
            {
                List<Cell> path = map.Path(new Cell(10, 7), room);
                Assert.IsNotEmpty(path);
                Assert.IsFalse(path.Any(c => char.IsLower(map[c])), room.ToString());
            }

            // Only the table stands between the hall and the sealed door.
            Assert.AreEqual(1, map.Path(new Cell(10, 7), new Cell(19, 7)).Count(c => char.IsLower(map[c])));
        }
    }
}
