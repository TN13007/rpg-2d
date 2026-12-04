using System.Collections.Generic;
using RPG2D.Features.Exploration;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class GridMapTests
    {
        private static HashSet<(int X, int Y)> CreateWalkableCells()
        {
            return new HashSet<(int X, int Y)>
            {
                (3, 2),
                (3, 4),
                (2, 3),
                (4, 3),
                (1, 1)
            };
        }

        [Fact]
        public void TryMove_AllowsOneCellInFourCardinalDirections()
        {
            HashSet<(int X, int Y)> walkable = CreateWalkableCells();

            Assert.True(GridMap.TryMove(3, 3, 0, -1, (x, y) => walkable.Contains((x, y)), out int upX, out int upY));
            Assert.Equal((3, 2), (upX, upY));

            Assert.True(GridMap.TryMove(3, 3, 0, 1, (x, y) => walkable.Contains((x, y)), out int downX, out int downY));
            Assert.Equal((3, 4), (downX, downY));

            Assert.True(GridMap.TryMove(3, 3, -1, 0, (x, y) => walkable.Contains((x, y)), out int leftX, out int leftY));
            Assert.Equal((2, 3), (leftX, leftY));

            Assert.True(GridMap.TryMove(3, 3, 1, 0, (x, y) => walkable.Contains((x, y)), out int rightX, out int rightY));
            Assert.Equal((4, 3), (rightX, rightY));
        }

        [Fact]
        public void TryMove_RejectsBlockedCellsAndKeepsPosition()
        {
            HashSet<(int X, int Y)> walkable = CreateWalkableCells();

            Assert.False(GridMap.TryMove(3, 3, 0, -1, (x, y) => false, out int nextX, out int nextY));
            Assert.Equal((3, 3), (nextX, nextY));
        }

        [Fact]
        public void TryMove_RejectsEmptyCellsAndMapBounds()
        {
            HashSet<(int X, int Y)> walkable = CreateWalkableCells();

            Assert.False(GridMap.TryMove(1, 1, 0, -1, (x, y) => walkable.Contains((x, y)), out int nextX, out int nextY));
            Assert.Equal((1, 1), (nextX, nextY));

            Assert.False(GridMap.TryMove(3, 3, 1, 0, (x, y) => false, out nextX, out nextY));
            Assert.Equal((3, 3), (nextX, nextY));
        }

        [Fact]
        public void TryMove_RejectsDiagonalAndMultiCellMoves()
        {
            HashSet<(int X, int Y)> walkable = CreateWalkableCells();
            System.Func<int, int, bool> isWalkable = (x, y) => walkable.Contains((x, y));

            Assert.False(GridMap.TryMove(3, 3, 1, 1, isWalkable, out _, out _));
            Assert.False(GridMap.TryMove(3, 3, 2, 0, isWalkable, out _, out _));
        }
    }
}
