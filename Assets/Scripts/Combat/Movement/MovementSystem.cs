using UnityEngine;

public static class MovementSystem
{
    public static bool TryMoveHero(BattleContext ctx, int heroIndex, MoveDir dir)
    {
        if (ctx == null || ctx.HeroPositions == null) return false;
        if (heroIndex < 0 || heroIndex >= ctx.HeroesCount) return false;


        Vector2Int delta = DirToDelta(dir);
        if (delta == Vector2Int.zero) return false;

        Vector2Int from = ctx.HeroPositions[heroIndex];
        Vector2Int to = from + delta;

        if (!InBounds(to, ctx.HeroBoardSize))
            return false;

        if (IsOccupiedByOtherHero(ctx, heroIndex, to))
            return false;


        ctx.HeroPositions[heroIndex] = to;
        return true;
    }

    public static bool IsOccupiedByOtherHero(BattleContext ctx, int movingHeroIndex, Vector2Int pos)
    {
        for (int i = 0; i < ctx.HeroesCount; i++)
        {
            if (i == movingHeroIndex) continue;
            if (ctx.HeroPositions[i] == pos) return true;
        }
        return false;
    }

    public static bool InBounds(Vector2Int p, Vector2Int size)
    {
        return p.x >= 0 && p.y >= 0 && p.x < size.x && p.y < size.y;
    }

    public static Vector2Int DirToDelta(MoveDir dir)
    {
        return dir switch
        {
            MoveDir.Up => new Vector2Int(0, 1),
            MoveDir.Down => new Vector2Int(0, -1),
            MoveDir.Left => new Vector2Int(-1, 0),
            MoveDir.Right => new Vector2Int(1, 0),
            _ => Vector2Int.zero 
        };
    }
}
