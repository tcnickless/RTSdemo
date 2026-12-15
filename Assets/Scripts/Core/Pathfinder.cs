using System.Collections.Generic;
using UnityEngine;

namespace Riverhold
{
    /// <summary>
    /// Lightweight grid pathfinder over the 88 x 88 battlefield. Terrain (rivers/bridges) is static;
    /// buildings register dynamic blocked rectangles. Units follow the simplified waypoints with local steering.
    /// </summary>
    public static class Pathfinder
    {
        public const float Cell = 1f;
        public const int W = 88;
        public const int H = 88;
        public const float OriginX = -44f;
        public const float OriginZ = -44f;
        const float Sqrt2 = 1.41421356f;
        const float Clearance = 0.28f;

        static bool[] staticWalk;
        static int[] blockCount;
        static float[] gScore;
        static int[] parent;
        static int[] stamp;
        static int[] closed;
        static int curStamp;
        static int[] heapIdx;
        static float[] heapF;
        static int heapCount;
        static bool initialized;

        public static void Init()
        {
            staticWalk = new bool[W * H];
            blockCount = new int[W * H];
            gScore = new float[W * H];
            parent = new int[W * H];
            stamp = new int[W * H];
            closed = new int[W * H];
            heapIdx = new int[1024];
            heapF = new float[1024];
            curStamp = 0;
            for (int z = 0; z < H; z++)
            {
                for (int x = 0; x < W; x++)
                {
                    float wx = OriginX + (x + 0.5f) * Cell;
                    float wz = OriginZ + (z + 0.5f) * Cell;
                    staticWalk[z * W + x] = MapData.IsWalkableTerrain(wx, wz);
                }
            }
            initialized = true;
        }

        public static void ResetDynamic()
        {
            if (!initialized) Init();
            System.Array.Clear(blockCount, 0, blockCount.Length);
            curStamp = 0;
        }

        static void EnsureInit()
        {
            if (!initialized) Init();
        }

        public static int Index(int cx, int cz) { return cz * W + cx; }
        public static bool InBounds(int cx, int cz) { return cx >= 0 && cz >= 0 && cx < W && cz < H; }

        public static bool IsCellWalkable(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= W || cz >= H) return false;
            int i = cz * W + cx;
            return staticWalk[i] && blockCount[i] == 0;
        }

        static bool CellAtRaw(float x, float z)
        {
            int cx = Mathf.FloorToInt((x - OriginX) / Cell);
            int cz = Mathf.FloorToInt((z - OriginZ) / Cell);
            return IsCellWalkable(cx, cz);
        }

        /// <summary>Checks a small footprint around (x,z) so units do not clip water or buildings.</summary>
        public static bool IsWalkableWorld(float x, float z)
        {
            EnsureInit();
            if (!CellAtRaw(x, z)) return false;
            if (!CellAtRaw(x + Clearance, z)) return false;
            if (!CellAtRaw(x - Clearance, z)) return false;
            if (!CellAtRaw(x, z + Clearance)) return false;
            if (!CellAtRaw(x, z - Clearance)) return false;
            return true;
        }

        public static void AddBlockedRect(Vector3 center, float halfX, float halfZ, int delta)
        {
            EnsureInit();
            int x0 = Mathf.FloorToInt((center.x - halfX - OriginX) / Cell);
            int x1 = Mathf.FloorToInt((center.x + halfX - OriginX) / Cell);
            int z0 = Mathf.FloorToInt((center.z - halfZ - OriginZ) / Cell);
            int z1 = Mathf.FloorToInt((center.z + halfZ - OriginZ) / Cell);
            for (int cz = z0; cz <= z1; cz++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!InBounds(cx, cz)) continue;
                    // Only block a cell when the rectangle actually reaches into it.
                    float minX = OriginX + cx * Cell;
                    float maxX = minX + Cell;
                    float minZ = OriginZ + cz * Cell;
                    float maxZ = minZ + Cell;
                    if (maxX <= center.x - halfX || minX >= center.x + halfX) continue;
                    if (maxZ <= center.z - halfZ || minZ >= center.z + halfZ) continue;
                    int i = cz * W + cx;
                    blockCount[i] = Mathf.Max(0, blockCount[i] + delta);
                }
            }
        }

        public static Vector3 CellCenter(int idx)
        {
            int cx = idx % W;
            int cz = idx / W;
            return new Vector3(OriginX + (cx + 0.5f) * Cell, 0f, OriginZ + (cz + 0.5f) * Cell);
        }

        /// <summary>Searches outward for the nearest walkable cell to a world position.</summary>
        public static int FindNearestCell(Vector3 pos, int maxRadius = 16)
        {
            EnsureInit();
            int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - OriginX) / Cell), 0, W - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - OriginZ) / Cell), 0, H - 1);
            if (IsCellWalkable(cx, cz)) return Index(cx, cz);

            int best = -1;
            float bestDist = float.MaxValue;
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        int nx = cx + dx;
                        int nz = cz + dz;
                        if (!IsCellWalkable(nx, nz)) continue;
                        float wx = OriginX + (nx + 0.5f) * Cell;
                        float wz = OriginZ + (nz + 0.5f) * Cell;
                        float d = (wx - pos.x) * (wx - pos.x) + (wz - pos.z) * (wz - pos.z);
                        if (d < bestDist) { bestDist = d; best = Index(nx, nz); }
                    }
                }
                if (best >= 0) return best;
            }
            return -1;
        }

        public static Vector3 NearestWalkablePoint(Vector3 pos, int maxRadius = 16)
        {
            int idx = FindNearestCell(pos, maxRadius);
            if (idx < 0) return pos;
            return CellCenter(idx);
        }

        /// <summary>Raw cell-line test, used for path smoothing and short line-of-sight checks.</summary>
        public static bool LineClear(Vector3 a, Vector3 b)
        {
            EnsureInit();
            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < 0.001f) return CellAtRaw(a.x, a.z);
            int steps = Mathf.CeilToInt(dist / 0.25f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!CellAtRaw(a.x + dx * t, a.z + dz * t)) return false;
            }
            return true;
        }

        static void HeapPush(int idx, float f)
        {
            if (heapCount >= heapIdx.Length)
            {
                int newCap = heapIdx.Length * 2;
                System.Array.Resize(ref heapIdx, newCap);
                System.Array.Resize(ref heapF, newCap);
            }
            int i = heapCount++;
            heapIdx[i] = idx;
            heapF[i] = f;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (heapF[p] <= heapF[i]) break;
                SwapHeap(i, p);
                i = p;
            }
        }

        static int HeapPop()
        {
            int top = heapIdx[0];
            heapCount--;
            if (heapCount > 0)
            {
                heapIdx[0] = heapIdx[heapCount];
                heapF[0] = heapF[heapCount];
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1;
                    int r = l + 1;
                    int smallest = i;
                    if (l < heapCount && heapF[l] < heapF[smallest]) smallest = l;
                    if (r < heapCount && heapF[r] < heapF[smallest]) smallest = r;
                    if (smallest == i) break;
                    SwapHeap(i, smallest);
                    i = smallest;
                }
            }
            return top;
        }

        static void SwapHeap(int a, int b)
        {
            int ti = heapIdx[a]; heapIdx[a] = heapIdx[b]; heapIdx[b] = ti;
            float tf = heapF[a]; heapF[a] = heapF[b]; heapF[b] = tf;
        }

        static float Heuristic(int x, int z, int gx, int gz)
        {
            int dx = Mathf.Abs(x - gx);
            int dz = Mathf.Abs(z - gz);
            int mn = Mathf.Min(dx, dz);
            int mx = Mathf.Max(dx, dz);
            return (mx - mn) + mn * Sqrt2;
        }

        static int[] neighborDx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static int[] neighborDz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>
        /// Finds a walkable route from start to goal. Waypoints are written into result (cleared first).
        /// Returns false only when no route exists.
        /// </summary>
        public static bool FindPath(Vector3 start, Vector3 goal, List<Vector3> result)
        {
            EnsureInit();
            result.Clear();
            int startCell = FindNearestCell(start, 16);
            int goalCell = FindNearestCell(goal, 20);
            if (startCell < 0 || goalCell < 0) return false;

            // If the goal is on open ground, aim for the exact click point; otherwise use the nearest cell.
            Vector3 exactGoal = goal;
            bool exactOk = CellAtRaw(goal.x, goal.z) && IsWalkableWorld(goal.x, goal.z);
            if (!exactOk) exactGoal = CellCenter(goalCell);

            if (startCell == goalCell)
            {
                if ((exactGoal - start).sqrMagnitude > 0.04f) result.Add(exactGoal);
                return true;
            }

            curStamp++;
            if (curStamp == int.MaxValue) { System.Array.Clear(stamp, 0, stamp.Length); System.Array.Clear(closed, 0, closed.Length); curStamp = 1; }
            heapCount = 0;

            int sx = startCell % W, sz = startCell / W;
            int gx = goalCell % W, gz = goalCell / W;

            stamp[startCell] = curStamp;
            gScore[startCell] = 0f;
            parent[startCell] = -1;
            HeapPush(startCell, Heuristic(sx, sz, gx, gz));

            bool found = false;
            int guard = 0;
            while (heapCount > 0 && guard++ < 30000)
            {
                int cur = HeapPop();
                if (closed[cur] == curStamp) continue;
                closed[cur] = curStamp;
                if (cur == goalCell) { found = true; break; }

                int cx = cur % W;
                int cz = cur / W;
                float cg = gScore[cur];
                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + neighborDx[d];
                    int nz = cz + neighborDz[d];
                    if (!IsCellWalkable(nx, nz)) continue;
                    if (d >= 4)
                    {
                        // Do not squeeze diagonally between two blocked corners.
                        if (!IsCellWalkable(cx + neighborDx[d], cz) || !IsCellWalkable(cx, cz + neighborDz[d])) continue;
                    }
                    int ni = nz * W + nx;
                    if (closed[ni] == curStamp) continue;
                    float cost = d >= 4 ? Sqrt2 : 1f;
                    float tentative = cg + cost;
                    if (stamp[ni] != curStamp || tentative < gScore[ni])
                    {
                        stamp[ni] = curStamp;
                        gScore[ni] = tentative;
                        parent[ni] = cur;
                        HeapPush(ni, tentative + Heuristic(nx, nz, gx, gz));
                    }
                }
            }

            if (!found) return false;

            // Reconstruct cell chain from goal back to start.
            var cells = new List<int>(32);
            int c = goalCell;
            int safety = 0;
            while (c != -1 && safety++ < 10000)
            {
                cells.Add(c);
                if (c == startCell) break;
                c = parent[c];
            }
            cells.Reverse();

            // Greedy string-pulling: jump to the furthest cell visible from the current anchor.
            int anchor = 0;
            while (anchor < cells.Count - 1)
            {
                int far = cells.Count - 1;
                Vector3 from = CellCenter(cells[anchor]);
                while (far > anchor + 1 && !LineClear(from, CellCenter(cells[far]))) far--;
                result.Add(CellCenter(cells[far]));
                anchor = far;
            }

            // Replace/augment the last waypoint with the exact click point when it is open.
            Vector3 last = result.Count > 0 ? result[result.Count - 1] : start;
            if (exactOk)
            {
                if ((exactGoal - last).sqrMagnitude > 0.01f && LineClear(last, exactGoal))
                {
                    if (result.Count > 0 && Vector3.Distance(result[result.Count - 1], exactGoal) < 0.05f)
                        result[result.Count - 1] = exactGoal;
                    else
                        result.Add(exactGoal);
                }
            }
            return true;
        }
    }
}
