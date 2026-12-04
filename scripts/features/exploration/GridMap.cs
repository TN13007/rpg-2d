using System;

namespace RPG2D.Features.Exploration
{
    /// <summary>
    /// A small immutable grid used by the map prototype.
    /// A dot represents a walkable cell; any other character is blocked.
    /// </summary>
    public sealed class GridMap
    {
        private readonly string[] _rows;

        public GridMap(string[] rows)
        {
            ArgumentNullException.ThrowIfNull(rows);

            if (rows.Length == 0 || string.IsNullOrEmpty(rows[0]))
            {
                throw new ArgumentException("A grid map must contain at least one non-empty row.", nameof(rows));
            }

            int width = rows[0].Length;
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y] is null || rows[y].Length != width)
                {
                    throw new ArgumentException("All grid map rows must have the same width.", nameof(rows));
                }
            }

            _rows = (string[])rows.Clone();
            Width = width;
            Height = rows.Length;
        }

        public int Width { get; }
        public int Height { get; }

        public bool IsWalkable(int x, int y)
        {
            return x >= 0 &&
                   x < Width &&
                   y >= 0 &&
                   y < Height &&
                   _rows[y][x] == '.';
        }

        public bool TryMove(
            int currentX,
            int currentY,
            int deltaX,
            int deltaY,
            out int nextX,
            out int nextY)
        {
            nextX = currentX;
            nextY = currentY;

            if (Math.Abs(deltaX) + Math.Abs(deltaY) != 1)
            {
                return false;
            }

            int candidateX = currentX + deltaX;
            int candidateY = currentY + deltaY;

            if (!IsWalkable(candidateX, candidateY))
            {
                return false;
            }

            nextX = candidateX;
            nextY = candidateY;
            return true;
        }
    }
}
