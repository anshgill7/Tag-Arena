using System;
using System.Collections.Generic;
using UnityEngine;

namespace TagGame.AI
{
    public class NavNode
    {
        public int id;
        public Vector3 position;
        public int gx;
        public int gz;
        public bool isRampNode;
        public readonly List<int> neighbors = new List<int>(8);
        public readonly List<float> neighborCosts = new List<float>(8);

        public int ExitCount => neighbors.Count;
    }

    /// <summary>
    /// Multi-layer 3D A* navigation graph built from arena geometry and Ramp_* colliders.
    /// Supports ground floor, elevated platforms/bridges/balconies, and bidirectional ramp links.
    /// </summary>
    public class ArenaNavGrid
    {
        private readonly List<NavNode> nodes = new List<NavNode>(1024);
        private readonly Dictionary<long, List<int>> cellLookup = new Dictionary<long, List<int>>();

        private float cellSize = 2.0f;
        private int gridSize = 30;
        private Vector3 gridOrigin;
        private float arenaHalfExtent = 29f;

        // Reusable A* buffers to avoid per-repath GC allocations
        private float[] gScore;
        private int[] cameFrom;
        private int[] closedStamp;
        private int[] openStamp;
        private int currentStamp;
        private readonly List<int> heapNodes = new List<int>(256);
        private readonly List<float> heapPriorities = new List<float>(256);

        public IReadOnlyList<NavNode> Nodes => nodes;
        public float CellSize => cellSize;
        public float ArenaHalfExtent => arenaHalfExtent;

        public void Build(float preferredCellSize = 2.0f)
        {
            nodes.Clear();
            cellLookup.Clear();

            arenaHalfExtent = 29f;
            GameObject floor = FindActiveFloor();
            if (floor != null && floor.TryGetComponent(out Renderer r))
            {
                arenaHalfExtent = Mathf.Max(15f, Mathf.Min(r.bounds.extents.x, r.bounds.extents.z) - 1.0f);
            }

            cellSize = arenaHalfExtent > 48f ? Mathf.Max(preferredCellSize, 2.5f) : preferredCellSize;
            gridSize = Mathf.Max(10, Mathf.FloorToInt((arenaHalfExtent * 2f) / cellSize));
            gridOrigin = new Vector3(-arenaHalfExtent, 0f, -arenaHalfExtent);

            SampleWalkableSurfaces();
            ConnectGridNeighbors();
            BuildRampChains();
            EnsureSearchBuffers();
        }

        private GameObject FindActiveFloor()
        {
            Collider[] cols = UnityEngine.Object.FindObjectsByType<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].gameObject.activeInHierarchy && cols[i].gameObject.name == "Floor")
                    return cols[i].gameObject;
            }
            return GameObject.Find("Floor");
        }

        private void SampleWalkableSurfaces()
        {
            const float probeStartY = 9.5f;
            const float probeMaxDist = 11.0f;
            const float minLayerSeparation = 1.25f;

            List<float> layerHeights = new List<float>(4);

            for (int gx = 0; gx < gridSize; gx++)
            {
                for (int gz = 0; gz < gridSize; gz++)
                {
                    Vector3 basePos = CellToWorld(gx, gz);
                    Ray ray = new Ray(new Vector3(basePos.x, probeStartY, basePos.z), Vector3.down);
                    RaycastHit[] hits = Physics.RaycastAll(ray, probeMaxDist, ~0, QueryTriggerInteraction.Ignore);
                    if (hits == null || hits.Length == 0) continue;

                    Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    layerHeights.Clear();

                    for (int h = 0; h < hits.Length; h++)
                    {
                        RaycastHit hit = hits[h];
                        if (hit.collider == null) continue;
                        if (hit.normal.y < 0.75f) continue;
                        if (hit.collider.GetComponentInParent<TagParticipant>() != null) continue;
                        string colName = hit.collider.gameObject.name;
                        // Ramps are added as explicit centerline chains so the bot never walks under or cuts off ramps
                        if (colName.StartsWith("Ramp_") || colName.StartsWith("Trim_") || colName.StartsWith("Wall_")) continue;

                        float y = hit.point.y;
                        bool duplicateLayer = false;
                        for (int k = 0; k < layerHeights.Count; k++)
                        {
                            if (Mathf.Abs(layerHeights[k] - y) < minLayerSeparation)
                            {
                                duplicateLayer = true;
                                break;
                            }
                        }
                        if (duplicateLayer) continue;

                        Vector3 standPos = new Vector3(basePos.x, y, basePos.z);
                        if (!HasStandingClearance(standPos, hit.collider)) continue;

                        layerHeights.Add(y);
                        AddNode(standPos, gx, gz, isRampNode: false);
                    }
                }
            }
        }

        private bool HasStandingClearance(Vector3 footPos, Collider supportCollider)
        {
            Vector3 p0 = footPos + Vector3.up * 0.55f;
            Vector3 p1 = footPos + Vector3.up * 1.60f;
            Collider[] overlaps = Physics.OverlapCapsule(p0, p1, 0.38f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider c = overlaps[i];
                if (c == null || c == supportCollider) continue;
                if (c.GetComponentInParent<TagParticipant>() != null) continue;
                // Any solid obstacle, wall, or low ramp underside blocks this ground cell
                return false;
            }
            return true;
        }

        private NavNode AddNode(Vector3 pos, int gx, int gz, bool isRampNode)
        {
            NavNode node = new NavNode
            {
                id = nodes.Count,
                position = pos,
                gx = gx,
                gz = gz,
                isRampNode = isRampNode
            };
            nodes.Add(node);

            if (!isRampNode)
            {
                long key = CellKey(gx, gz);
                if (!cellLookup.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>(2);
                    cellLookup[key] = list;
                }
                list.Add(node.id);
            }
            return node;
        }

        private void ConnectGridNeighbors()
        {
            int[] cardinalDx = { 1, -1, 0, 0 };
            int[] cardinalDz = { 0, 0, 1, -1 };
            int[] diagDx = { 1, 1, -1, -1 };
            int[] diagDz = { 1, -1, 1, -1 };

            for (int i = 0; i < nodes.Count; i++)
            {
                NavNode a = nodes[i];
                if (a.isRampNode) continue;

                // Cardinal connections
                for (int d = 0; d < 4; d++)
                {
                    int nx = a.gx + cardinalDx[d];
                    int nz = a.gz + cardinalDz[d];
                    TryConnectToCellLayer(a, nx, nz, maxStepY: 0.55f);
                }

                // Diagonal connections (only if both adjacent cardinal cells also have a clear layer node -> prevents wall corner-clipping)
                for (int d = 0; d < 4; d++)
                {
                    int dx = diagDx[d];
                    int dz = diagDz[d];
                    if (FindMatchingLayerNode(a.gx + dx, a.gz, a.position.y, 0.55f) < 0) continue;
                    if (FindMatchingLayerNode(a.gx, a.gz + dz, a.position.y, 0.55f) < 0) continue;
                    TryConnectToCellLayer(a, a.gx + dx, a.gz + dz, maxStepY: 0.45f);
                }
            }
        }

        private int FindMatchingLayerNode(int gx, int gz, float refY, float maxDeltaY)
        {
            if (!cellLookup.TryGetValue(CellKey(gx, gz), out List<int> list)) return -1;
            int best = -1;
            float bestDy = maxDeltaY;
            for (int i = 0; i < list.Count; i++)
            {
                float dy = Mathf.Abs(nodes[list[i]].position.y - refY);
                if (dy <= bestDy)
                {
                    bestDy = dy;
                    best = list[i];
                }
            }
            return best;
        }

        private void TryConnectToCellLayer(NavNode a, int nx, int nz, float maxStepY)
        {
            int bId = FindMatchingLayerNode(nx, nz, a.position.y, maxStepY);
            if (bId < 0 || bId == a.id) return;
            NavNode b = nodes[bId];
            if (!IsSegmentClear(a.position, b.position, 0.34f)) return;
            LinkBidirectional(a.id, b.id, Vector3.Distance(a.position, b.position));
        }

        private void BuildRampChains()
        {
            float boundLimit = Mathf.Max(10f, arenaHalfExtent - 1.1f);
            Collider[] allCols = UnityEngine.Object.FindObjectsByType<Collider>();

            for (int i = 0; i < allCols.Length; i++)
            {
                Collider col = allCols[i];
                if (col == null || !col.gameObject.activeInHierarchy || col.isTrigger) continue;
                if (!col.gameObject.name.StartsWith("Ramp_")) continue;

                Transform tr = col.transform;
                Vector3 scale = tr.lossyScale;
                Vector3 localAxis = scale.z >= scale.x ? Vector3.forward : Vector3.right;
                float halfLen = (scale.z >= scale.x ? scale.z : scale.x) * 0.5f;

                Vector3 worldAxis = tr.TransformDirection(localAxis).normalized;
                Vector3 endA = tr.position + worldAxis * halfLen;
                Vector3 endB = tr.position - worldAxis * halfLen;

                Vector3 bottom = endA.y <= endB.y ? endA : endB;
                Vector3 top = endA.y <= endB.y ? endB : endA;

                Vector3 outDir = bottom - top;
                outDir.y = 0f;
                if (outDir.sqrMagnitude > 0.001f) outDir.Normalize();

                Vector3 entryPos = bottom + outDir * 1.4f;
                entryPos.x = Mathf.Clamp(entryPos.x, -boundLimit, boundLimit);
                entryPos.z = Mathf.Clamp(entryPos.z, -boundLimit, boundLimit);
                entryPos.y = Mathf.Max(0f, bottom.y);

                Vector3 topExitPos = top - outDir * 1.1f;
                topExitPos.x = Mathf.Clamp(topExitPos.x, -boundLimit, boundLimit);
                topExitPos.z = Mathf.Clamp(topExitPos.z, -boundLimit, boundLimit);
                topExitPos.y = top.y;

                // Create centerline nodes along the ramp: entry -> intermediate ramp points -> topExit
                int segments = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(bottom, top) / 3.0f));
                NavNode entryNode = AddNode(entryPos, -1, -1, isRampNode: true);
                NavNode prev = entryNode;

                for (int s = 1; s < segments; s++)
                {
                    float t = (float)s / segments;
                    Vector3 midPos = Vector3.Lerp(bottom, top, t) + Vector3.up * 0.15f;
                    NavNode midNode = AddNode(midPos, -1, -1, isRampNode: true);
                    LinkBidirectional(prev.id, midNode.id, Vector3.Distance(prev.position, midNode.position));
                    prev = midNode;
                }

                NavNode topNode = AddNode(topExitPos, -1, -1, isRampNode: true);
                LinkBidirectional(prev.id, topNode.id, Vector3.Distance(prev.position, topNode.position));

                // Connect entryNode to nearby ground nodes and topNode to nearby platform/balcony nodes
                ConnectRampEndpointToNearbyNodes(entryNode, maxFlatDist: 3.6f, maxDeltaY: 1.0f);
                ConnectRampEndpointToNearbyNodes(topNode, maxFlatDist: 4.0f, maxDeltaY: 1.1f);
            }
        }

        private void ConnectRampEndpointToNearbyNodes(NavNode endpoint, float maxFlatDist, float maxDeltaY)
        {
            float maxFlatSq = maxFlatDist * maxFlatDist;
            int linked = 0;

            for (int i = 0; i < nodes.Count; i++)
            {
                NavNode candidate = nodes[i];
                if (candidate.id == endpoint.id || candidate.isRampNode) continue;

                float dy = Mathf.Abs(candidate.position.y - endpoint.position.y);
                if (dy > maxDeltaY) continue;

                float dx = candidate.position.x - endpoint.position.x;
                float dz = candidate.position.z - endpoint.position.z;
                float flatSq = dx * dx + dz * dz;
                if (flatSq > maxFlatSq) continue;

                if (!IsSegmentClear(endpoint.position, candidate.position, 0.28f)) continue;
                LinkBidirectional(endpoint.id, candidate.id, Vector3.Distance(endpoint.position, candidate.position));
                linked++;
            }

            // Fallback: if nothing within strict radius (e.g., narrow balcony), link to the single closest valid node on that layer
            if (linked == 0)
            {
                int bestId = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < nodes.Count; i++)
                {
                    NavNode candidate = nodes[i];
                    if (candidate.id == endpoint.id || candidate.isRampNode) continue;
                    if (Mathf.Abs(candidate.position.y - endpoint.position.y) > maxDeltaY + 0.5f) continue;
                    float d = Vector3.Distance(endpoint.position, candidate.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestId = candidate.id;
                    }
                }
                if (bestId >= 0)
                {
                    LinkBidirectional(endpoint.id, bestId, bestDist);
                }
            }
        }

        private void LinkBidirectional(int aId, int bId, float cost)
        {
            AddDirectedEdge(aId, bId, cost);
            AddDirectedEdge(bId, aId, cost);
        }

        private void AddDirectedEdge(int fromId, int toId, float cost)
        {
            NavNode from = nodes[fromId];
            for (int i = 0; i < from.neighbors.Count; i++)
            {
                if (from.neighbors[i] == toId) return;
            }
            from.neighbors.Add(toId);
            from.neighborCosts.Add(cost);
        }

        public bool IsSegmentClear(Vector3 a, Vector3 b, float radius = 0.32f)
        {
            Vector3 start = a + Vector3.up * 0.95f;
            Vector3 end = b + Vector3.up * 0.95f;
            Vector3 diff = end - start;
            float dist = diff.magnitude;
            if (dist < 0.1f) return true;

            if (Physics.SphereCast(start, radius, diff / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<TagParticipant>() != null) return true;
                return false;
            }
            return true;
        }

        public int FindNearestNode(Vector3 worldPos, bool preferSameElevation = true)
        {
            int bestId = -1;
            float bestScore = float.MaxValue;

            for (int i = 0; i < nodes.Count; i++)
            {
                Vector3 p = nodes[i].position;
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                float dy = p.y - worldPos.y;
                float yWeight = preferSameElevation ? 3.5f : 1.0f;
                float score = dx * dx + dz * dz + (dy * yWeight) * (dy * yWeight);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestId = i;
                }
            }
            return bestId;
        }

        public int GetRandomReachableNode(System.Random rng, Vector3 nearPos, float minDistance = 6f)
        {
            if (nodes.Count == 0) return -1;
            int attempts = 16;
            for (int i = 0; i < attempts; i++)
            {
                int idx = rng != null ? rng.Next(0, nodes.Count) : UnityEngine.Random.Range(0, nodes.Count);
                if (nodes[idx].isRampNode || nodes[idx].ExitCount == 0) continue;
                if (Vector3.Distance(nodes[idx].position, nearPos) >= minDistance) return idx;
            }
            return FindNearestNode(nearPos);
        }

        public bool FindPath(Vector3 startPos, Vector3 goalPos, List<Vector3> outPath, bool smoothPath = true)
        {
            outPath.Clear();
            if (nodes.Count == 0) return false;

            int startId = FindNearestNode(startPos, preferSameElevation: true);
            int goalId = FindNearestNode(goalPos, preferSameElevation: true);
            if (startId < 0 || goalId < 0) return false;

            if (startId == goalId)
            {
                outPath.Add(goalPos);
                return true;
            }

            EnsureSearchBuffers();
            currentStamp++;
            heapNodes.Clear();
            heapPriorities.Clear();

            gScore[startId] = 0f;
            cameFrom[startId] = -1;
            openStamp[startId] = currentStamp;
            HeapPush(startId, Heuristic(startId, goalId));

            bool found = false;
            int bestFallbackId = startId;
            float bestFallbackH = Heuristic(startId, goalId);

            while (heapNodes.Count > 0)
            {
                int current = HeapPop();
                if (closedStamp[current] == currentStamp) continue;
                closedStamp[current] = currentStamp;

                if (current == goalId)
                {
                    found = true;
                    break;
                }

                float hCurr = Heuristic(current, goalId);
                if (hCurr < bestFallbackH)
                {
                    bestFallbackH = hCurr;
                    bestFallbackId = current;
                }

                NavNode currNode = nodes[current];
                float currG = gScore[current];
                int neighborCount = currNode.neighbors.Count;

                for (int i = 0; i < neighborCount; i++)
                {
                    int next = currNode.neighbors[i];
                    if (closedStamp[next] == currentStamp) continue;

                    float tentativeG = currG + currNode.neighborCosts[i];
                    if (openStamp[next] != currentStamp || tentativeG < gScore[next])
                    {
                        cameFrom[next] = current;
                        gScore[next] = tentativeG;
                        openStamp[next] = currentStamp;
                        float f = tentativeG + Heuristic(next, goalId);
                        HeapPush(next, f);
                    }
                }
            }

            int endId = found ? goalId : bestFallbackId;
            List<int> rawIds = new List<int>(64);
            for (int id = endId; id != -1 && id != startId; id = cameFrom[id])
            {
                rawIds.Add(id);
                if (rawIds.Count > nodes.Count) break; // safety guard
            }
            rawIds.Reverse();

            if (rawIds.Count == 0)
            {
                outPath.Add(nodes[endId].position);
                return found;
            }

            if (!smoothPath)
            {
                for (int i = 0; i < rawIds.Count; i++) outPath.Add(nodes[rawIds[i]].position);
            }
            else
            {
                SmoothNodePath(rawIds, outPath);
            }

            // Append exact goal position if on the same elevation and clear from the final node
            if (found && outPath.Count > 0)
            {
                Vector3 last = outPath[outPath.Count - 1];
                if (Mathf.Abs(last.y - goalPos.y) < 0.7f && Vector3.Distance(last, goalPos) > 0.35f)
                {
                    outPath.Add(goalPos);
                }
            }

            return found;
        }

        private void SmoothNodePath(List<int> rawIds, List<Vector3> outPath)
        {
            int anchorIdx = 0;
            outPath.Add(nodes[rawIds[0]].position);

            while (anchorIdx < rawIds.Count - 1)
            {
                NavNode anchor = nodes[rawIds[anchorIdx]];
                int nextIdx = anchorIdx + 1;

                // Never skip ramp nodes so the bot always enters and climbs ramps along their centerline
                if (!anchor.isRampNode)
                {
                    int furthest = nextIdx;
                    int maxLookahead = Mathf.Min(rawIds.Count - 1, anchorIdx + 6);
                    for (int probe = maxLookahead; probe > nextIdx; probe--)
                    {
                        NavNode target = nodes[rawIds[probe]];
                        if (target.isRampNode) continue;
                        if (Mathf.Abs(target.position.y - anchor.position.y) > 0.45f) continue;

                        bool anyRampBetween = false;
                        for (int k = anchorIdx + 1; k < probe; k++)
                        {
                            if (nodes[rawIds[k]].isRampNode) { anyRampBetween = true; break; }
                        }
                        if (anyRampBetween) continue;

                        if (IsSegmentClear(anchor.position, target.position, 0.42f))
                        {
                            furthest = probe;
                            break;
                        }
                    }
                    nextIdx = furthest;
                }

                outPath.Add(nodes[rawIds[nextIdx]].position);
                anchorIdx = nextIdx;
            }
        }

        private float Heuristic(int aId, int bId)
        {
            return Vector3.Distance(nodes[aId].position, nodes[bId].position);
        }

        private void EnsureSearchBuffers()
        {
            int n = nodes.Count;
            if (gScore == null || gScore.Length < n)
            {
                gScore = new float[n];
                cameFrom = new int[n];
                closedStamp = new int[n];
                openStamp = new int[n];
                currentStamp = 0;
            }
        }

        private void HeapPush(int nodeId, float priority)
        {
            heapNodes.Add(nodeId);
            heapPriorities.Add(priority);
            int idx = heapNodes.Count - 1;
            while (idx > 0)
            {
                int parent = (idx - 1) >> 1;
                if (heapPriorities[idx] >= heapPriorities[parent]) break;
                SwapHeap(idx, parent);
                idx = parent;
            }
        }

        private int HeapPop()
        {
            int top = heapNodes[0];
            int last = heapNodes.Count - 1;
            heapNodes[0] = heapNodes[last];
            heapPriorities[0] = heapPriorities[last];
            heapNodes.RemoveAt(last);
            heapPriorities.RemoveAt(last);

            int count = heapNodes.Count;
            int idx = 0;
            while (true)
            {
                int left = (idx << 1) + 1;
                int right = left + 1;
                int smallest = idx;

                if (left < count && heapPriorities[left] < heapPriorities[smallest]) smallest = left;
                if (right < count && heapPriorities[right] < heapPriorities[smallest]) smallest = right;
                if (smallest == idx) break;

                SwapHeap(idx, smallest);
                idx = smallest;
            }
            return top;
        }

        private void SwapHeap(int a, int b)
        {
            int tn = heapNodes[a];
            heapNodes[a] = heapNodes[b];
            heapNodes[b] = tn;

            float tp = heapPriorities[a];
            heapPriorities[a] = heapPriorities[b];
            heapPriorities[b] = tp;
        }

        private Vector3 CellToWorld(int gx, int gz)
        {
            return new Vector3(gridOrigin.x + (gx + 0.5f) * cellSize, 0f, gridOrigin.z + (gz + 0.5f) * cellSize);
        }

        private static long CellKey(int gx, int gz)
        {
            return ((long)gx << 32) ^ (uint)gz;
        }
    }
}
