using UnityEngine;
using NativeWebSocket;
using System.Text;
using System.Collections.Generic;
using TMPro;
// using Microsoft.Unity.VisualStudio.Editor;

public class MultiplayerManager : MonoBehaviour
{
    [Tooltip("Off = single player: no server search, no join screen and no chat")]
    [SerializeField] bool multiplayerEnabled = false;
    public bool MultiplayerEnabled => multiplayerEnabled;

    //discovery reference
    [SerializeField] ServerDiscovery serverDiscovery;

    //websocket
    WebSocket webSocket;
    public string url = "ws://localhost:8080";
    public GameObject playerPrefab;
    public GameObject towerGameObject;
    GameObject player;
    public GameObject joinCanvas;
    public GameObject namePannel;
    public GameObject startPannel;

    public enemyObjectPool enemyObjectPool;

    public string playerName;

    public TMP_InputField nameInputField;

    //chat input
    [Header("Chat Input Field")]
    [SerializeField] private TMP_InputField chatInputField;
    [SerializeField] private TMP_Text chatDisplayText;

    public List<string> playersJoined = new List<string>();

    public Dictionary<string, GameObject> players = new Dictionary<string, GameObject>();

    public Dictionary<string, WayPathMultiplayer> tiles = new Dictionary<string, WayPathMultiplayer>();

    //> Connection Interval
    float networkIntervel = 5f;
    float networkTimeout = 15f;

    float lastMessageSent;
    float lastMessageRecivedTime;

    bool isConnected;

    Queue<GameObject> towerPool = new Queue<GameObject>();
    int poolSize = 20;

    //> Out going message batching
    List<string> outGoingQueue = new List<string>();


    public bool GameStarted { get; private set; }
    public string ConnectionStatus { get; private set; } = "Searching for a server on your network...";
    public GameObject ChatCanvas => chatDisplayText != null ? chatDisplayText.canvas.rootCanvas.gameObject : null;

    async private void Start()
    {
        if (!multiplayerEnabled) return;

        PoolTowers();

        string serverIp = await serverDiscovery.FindServer();
        ConnectionStatus = $"Server found at {serverIp}, connecting...";

        url = $"ws://{serverIp}:8080";

        webSocket = new WebSocket(url);

        Debug.Log(url);

        webSocket.OnOpen += () =>
        {
            Debug.Log("connected");
            ConnectionStatus = "Connected. Enter your name and join.";
            // SpawnMyPlayer();
        };

        webSocket.OnClose += (e) =>
        {
            Debug.Log(e);
            ConnectionStatus = "Connection to the server closed.";
        };

        webSocket.OnError += (e) =>
        {
            Debug.Log("Error: " + e);
        };

        webSocket.OnMessage += HandleMessages;

        await webSocket.Connect();
    }

    void PoolTowers()
    {
        for (int i = 0; i < poolSize; i++)
        {
            var t = Instantiate(towerGameObject);
            t.SetActive(false);
            towerPool.Enqueue(t);
        }
    }

    public void Join()
    {
        playerName = nameInputField.text;

        if (string.IsNullOrEmpty(nameInputField.text))
        {
            ConnectionStatus = "Please enter your name first.";
            return;
        }

        if (webSocket == null || webSocket.State != WebSocketState.Open)
        {
            ConnectionStatus = "Not connected to a server yet. You can play solo.";
            return;
        }

        PlayerStats playerStats = new PlayerStats
        {
            type = "join",
            name = playerName,
        };

        string json = JsonUtility.ToJson(playerStats);

        webSocket.SendText(json);
    }

    void HandleMessages(byte[] messages)
    {
        lastMessageRecivedTime = Time.time;
        string json = Encoding.UTF8.GetString(messages);

        Packet packet = JsonUtility.FromJson<Packet>(json);

        switch (packet.type)
        {
            case "joined":
                PlayerStats res = JsonUtility.FromJson<PlayerStats>(json);

                SpawnMyPlayer();

                namePannel.SetActive(false);
                startPannel.SetActive(true);
                break;
            case "playerJoined":
                PlayerStats stats = JsonUtility.FromJson<PlayerStats>(json);
                break;
            case "enemy":
                StartGame();
                break;
            case "players":
                PlayersList players = JsonUtility.FromJson<PlayersList>(json);

                playersJoined.Clear();

                foreach (string p in players.players)
                    playersJoined.Add(p);
                break;
            case "tower":
                TowerDetails td = JsonUtility.FromJson<TowerDetails>(json);
                TowerSystem.Instance.ApplyRemote(new Vector3(td.x, td.y, td.z), td.playerName, (Element)td.elements);
                break;
            case "powerUp":
                PowerUpDetails powerUp = JsonUtility.FromJson<PowerUpDetails>(json);

                // Already applied here when this player used it
                if (powerUp.playerName != playerName)
                    PowerUps.Instance.Apply((PowerUp)powerUp.kind, powerUp.playerName);
                break;
            case "tile":
                TileDetails tile = JsonUtility.FromJson<TileDetails>(json);

                if (tiles.TryGetValue(tile.id, out var w))
                    w.IsPlaceable = tile.isPlaced;
                break;
            case "chat":
                ChatSystem chat = JsonUtility.FromJson<ChatSystem>(json);
                OnMessageReceived(chat.playerName + ": " + chat.chatMsg);
                break;
        }
    }

    public void SendTowerPlacement(string towerType, Vector3 pos)
    {
        SendTowerPlacement(playerName, pos, Element.None);
    }

    public void SendTowerPlacement(string owner, Vector3 pos, Element elements)
    {
        TowerDetails td = new TowerDetails
        {
            type = "tower",
            playerName = owner,
            x = pos.x,
            y = pos.y,
            z = pos.z,
            elements = (int)elements,
        };

        Send(td);
    }

    public void SendPowerUp(PowerUp kind)
    {
        Send(new PowerUpDetails { type = "powerUp", playerName = playerName, kind = (int)kind });
    }

    // Does nothing in a solo game
    void Send(object message)
    {
        webSocket?.SendText(JsonUtility.ToJson(message));
    }

    public void SendTileDetails(string id, bool isPlaced)
    {
        TileDetails tile = new TileDetails
        {
            type = "tile",
            id = id,
            isPlaced = isPlaced
        };
        Send(tile);
    }

    public void PlaySolo()
    {
        playerName = string.IsNullOrWhiteSpace(nameInputField.text) ? "Player" : nameInputField.text;
        StartGame();
    }

    void StartGame()
    {
        if (GameStarted) return;

        GameStarted = true;
        if (multiplayerEnabled) enemyObjectPool.StartEnemies(); // single player: the WaveSystem spawns them
        joinCanvas.SetActive(false);
    }

    public void SendStartStatus()
    {
        StartGame();

        EnemyPoolStats enemyPool = new EnemyPoolStats
        {
            type = "enemy",
        };

        Send(enemyPool);
    }

    public void SendChatMessage()
    {
        string message = chatInputField.text;
        ChatSystem chat = new ChatSystem
        {
            type = "chat",
            playerName = playerName,
            chatMsg = message
        };

        Send(chat);
        chatDisplayText.text += playerName + ": " + message + "\n";
        chatInputField.text = "";
    }

    void SpawnMyPlayer()
    {
        player = Instantiate(
            playerPrefab,
            Vector3.zero,
            Quaternion.identity
        );

        // player.name = "MyPlayer";
        player.name = playerName;
    }

    void OnMessageReceived(string message)
    {
        Debug.Log("OnMessageReceived: " + message);
        chatDisplayText.text += message + "\n";
    }

    void Update()
    {
        if (webSocket == null) return;

#if !UNITY_WEBGL || UNITY_EDITOR
        webSocket.DispatchMessageQueue();
#endif
    }

    async void OnApplicationQuit()
    {
        // Still null when no LAN server was found before quitting
        if (webSocket == null) return;

        await webSocket.Close();
    }

    public class Packet
    {
        public string type;
    }

    public class TowerDetails
    {
        public string type;
        public string playerName;
        public float x;
        public float y;
        public float z;
        public int elements;
    }

    public class PowerUpDetails
    {
        public string type;
        public string playerName;
        public int kind;
    }

    public class TileDetails
    {
        public string type;
        public string id;
        public bool isPlaced;
    }

    public class PlayerStats
    {
        public string type;
        public string name;
        public PlayerColor playerSelectedColor;
    }

    public class EnemyPoolStats
    {
        public string type;
    }

    public class PlayersList
    {
        public string[] players;
    }

    public class ChatSystem
    {
        public string type;
        public string playerName;
        public string chatMsg;
    }

    public enum PlayerColor
    {
        Red,
        Orange,
        Yellow,
        Green

    }
}
