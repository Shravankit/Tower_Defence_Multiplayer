using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Enemy))]
public class EnemyMovement : MonoBehaviour
{

    [SerializeField] List<WayPath> path = new List<WayPath>();
    [SerializeField][Range(0f, 5f)] float Speed;
    Enemy enemy;

    PathFinder pathFinder;
    Vector2Int? startCoordinates;
    int tile;
    float percent;

    public float SpeedMultiplier { get; set; } = 1f;

    /// <summary>Road that is left to the castle.</summary>
    public float TilesLeft => path.Count - tile - percent;

    /// <summary>World units per second, so towers can aim ahead.</summary>
    public Vector3 Velocity => tile == 0 ? Vector3.zero : transform.forward * (10f * Speed * SpeedMultiplier);

    // Without this the enemy starts at the first tile of the path
    public void SetStart(Vector2Int coordinates)
    {
        startCoordinates = coordinates;
    }

    void OnEnable()
    {
        tile = 0;
        percent = 0f;
        FindPath();
        ReturnPosition();
        StartCoroutine(EnemyIntendedPath());
    }

    private void Start()
    {
        enemy = GetComponentInChildren<Enemy>();
        if (enemy == null)
        {
            Debug.LogError("Enemy component not found on the same GameObject as EnemyMovement.");
        }
    }

    void FindPath()
    {
        path.Clear();
        GameObject parent = GameObject.FindGameObjectWithTag("Path");

        foreach (Transform child in parent.transform)
        {
            WayPath waypath = child.GetComponent<WayPath>();

            if (waypath != null)
            {
                path.Add(waypath);
            }
        }

        if (pathFinder == null) pathFinder = FindObjectOfType<PathFinder>();

        // Scenes without a PathFinder keep following the tiles in hierarchy order
        if (pathFinder == null || path.Count == 0) return;

        Vector2Int start = startCoordinates ?? PathFinder.ToCoordinates(path[0].transform.position);
        path = pathFinder.FindRoute(start);
    }

    void ReturnPosition()
    {
        if (path.Count == 0) return;

        transform.position = path[0].transform.position;
    }


    void FinishPath()
    {
        gameObject.SetActive(false);
        enemy.GoldWithdraw();
    }
    IEnumerator EnemyIntendedPath()
    {

        if (path.Count == 0)
        {
            Debug.LogWarning("No paths found. Exiting EnemyIntendedPath.");
            yield break;
        }
        for (tile = 0; tile < path.Count; tile++)
        {

            Vector3 startPosition = transform.position;
            Vector3 endPosition = path[tile].transform.position;
            percent = 0f;

            transform.LookAt(endPosition);

            while (percent < 1f)
            {
                percent += Time.deltaTime * Speed * SpeedMultiplier;
                transform.position = Vector3.Lerp(startPosition, endPosition, percent);
                yield return null;
            }
        }
        FinishPath();
    }
}
