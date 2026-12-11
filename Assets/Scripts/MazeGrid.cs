using System.Collections.Generic;
using UnityEngine;

// Stores the maze layout of a level so the Hunter can find its way to the player.
public class MazeGrid : MonoBehaviour
{
    public int width;
    public int height;
    public float cellSize = 5.5f;
    public Vector2 origin;          // world x,z of the maze's bottom-left corner
    public string hWalls;           // '1' = wall on horizontal edge (i, j), index j * width + i,  j in 0..height
    public string vWalls;           // '1' = wall on vertical edge (i, j),   index j * (width + 1) + i, i in 0..width

    int[] dist;
    Vector2Int lastTarget = new Vector2Int(-999, -999);

    public Vector2Int CellOf(Vector3 p)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt((p.x - origin.x) / cellSize), 0, width - 1);
        int z = Mathf.Clamp(Mathf.FloorToInt((p.z - origin.y) / cellSize), 0, height - 1);
        return new Vector2Int(x, z);
    }

    public Vector3 CenterOf(Vector2Int c, float y)
    {
        return new Vector3(origin.x + (c.x + 0.5f) * cellSize, y, origin.y + (c.y + 0.5f) * cellSize);
    }

    bool H(int i, int j) { int k = j * width + i; return k >= 0 && k < hWalls.Length && hWalls[k] == '1'; }
    bool V(int i, int j) { int k = j * (width + 1) + i; return k >= 0 && k < vWalls.Length && vWalls[k] == '1'; }

    public IEnumerable<Vector2Int> Neighbours(Vector2Int c)
    {
        if (c.x + 1 < width && !V(c.x + 1, c.y)) yield return new Vector2Int(c.x + 1, c.y);
        if (c.x - 1 >= 0 && !V(c.x, c.y)) yield return new Vector2Int(c.x - 1, c.y);
        if (c.y + 1 < height && !H(c.x, c.y + 1)) yield return new Vector2Int(c.x, c.y + 1);
        if (c.y - 1 >= 0 && !H(c.x, c.y)) yield return new Vector2Int(c.x, c.y - 1);
    }

    void BuildDistances(Vector2Int target)
    {
        if (dist == null || dist.Length != width * height) dist = new int[width * height];
        for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
        var q = new Queue<Vector2Int>();
        dist[target.y * width + target.x] = 0;
        q.Enqueue(target);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            int d = dist[c.y * width + c.x];
            foreach (var n in Neighbours(c))
            {
                int k = n.y * width + n.x;
                if (dist[k] > d + 1) { dist[k] = d + 1; q.Enqueue(n); }
            }
        }
        lastTarget = target;
    }

    // Where should something standing at 'from' walk next to reach 'to'?
    public Vector3 NextStep(Vector3 from, Vector3 to)
    {
        var a = CellOf(from);
        var b = CellOf(to);
        if (a == b) return new Vector3(to.x, from.y, to.z);
        if (b != lastTarget) BuildDistances(b);

        Vector2Int best = a;
        int bestD = dist[a.y * width + a.x];
        foreach (var n in Neighbours(a))
        {
            int d = dist[n.y * width + n.x];
            if (d < bestD) { bestD = d; best = n; }
        }
        Vector3 own = CenterOf(a, from.y);
        Vector3 next = CenterOf(best, from.y);
        // stay in the middle of the corridor while walking towards the next cell
        if (best.x != a.x) return new Vector3(next.x, from.y, own.z);
        if (best.y != a.y) return new Vector3(own.x, from.y, next.z);
        return own;
    }
}
