using UnityEngine;

public class WayPathMultiplayer : MonoBehaviour
{
    [SerializeField] bool isPlaceable;

    [SerializeField] MultiplayerManager multiplayerManager;

    [Header("MultiplayerId")]
    [SerializeField] string ID;

    public bool IsPlaceable
    {
        get
        {
            return isPlaceable;
        }
        set
        {
            isPlaceable = value;
        }
    }

    /// <summary>
    /// Awake is called when the script instance is being loaded.
    /// </summary>
    void Awake()
    {
        if (string.IsNullOrEmpty(ID))
        {
            ID = this.gameObject.name;
        }

        if (!multiplayerManager.tiles.TryAdd(ID, this))
        {
            Debug.LogWarning($"Duplicate tile {ID}: two tiles share this coordinate, delete one of them.", this);
        }
    }
}
