using System;
using System.Collections.Generic;

namespace FLow
{
    // Cardinal routes from both side lanes through the padded board.
    internal sealed class FlowCourierRoutes
    {
        private readonly int stride;
        private readonly int rows;
        private readonly int[] parent;
        private readonly int[] distance;
        private static readonly (int X, int Y)[] Directions = { (0, -1), (-1, 0), (1, 0), (0, 1) };

        public FlowCourierRoutes(int width, int height, Func<int, int, bool> occupied)
        {
            stride = width + 2;
            rows = height + 2;
            parent = new int[stride * rows];
            distance = new int[parent.Length];
            Array.Fill(parent, -1);
            var frontier = new Queue<int>();
            for (int y = 0; y < rows; y++)
            {
                Add(y * stride);
                Add(y * stride + stride - 1);
            }
            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                foreach (var direction in Directions)
                {
                    int x = current % stride + direction.X;
                    int y = current / stride + direction.Y;
                    if (x < 0 || x >= stride || y < 0 || y >= rows) continue;
                    int next = y * stride + x;
                    if (parent[next] != -1 || occupied(x - 1, y - 1)) continue;
                    parent[next] = current;
                    distance[next] = distance[current] + 1;
                    frontier.Enqueue(next);
                }
            }

            void Add(int index)
            {
                parent[index] = index;
                frontier.Enqueue(index);
            }
        }

        public bool CanReach(int x, int y) => FindApproach(x, y) >= 0;

        public bool TryBuild(int x, int y, List<(int X, int Y)> route)
        {
            route.Clear();
            int current = FindApproach(x, y);
            if (current < 0) return false;
            route.Add((x, y));
            while (true)
            {
                route.Add((current % stride - 1, current / stride - 1));
                int previous = parent[current];
                if (previous == current) break;
                current = previous;
            }
            route.Reverse();
            return true;
        }

        private int FindApproach(int x, int y)
        {
            int best = -1;
            foreach (var direction in Directions)
            {
                int index = (y + 1 + direction.Y) * stride + x + 1 + direction.X;
                if (parent[index] < 0 || (best >= 0 && distance[index] >= distance[best])) continue;
                best = index;
            }
            return best;
        }
    }
}
