using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds the cheapest road from any start tile to the single destination tile with Dijkstra's algorithm.
/// Every WayPath under the object tagged "Path" is a node, road tiles next to each other are connected.
/// </summary>
public class PathFinder : MonoBehaviour
{
    const float TileSize = 10f;

    [Tooltip("The only end of the level: every enemy walks to this tile")]
    [SerializeField] Vector2Int destinationCoordinates;

    [Header("Cost of a road tile = 1 + towerCost for every tower in range")]
    [Tooltip("0 = enemies always take the shortest road")]
    [SerializeField] float towerCost = 0.25f;
    [SerializeField] float towerRange = 15f;

    static readonly Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    Dictionary<Vector2Int, WayPath> roads;

    /// <summary>The castle.</summary>
    public static Vector2Int Destination { get; private set; }

    void Awake()
    {
        Destination = destinationCoordinates;
    }

    public static Vector2Int ToCoordinates(Vector3 position)
    {
        return new Vector2Int(Mathf.RoundToInt(position.x / TileSize), Mathf.RoundToInt(position.z / TileSize));
    }

    /// <summary>Returns the tiles from start to the destination, or an empty list when there is no route.</summary>
    public List<WayPath> FindRoute(Vector2Int start)
    {
        if (roads == null) CollectRoads();

        List<WayPath> route = new List<WayPath>();

        if (!roads.ContainsKey(start) || !roads.ContainsKey(destinationCoordinates))
        {
            Debug.LogError($"No road tile at start {start} or destination {destinationCoordinates}", this);
            return route;
        }

        Dictionary<Vector2Int, Vector2Int> cameFrom = Dijkstra(start);

        if (start != destinationCoordinates && !cameFrom.ContainsKey(destinationCoordinates))
        {
            Debug.LogError($"The road from {start} does not reach {destinationCoordinates}", this);
            return route;
        }

        Vector2Int current = destinationCoordinates;
        route.Add(roads[current]);

        while (current != start)
        {
            current = cameFrom[current];
            route.Add(roads[current]);
        }

        route.Reverse();
        return route;
    }

    Dictionary<Vector2Int, Vector2Int> Dijkstra(Vector2Int start)
    {
        Dictionary<Vector2Int, float> distance = new Dictionary<Vector2Int, float> { [start] = 0f };
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        List<Vector2Int> open = new List<Vector2Int> { start };
        ToargetLocator[] towers = FindObjectsOfType<ToargetLocator>();

        while (open.Count > 0)
        {
            // Take the unvisited tile with the smallest total cost
            int best = 0;
            for (int i = 1; i < open.Count; i++)
            {
                if (distance[open[i]] < distance[open[best]]) best = i;
            }

            Vector2Int current = open[best];
            open.RemoveAt(best);
            visited.Add(current);

            if (current == destinationCoordinates) break;

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;

                if (visited.Contains(next) || !roads.TryGetValue(next, out WayPath tile)) continue;

                float newDistance = distance[current] + TileCost(tile, towers);
                bool known = distance.TryGetValue(next, out float oldDistance);

                if (known && newDistance >= oldDistance) continue;

                distance[next] = newDistance;
                cameFrom[next] = current;
                if (!known) open.Add(next);
            }
        }

        return cameFrom;
    }

    float TileCost(WayPath tile, ToargetLocator[] towers)
    {
        float cost = 1f;

        foreach (ToargetLocator tower in towers)
        {
            if (Vector3.Distance(tower.transform.position, tile.transform.position) < towerRange)
            {
                cost += towerCost;
            }
        }

        return cost;
    }

    void CollectRoads()
    {
        roads = new Dictionary<Vector2Int, WayPath>();

        foreach (Transform child in GameObject.FindGameObjectWithTag("Path").transform)
        {
            if (child.TryGetComponent(out WayPath wayPath))
            {
                roads[ToCoordinates(child.position)] = wayPath;
            }
        }
    }
}
