using RPG2D.Features.Exploration;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class GridMapTests
    {
        private static GridMap CreateMap()
        {
            return new GridMap(new[]
            {
                "#######",
                "#.....#",
                "#.#.#.#",
                "#.....#",
                "#.....#",
                "#.....#",
                "#######"
            });
        }

        [Fact]
        public void TryMove_AllowsOneCellInFourCardinalDirections()
        {
            GridMap map = CreateMap();

            Assert.True(map.TryMove(3, 3, 0, -1, out int upX, out int upY));
            Assert.Equal((3, 2), (upX, upY));

            Assert.True(map.TryMove(3, 3, 0, 1, out int downX, out int downY));
            Assert.Equal((3, 4), (downX, downY));

            Assert.True(map.TryMove(3, 3, -1, 0, out int leftX, out int leftY));
            Assert.Equal((2, 3), (leftX, leftY));

            Assert.True(map.TryMove(3, 3, 1, 0, out int rightX, out int rightY));
            Assert.Equal((4, 3), (rightX, rightY));
        }

        [Fact]
        public void TryMove_RejectsBlockedCellsAndKeepsPosition()
        {
            GridMap map = CreateMap();

            Assert.False(map.TryMove(2, 1, 0, 1, out int nextX, out int nextY));
            Assert.Equal((2, 1), (nextX, nextY));
        }

        [Fact]
        public void TryMove_RejectsMapBounds()
        {
            GridMap map = CreateMap();

            Assert.False(map.TryMove(1, 1, 0, -1, out int nextX, out int nextY));
            Assert.Equal((1, 1), (nextX, nextY));
        }

        [Fact]
        public void TryMove_RejectsDiagonalAndMultiCellMoves()
        {
            GridMap map = CreateMap();

            Assert.False(map.TryMove(3, 3, 1, 1, out _, out _));
            Assert.False(map.TryMove(3, 3, 2, 0, out _, out _));
        }
    }
}
