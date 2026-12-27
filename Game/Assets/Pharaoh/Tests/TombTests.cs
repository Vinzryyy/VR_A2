using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pharaoh.Core;

namespace Pharaoh.Tests
{
    public sealed class TombTests
    {
        private static readonly TreasureKind[] Kinds = (TreasureKind[])Enum.GetValues(typeof(TreasureKind));
        private static TombMap Map => new(File.ReadAllText("Assets/Pharaoh/Level/tomb.txt"));

        private static TombProgress WithAllTreasures()
        {
            var progress = new TombProgress();
            foreach (TreasureKind kind in Kinds) progress.Place(kind, kind);
            return progress;
        }

        [Test]
        public void EveryOpenCellCanBeReachedFromTheStart()
        {
            TombMap map = Map;
            foreach (Cell cell in map.OpenCells()) Assert.IsNotEmpty(map.Path(new Cell(1, 7), cell), cell.ToString());
        }

        [Test]
        public void TheHallDoorAndTheGateCannotBeWalkedAround()
        {
            TombMap map = Map;
            Assert.IsEmpty(map.Path(new Cell(1, 7), new Cell(17, 7), c => map[c] == TombMap.HallDoor));
            Assert.IsEmpty(map.Path(new Cell(1, 7), new Cell(17, 1), c => map[c] == TombMap.Gate));
        }

        [Test]
        public void PathStepsAreNeighbours()
        {
            var path = Map.Path(new Cell(1, 7), new Cell(1, 14));
            for (int i = 1; i < path.Count; i++)
                Assert.AreEqual(1, Math.Abs(path[i].X - path[i - 1].X) + Math.Abs(path[i].Row - path[i - 1].Row));
        }

        [Test]
        public void StoryRunsInOrder()
        {
            var progress = new TombProgress();
            var steps = new System.Collections.Generic.List<Step>();
            progress.StepChanged += steps.Add;
            progress.ReachHall();
            progress.HearGuard();
            foreach (TreasureKind kind in Kinds) Assert.IsTrue(progress.Place(kind, kind));
            Assert.IsTrue(progress.OpenBarrel(Sign.Feather));
            Assert.IsTrue(progress.PressPlate(Sign.Ankh));
            progress.EnterPortal();
            CollectionAssert.AreEqual(Enum.GetValues(typeof(Step)).Cast<Step>().Skip(1), steps);
        }

        [Test]
        public void HallOpensOnceAndOnlyWithAllFive()
        {
            var progress = new TombProgress();
            int opened = 0;
            progress.HallOpened += () => opened++;
            foreach (TreasureKind kind in Kinds)
            {
                Assert.AreEqual(0, opened);
                progress.Place(kind, kind);
            }

            progress.Place(Kinds[0], Kinds[0]);
            Assert.AreEqual(1, opened);
        }

        [Test]
        public void WrongPedestalChangesNothingButCounts()
        {
            var progress = new TombProgress();
            Assert.IsFalse(progress.Place(TreasureKind.Rose, TreasureKind.Web));
            Assert.AreEqual(0, progress.Placed);
            Assert.AreEqual(1, progress.WrongTries);
        }

        [Test]
        public void OnlyTheFeatherAndTheAnkhAreRight()
        {
            foreach (Sign sign in Enum.GetValues(typeof(Sign)))
            {
                TombProgress progress = WithAllTreasures();
                Assert.AreEqual(sign == Sign.Feather, progress.OpenBarrel(sign));
                progress.OpenBarrel(Sign.Feather);
                Assert.AreEqual(sign == Sign.Ankh, progress.PressPlate(sign));
            }
        }

        [Test]
        public void PlatesAndPortalAreDeadWithoutTheScarab()
        {
            TombProgress progress = WithAllTreasures();
            Assert.IsFalse(progress.PressPlate(Sign.Ankh));
            progress.EnterPortal();
            Assert.AreEqual(Step.FindScarab, progress.Step);
        }

        [Test]
        public void TreasuresPlacedBeforeTheTalkStillCount() => Assert.AreEqual(Step.FindScarab, WithAllTreasures().Step);
    }
}
