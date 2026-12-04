using System;

namespace RPG2D.Features.Exploration
{
    /// <summary>
    /// Applies one-cell, four-direction movement rules to a grid whose walkability
    /// is supplied by the caller (for example, from a Godot TileMapLayer).
    /// </summary>
    public static class GridMap
    {
        public static bool TryMove(
            int currentX,
            int currentY,
            int deltaX,
            int deltaY,
            Func<int, int, bool> isWalkable,
            out int nextX,
            out int nextY)
        {
            ArgumentNullException.ThrowIfNull(isWalkable);

            nextX = currentX;
            nextY = currentY;

            if (Math.Abs(deltaX) + Math.Abs(deltaY) != 1)
            {
                return false;
            }

            int candidateX = currentX + deltaX;
            int candidateY = currentY + deltaY;

            if (!isWalkable(candidateX, candidateY))
            {
                return false;
            }

            nextX = candidateX;
            nextY = candidateY;
            return true;
        }
    }
}
