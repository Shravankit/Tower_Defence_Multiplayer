using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Builds the game UI: status bar, inventory, power-ups, pickups, messages and the game over screen.</summary>
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }

    const string DefaultHint = "Drag a tower onto the grass.  Drag an element onto a tower to mix it.";
    const float SlotSize = 76f;
    const float SlotGap = 6f;

    [Tooltip("Seconds before a dropped item disappears")]
    [SerializeField] float pickupSeconds = 15f;

    class Pickup
    {
        public RectTransform Rect;
        public Vector3 World;
        public float Expires;
    }

    class PowerButton
    {
        public PowerUp Kind;
        public TextMeshProUGUI Count;
        public CanvasGroup Group;
        public UnityEngine.UI.Image Active;
    }

    MultiplayerManager manager;
    Banking bank;
    RectTransform canvas;
    GameObject gamePanel;
    GameObject gameOver;
    GameObject startScreen;
    CanvasGroup toastGroup;
    RectTransform pickupLayer;

    WaveSystem waves; // only in single player
    TextMeshProUGUI waveText, waveInfo, waveButtonText;
    GameObject waveButton;

    TextMeshProUGUI goldText, killsText, towersText, timeText, gameOverTitle;
    TextMeshProUGUI hintText, toastText, lobbyStatus, gameOverText;

    readonly List<InventorySlot> slots = new List<InventorySlot>();
    readonly List<PowerButton> powers = new List<PowerButton>();
    readonly List<Pickup> pickups = new List<Pickup>();

    InventorySlot dragged;
    InventorySlot highlighted;
    RectTransform dragIcon;
    DropPreview preview;

    int kills;
    float startTime = -1f;
    float toastUntil;
    string hint;

    public bool IsOver => gameOver.activeSelf;

    void Awake()
    {
        Instance = this;
        manager = FindObjectOfType<MultiplayerManager>();
        bank = FindObjectOfType<Banking>();
        bank.Bankrupt += ShowGameOver;
        gameObject.AddComponent<GameAudio>();

        GameObject root = new GameObject("GameHud Canvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = 10;
        UnityEngine.UI.CanvasScaler scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas = (RectTransform)root.transform;

        // World bars are first, so every panel is drawn over them
        RectTransform bars = UiKit.Rect("HealthBars", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(bars);
        bars.gameObject.AddComponent<HealthBars>();

        gameObject.AddComponent<GameEffects>().Setup(canvas);
        if (!manager.MultiplayerEnabled) waves = gameObject.AddComponent<WaveSystem>();
    }

    void Start()
    {
        RectTransform panel = UiKit.Rect("Game", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(panel);
        gamePanel = panel.gameObject;

        pickupLayer = UiKit.Rect("Pickups", panel, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(pickupLayer);

        BuildStatusBar(panel);
        BuildInventory(panel);
        BuildPowerUps(panel);
        BuildControlsHelp(panel);

        if (waves != null)
        {
            BuildWavePanel(panel);
            panel.gameObject.AddComponent<TowerPanel>().Setup(panel, bank);
        }

        RectTransform toast = UiKit.Rect("Toast", panel, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(100f, 46f));
        UiKit.Image(toast, UiKit.Panel);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;

        RectTransform toastLabel = UiKit.Rect("Label", toast, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(toastLabel);
        toastText = UiKit.Label(toastLabel, "", 24f, UiKit.Text);
        toastText.fontStyle = FontStyles.Bold;

        BuildGameOver();

        if (manager.MultiplayerEnabled)
        {
            UiKit.Restyle(manager.joinCanvas);
            if (manager.ChatCanvas != null) UiKit.Restyle(manager.ChatCanvas);
            BuildLobby();
        }
        else
        {
            manager.joinCanvas.SetActive(false);
            if (manager.ChatCanvas != null) manager.ChatCanvas.SetActive(false);
            BuildStartScreen();
        }

        PlayerInventory.Instance.Changed += RefreshSlots;
        PowerUps.Instance.Changed += RefreshPowerUps;
        RefreshPowerUps();

        gamePanel.SetActive(false);
        gameOver.SetActive(false);
    }

    void OnDestroy()
    {
        // The game over screen stops the time
        Time.timeScale = 1f;
    }

    // ================================================================ layout

    void BuildStatusBar(RectTransform parent)
    {
        RectTransform bar = UiKit.Rect("StatusBar", parent, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(waves != null ? 950f : 760f, 66f));
        UiKit.Image(bar, UiKit.Panel, true);

        goldText = Stat(bar, 0, "GOLD", UiKit.Gold);
        killsText = Stat(bar, 1, "KILLS", UiKit.Danger);
        towersText = Stat(bar, 2, "TOWERS", UiKit.Good);
        timeText = Stat(bar, 3, "TIME", UiKit.Text);
        if (waves != null) waveText = Stat(bar, 4, "WAVE", UiKit.Ice);
    }

    void BuildWavePanel(RectTransform parent)
    {
        RectTransform panel = UiKit.Rect("Waves", parent, new Vector2(1f, 0f), new Vector2(-12f, 12f), new Vector2(330f, SlotSize + 44f));
        UiKit.Image(panel, UiKit.Panel, true);

        RectTransform info = UiKit.Rect("Info", panel, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(310f, 50f));
        waveInfo = UiKit.Label(info, "", 17f, UiKit.Text);
        waveInfo.enableAutoSizing = true;
        waveInfo.fontSizeMin = 11f;
        waveInfo.fontSizeMax = 17f;

        RectTransform button = UiKit.Rect("Start", panel, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(306f, 46f));
        waveButtonText = UiKit.Button(button, "", waves.StartNextWave).GetComponentInChildren<TextMeshProUGUI>();
        waveButtonText.fontSize = 19f;
        waveButton = button.gameObject;
    }

    void RefreshWaves()
    {
        waveText.text = $"{waves.Wave}/{WaveSystem.WaveCount}";

        bool pause = !waves.Running && waves.Wave < WaveSystem.WaveCount;
        waveButton.SetActive(pause);

        if (pause)
        {
            waveInfo.text = waves.DescribeNext();
            waveButtonText.text = $"Start wave {waves.Wave + 1}  ({Mathf.CeilToInt(Mathf.Max(0f, waves.Countdown))})";
        }
        else
        {
            waveInfo.text = $"Wave {waves.Wave}\nEnemies left: {waves.EnemiesLeft}";
        }
    }

    TextMeshProUGUI Stat(RectTransform bar, int column, string title, Color color)
    {
        RectTransform cell = UiKit.Rect(title, bar, new Vector2(0f, 0.5f), new Vector2(column * 190f, 0f), new Vector2(190f, 66f));
        RectTransform titleRect = UiKit.Rect("Title", cell, new Vector2(0.5f, 1f), new Vector2(0f, -7f), new Vector2(180f, 18f));
        UiKit.Label(titleRect, title, 14f, UiKit.MutedText);

        RectTransform valueRect = UiKit.Rect("Value", cell, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(180f, 34f));
        TextMeshProUGUI value = UiKit.Label(valueRect, "0", 28f, color);
        value.fontStyle = FontStyles.Bold;
        return value;
    }

    void BuildInventory(RectTransform parent)
    {
        List<InventoryItem> items = new List<InventoryItem>
        {
            InventoryItem.Tower(Element.None),
            InventoryItem.Single(Element.Fire),
            InventoryItem.Single(Element.Ice),
            InventoryItem.Single(Element.Storm),
        };
        foreach (int mix in new[] { 1, 2, 4, 3, 5, 6, 7 }) items.Add(InventoryItem.Tower((Element)mix));

        float width = items.Count * (SlotSize + SlotGap) + SlotGap + 8f;
        RectTransform panel = UiKit.Rect("Inventory", parent, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(width, SlotSize + 44f));
        UiKit.Image(panel, UiKit.Panel, true);

        RectTransform hintRect = UiKit.Rect("Hint", panel, new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(width - 20f, 24f));
        hintText = UiKit.Label(hintRect, DefaultHint, 17f, UiKit.MutedText);
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 11f;
        hintText.fontSizeMax = 17f;

        for (int i = 0; i < items.Count; i++)
        {
            Vector2 position = new Vector2(SlotGap + 4f + i * (SlotSize + SlotGap), 8f);
            RectTransform rect = UiKit.Rect(items[i].Name, panel, Vector2.zero, position, Vector2.one * SlotSize);
            InventorySlot slot = rect.gameObject.AddComponent<InventorySlot>();
            slot.Setup(items[i]);
            slots.Add(slot);
        }
    }

    void BuildPowerUps(RectTransform parent)
    {
        float width = PowerUps.Kinds * (SlotSize + SlotGap) + SlotGap + 8f;
        RectTransform panel = UiKit.Rect("PowerUps", parent, Vector2.zero, new Vector2(12f, 12f), new Vector2(width, SlotSize + 44f));
        UiKit.Image(panel, UiKit.Panel, true);

        RectTransform title = UiKit.Rect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(width - 20f, 24f));
        UiKit.Label(title, "POWER-UPS", 15f, UiKit.MutedText);

        for (int i = 0; i < PowerUps.Kinds; i++)
        {
            PowerUp kind = (PowerUp)i;
            RectTransform rect = UiKit.Rect(kind.ToString(), panel, Vector2.zero, new Vector2(SlotGap + 4f + i * (SlotSize + SlotGap), 8f), Vector2.one * SlotSize);
            UnityEngine.UI.Image background = UiKit.Image(rect, UiKit.Slot, true);
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() =>
            {
                PowerUps.Instance.Use(kind);
                EventSystem.current.SetSelectedGameObject(null); // or the space bar would use it again
            });

            HoverHint hover = rect.gameObject.AddComponent<HoverHint>();
            hover.Text = () => PowerUps.Instance.Describe(kind);

            RectTransform activeRect = UiKit.Rect("Active", rect, Vector2.zero, Vector2.zero, Vector2.zero);
            UiKit.Stretch(activeRect);
            UnityEngine.UI.Image active = UiKit.Image(activeRect, UiKit.Accent);

            RectTransform content = UiKit.Rect("Content", rect, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            UiKit.Stretch(content);
            CanvasGroup group = content.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            RectTransform icon = UiKit.Rect("Icon", content, Vector2.one * 0.5f, new Vector2(0f, 4f), Vector2.one * 44f);
            UiKit.Image(icon, UiKit.PowerColor(kind), false, UiKit.PowerIcon(kind));

            RectTransform key = UiKit.Rect("Key", content, new Vector2(0f, 1f), new Vector2(7f, -4f), new Vector2(20f, 20f));
            UiKit.Label(key, (i + 1).ToString(), 15f, UiKit.MutedText, TextAlignmentOptions.TopLeft);

            RectTransform count = UiKit.Rect("Count", content, new Vector2(1f, 0f), new Vector2(-6f, 3f), new Vector2(50f, 20f));
            TextMeshProUGUI countText = UiKit.Label(count, "", 17f, UiKit.Text, TextAlignmentOptions.BottomRight);
            countText.fontStyle = FontStyles.Bold;

            powers.Add(new PowerButton { Kind = kind, Count = countText, Group = group, Active = active });
        }
    }

    void BuildControlsHelp(RectTransform parent)
    {
        RectTransform panel = UiKit.Rect("Controls", parent, new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(250f, 88f));
        UiKit.Image(panel, UiKit.Panel);

        RectTransform label = UiKit.Rect("Label", panel, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(label);
        UiKit.Label(label, "WASD / right mouse: move\nMouse wheel: zoom\nM: sound on / off", 16f, UiKit.MutedText);
    }

    void BuildGameOver()
    {
        RectTransform shade = UiKit.Rect("GameOver", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(shade);
        UnityEngine.UI.Image dark = shade.gameObject.AddComponent<UnityEngine.UI.Image>();
        dark.color = new Color(0f, 0f, 0f, 0.65f);
        gameOver = shade.gameObject;

        RectTransform box = UiKit.Rect("Box", shade, Vector2.one * 0.5f, Vector2.zero, new Vector2(560f, 320f));
        UiKit.Image(box, UiKit.Panel, true);

        RectTransform title = UiKit.Rect("Title", box, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(520f, 60f));
        gameOverTitle = UiKit.Label(title, "", 42f, UiKit.Text);
        gameOverTitle.fontStyle = FontStyles.Bold;

        RectTransform result = UiKit.Rect("Result", box, Vector2.one * 0.5f, new Vector2(0f, 10f), new Vector2(520f, 90f));
        gameOverText = UiKit.Label(result, "", 26f, UiKit.Text);

        RectTransform button = UiKit.Rect("Restart", box, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 60f));
        UiKit.Button(button, "Play again", bank.ReloadScene);
    }

    void BuildStartScreen()
    {
        RectTransform shade = UiKit.Rect("StartScreen", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(shade);
        shade.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.7f);
        startScreen = shade.gameObject;

        RectTransform box = UiKit.Rect("Box", shade, Vector2.one * 0.5f, Vector2.zero, new Vector2(760f, 540f));
        UiKit.Image(box, UiKit.Panel, true);

        RectTransform title = UiKit.Rect("Title", box, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(700f, 80f));
        UiKit.Label(title, "REALM RUSH", 64f, UiKit.Text).fontStyle = FontStyles.Bold;

        RectTransform help = UiKit.Rect("Help", box, Vector2.one * 0.5f, new Vector2(0f, 8f), new Vector2(680f, 250f));
        UiKit.Label(help,
            $"Survive {WaveSystem.WaveCount} waves. Build between them.\n" +
            "Enemies at the castle cost gold. Below 0 you lose, so keep some.\n" +
            "Drag towers from the bar at the bottom onto the grass.\n" +
            "Drag an element onto a tower to mix a stronger one.\n" +
            "Click a tower to upgrade, repair or sell it.\n" +
            "Click what enemies drop, and use power-ups with 1 - 4.", 22f, UiKit.MutedText).lineSpacing = 22f;

        RectTransform play = UiKit.Rect("Play", box, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(260f, 64f));
        UiKit.Button(play, "Play", manager.PlaySolo);
    }

    void BuildLobby()
    {
        // Lives inside the join canvas, so it disappears together with it when the game starts
        RectTransform parent = (RectTransform)manager.joinCanvas.transform;

        RectTransform title = UiKit.Rect("GameTitle", parent, Vector2.one * 0.5f, new Vector2(0f, 170f), new Vector2(700f, 70f));
        TextMeshProUGUI titleText = UiKit.Label(title, "REALM RUSH", 56f, UiKit.Text);
        titleText.fontStyle = FontStyles.Bold;

        RectTransform status = UiKit.Rect("ServerStatus", parent, Vector2.one * 0.5f, new Vector2(0f, -125f), new Vector2(700f, 30f));
        lobbyStatus = UiKit.Label(status, "", 18f, UiKit.Text);

        RectTransform solo = UiKit.Rect("PlaySolo", parent, Vector2.one * 0.5f, new Vector2(0f, -175f), new Vector2(220f, 46f));
        UiKit.Button(solo, "Play solo", manager.PlaySolo);
    }

    // ================================================================ every frame

    void Update()
    {
        if (!manager.GameStarted)
        {
            if (lobbyStatus != null) lobbyStatus.text = manager.ConnectionStatus;
            return;
        }

        if (startTime < 0f)
        {
            startTime = Time.time;
            GameAudio.Play(Sound.GameStart);
            gamePanel.SetActive(true);
            if (startScreen != null) startScreen.SetActive(false);
        }

        if (gameOver.activeSelf) return;

        int seconds = Mathf.FloorToInt(Time.time - startTime);
        goldText.text = bank.CurrentBalance.ToString();
        killsText.text = kills.ToString();
        towersText.text = TowerSystem.Instance.Count.ToString();
        timeText.text = $"{seconds / 60}:{seconds % 60:00}";
        hintText.text = hint ?? DefaultHint;

        toastGroup.alpha = Mathf.Clamp01((toastUntil - Time.time) * 2f);

        foreach (PowerButton power in powers)
        {
            float remaining = PowerUps.Instance.Remaining01(power.Kind);
            power.Active.rectTransform.anchorMax = new Vector2(1f, remaining);
            power.Active.enabled = remaining > 0.01f;
        }

        if (waves != null) RefreshWaves();
        RefreshSlots();
        UpdatePickups();
        ReadPowerKeys();
    }

    void ReadPowerKeys()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.GetComponent<TMP_InputField>() != null) return; // typing in the chat

        if (Input.GetKeyDown(KeyCode.M))
        {
            GameAudio.ToggleMute();
            Toast(GameAudio.Muted ? "Sound off" : "Sound on", UiKit.Text);
        }

        for (int i = 0; i < powers.Count; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) PowerUps.Instance.Use(powers[i].Kind);
        }
    }

    void RefreshSlots()
    {
        foreach (InventorySlot slot in slots) slot.Refresh(bank.CurrentBalance, TowerSystem.Instance.Cost);
    }

    void RefreshPowerUps()
    {
        foreach (PowerButton power in powers)
        {
            int count = PowerUps.Instance.Count(power.Kind);
            power.Count.text = $"x{count}";
            power.Group.alpha = count > 0 ? 1f : 0.25f;
        }
    }

    // ================================================================ messages

    public void ShowHint(string text)
    {
        hint = text;
    }

    public void Toast(string text, Color color)
    {
        toastText.text = text;
        toastText.color = color;
        ((RectTransform)toastGroup.transform).sizeDelta = new Vector2(toastText.GetPreferredValues(text).x + 48f, 46f);
        toastUntil = Time.time + 3f;
    }

    void ShowGameOver()
    {
        string wave = waves != null ? $" in wave {waves.Wave}" : "";
        ShowEnd("The castle has fallen", UiKit.Danger, Sound.GameOver, $"You ran out of gold{wave}.");
    }

    public void ShowVictory()
    {
        ShowEnd("Victory!", UiKit.Gold, Sound.Victory, $"The realm is safe.  Gold left: {bank.CurrentBalance}");
    }

    void ShowEnd(string title, Color color, Sound sound, string text)
    {
        if (gameOver.activeSelf) return;

        GameAudio.Play(sound);
        if (dragged != null) StopDragging();
        gameOverTitle.text = title;
        gameOverTitle.color = color;
        gameOverText.text = $"{text}\nKills: {kills}     Time: {timeText.text}";
        gameOver.SetActive(true);
        Time.timeScale = 0f;
    }

    // ================================================================ pickups

    public void EnemyKilled(Vector3 position, float dropChance)
    {
        kills++;
        if (Random.value >= dropChance) return;

        // 3 elements and the power-ups have the same chance
        int roll = Random.Range(0, 3 + PowerUps.Kinds);
        Pickup pickup = new Pickup { World = position + Vector3.up * 3f, Expires = Time.time + pickupSeconds };
        pickup.Rect = UiKit.Rect("Pickup", pickupLayer, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 58f);
        UnityEngine.UI.Image back = UiKit.Image(pickup.Rect, UiKit.Panel, true, UiKit.Circle);

        RectTransform icon = UiKit.Rect("Icon", pickup.Rect, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 34f);
        UnityEngine.UI.Button button = pickup.Rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = back;

        if (roll < 3)
        {
            InventoryItem item = InventoryItem.Single((Element)(1 << roll));
            UiKit.Image(icon, ElementInfo.TowerColor(item.Elements), false, UiKit.ElementIcon(item.Elements));
            button.onClick.AddListener(() => Collect(pickup, item.Name, () => PlayerInventory.Instance.Add(item)));
        }
        else
        {
            PowerUp kind = (PowerUp)(roll - 3);
            UiKit.Image(icon, UiKit.PowerColor(kind), false, UiKit.PowerIcon(kind));
            button.onClick.AddListener(() => Collect(pickup, $"{kind} power-up", () => PowerUps.Instance.Add(kind)));
        }

        pickups.Add(pickup);
    }

    void Collect(Pickup pickup, string itemName, System.Action give)
    {
        if (!pickups.Remove(pickup)) return;

        Destroy(pickup.Rect.gameObject);
        give();
        GameAudio.Play(Sound.Pickup);
        Toast($"+1 {itemName}", UiKit.Good);
    }

    void UpdatePickups()
    {
        Camera view = Camera.main;

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = pickups[i];
            float left = pickup.Expires - Time.time;

            if (left <= 0f)
            {
                Destroy(pickup.Rect.gameObject);
                pickups.RemoveAt(i);
                continue;
            }

            Vector3 screen = view.WorldToScreenPoint(pickup.World);
            pickup.Rect.position = new Vector3(screen.x, screen.y, 0f);

            // Pulses, and faster when it is about to disappear
            float speed = left < 4f ? 14f : 4f;
            pickup.Rect.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * speed));
        }
    }

    // ================================================================ drag and drop

    public void BeginDrag(InventorySlot slot, PointerEventData data)
    {
        dragged = slot;
        dragIcon = UiKit.Rect("DragIcon", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.one * SlotSize);
        InventorySlot.BuildIcon(dragIcon, slot.Item, 52f);
        if (preview == null) preview = DropPreview.Create();
        Drag(data);
    }

    public void Drag(PointerEventData data)
    {
        if (dragged == null) return;

        dragIcon.position = data.position;

        InventorySlot target = SlotUnder(data);
        if (target != highlighted)
        {
            if (highlighted != null) highlighted.Highlight(false);
            highlighted = target;
            if (highlighted != null) highlighted.Highlight(true);
        }

        if (data.pointerCurrentRaycast.gameObject != null || !GroundUnder(data, out Vector2Int tile))
        {
            preview.Hide();
            return;
        }

        bool valid = CanDrop(tile, out _);
        bool newTower = dragged.Item.IsTower && TowerSystem.Instance.TowerAt(tile) == null;
        preview.Show(tile, valid, newTower);
    }

    public void EndDrag(PointerEventData data)
    {
        if (dragged == null) return;

        InventoryItem item = dragged.Item;
        InventorySlot target = SlotUnder(data);

        if (target != null)
        {
            bool mixed = PlayerInventory.Instance.Mix(item, target.Item, out string message);
            Toast(message, mixed ? UiKit.Good : UiKit.Danger);
            GameAudio.Play(mixed ? Sound.TowerMix : Sound.Error);
        }
        else if (data.pointerCurrentRaycast.gameObject == null && GroundUnder(data, out Vector2Int tile))
        {
            if (CanDrop(tile, out string reason)) Drop(item, tile);
            else
            {
                Toast(reason, UiKit.Danger);
                GameAudio.Play(Sound.Error);
            }
        }

        StopDragging();
    }

    void StopDragging()
    {
        if (highlighted != null) highlighted.Highlight(false);
        highlighted = null;
        dragged = null;
        Destroy(dragIcon.gameObject);
        preview.Hide();
    }

    bool CanDrop(Vector2Int tile, out string reason)
    {
        InventoryItem item = dragged.Item;
        if (item.IsTower) return TowerSystem.Instance.CanDropTower(tile, item.Elements, out reason);

        TowerUnit tower = TowerSystem.Instance.TowerAt(tile);
        reason = tower == null ? "Drop the element onto a tower"
            : (tower.Elements & item.Elements) != 0 ? $"That tower already has {item.Elements}"
            : null;
        return reason == null;
    }

    void Drop(InventoryItem item, Vector2Int tile)
    {
        PlayerInventory.Instance.Use(item);

        if (item.IsTower)
        {
            TowerSystem.Instance.DropTower(tile, item.Elements);
            return;
        }

        TowerUnit tower = TowerSystem.Instance.TowerAt(tile);
        TowerSystem.Instance.Mix(tower, item.Elements);
        Toast($"Upgraded to {ElementInfo.TowerName(tower.Elements)}", UiKit.Good);
    }

    InventorySlot SlotUnder(PointerEventData data)
    {
        GameObject hit = data.pointerCurrentRaycast.gameObject;
        InventorySlot slot = hit != null ? hit.GetComponentInParent<InventorySlot>() : null;
        return slot == dragged ? null : slot;
    }

    static bool GroundUnder(PointerEventData data, out Vector2Int tile)
    {
        Ray ray = Camera.main.ScreenPointToRay(data.position);
        bool hit = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance);
        tile = hit ? PathFinder.ToCoordinates(ray.GetPoint(distance)) : default;
        return hit;
    }
}
