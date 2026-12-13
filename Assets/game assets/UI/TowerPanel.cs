using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Click a tower to see its range and numbers, and to upgrade, repair or sell it.</summary>
public class TowerPanel : MonoBehaviour
{
    const float Width = 330f;

    static readonly TargetMode[] modes = { TargetMode.First, TargetMode.Strongest, TargetMode.Nearest };

    Banking bank;
    TowerUnit tower;
    RangeCircle circle;

    RectTransform panel;
    TextMeshProUGUI title, names, values;
    readonly UnityEngine.UI.Image[] modeImages = new UnityEngine.UI.Image[modes.Length];
    UnityEngine.UI.Button upgrade, repair, sell;

    public void Setup(RectTransform parent, Banking bank)
    {
        this.bank = bank;

        panel = UiKit.Rect("TowerPanel", parent, new Vector2(1f, 0.5f), new Vector2(-12f, 30f), new Vector2(Width, 452f));
        UiKit.Image(panel, UiKit.Panel, true);

        RectTransform titleRect = UiKit.Rect("Title", panel, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(Width - 70f, 32f));
        title = UiKit.Label(titleRect, "", 22f, UiKit.Text, TextAlignmentOptions.Left);
        title.fontStyle = FontStyles.Bold;

        RectTransform close = UiKit.Rect("Close", panel, Vector2.one, new Vector2(-12f, -12f), Vector2.one * 34f);
        UiKit.Button(close, "X", () => Select(null));

        RectTransform namesRect = UiKit.Rect("Names", panel, new Vector2(0f, 1f), new Vector2(18f, -58f), new Vector2(110f, 120f));
        names = UiKit.Label(namesRect, "Damage\nShots\nRange\nHealth", 18f, UiKit.MutedText, TextAlignmentOptions.TopLeft);

        RectTransform valuesRect = UiKit.Rect("Values", panel, Vector2.one, new Vector2(-18f, -58f), new Vector2(190f, 120f));
        values = UiKit.Label(valuesRect, "", 18f, UiKit.Text, TextAlignmentOptions.TopRight);
        names.lineSpacing = values.lineSpacing = 10f;

        RectTransform aim = UiKit.Rect("Aim", panel, new Vector2(0f, 1f), new Vector2(18f, -184f), new Vector2(200f, 20f));
        UiKit.Label(aim, "AIM AT", 14f, UiKit.MutedText, TextAlignmentOptions.Left);

        float modeWidth = (Width - 36f - 12f) / modes.Length;
        for (int i = 0; i < modes.Length; i++)
        {
            TargetMode mode = modes[i];
            RectTransform rect = UiKit.Rect(mode.ToString(), panel, new Vector2(0f, 1f), new Vector2(18f + i * (modeWidth + 6f), -208f), new Vector2(modeWidth, 38f));
            UnityEngine.UI.Button button = UiKit.Button(rect, mode.ToString(), () => tower.Mode = mode);
            button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 16f;
            modeImages[i] = (UnityEngine.UI.Image)button.targetGraphic;
        }

        upgrade = ActionButton("Upgrade", -264f, () => TowerSystem.Instance.LevelUp(tower));
        repair = ActionButton("Repair", -324f, () => TowerSystem.Instance.BuyRepair(tower));
        sell = ActionButton("Sell", -384f, () => TowerSystem.Instance.Sell(tower));

        circle = RangeCircle.Create(null);
        circle.Color = UiKit.Gold;
        Select(null);
    }

    UnityEngine.UI.Button ActionButton(string buttonName, float y, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = UiKit.Rect(buttonName, panel, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(Width - 36f, 52f));
        return UiKit.Button(rect, buttonName, action);
    }

    public void Select(TowerUnit selected)
    {
        tower = selected;
        panel.gameObject.SetActive(tower != null);
        circle.gameObject.SetActive(tower != null);
        if (tower != null) Refresh();
    }

    void Update()
    {
        if (GameHud.Instance.IsOver) return;

        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) Select(TowerUnderMouse());
        if (Input.GetKeyDown(KeyCode.Escape)) Select(null);

        // The selected tower can also be destroyed or sold
        if (tower != null) Refresh();
        else if (panel.gameObject.activeSelf) Select(null);
    }

    static TowerUnit TowerUnderMouse()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        // The top of a tower can be drawn over the tile behind it, so look at some heights from top to bottom
        for (float height = 8f; height >= 0f; height -= 4f)
        {
            if (!new Plane(Vector3.up, Vector3.up * height).Raycast(ray, out float distance)) continue;

            TowerUnit found = TowerSystem.Instance.TowerAt(PathFinder.ToCoordinates(ray.GetPoint(distance)));
            if (found != null) return found;
        }

        return null;
    }

    void Refresh()
    {
        TowerSystem system = TowerSystem.Instance;
        bool max = tower.Level >= TowerUnit.MaxLevel;

        title.text = $"{ElementInfo.TowerName(tower.Elements)}  <color=#{ColorUtility.ToHtmlStringRGB(UiKit.Gold)}>Lv {tower.Level}</color>";
        values.text =
            $"{tower.Damage:0.#}{Next(max, tower.DamageAt(tower.Level + 1).ToString("0.#"))}\n" +
            $"{tower.ShotsPerSecond:0.#} / s\n" +
            $"{tower.Range / 10f:0.##} tiles{Next(max, (tower.RangeAt(tower.Level + 1) / 10f).ToString("0.##"))}\n" +
            $"{Mathf.CeilToInt(tower.Health)} / {tower.MaxHealth:0}";

        for (int i = 0; i < modes.Length; i++) modeImages[i].color = tower.Mode == modes[i] ? UiKit.Accent : UiKit.Slot;

        int upgradeCost = system.LevelUpCost(tower);
        int repairCost = system.RepairCost(tower);
        Show(upgrade, max ? "Highest level" : $"Upgrade   {upgradeCost} gold", !max && bank.CurrentBalance >= upgradeCost);
        Show(repair, repairCost == 0 ? "Full health" : $"Repair   {repairCost} gold", repairCost > 0 && bank.CurrentBalance >= repairCost);
        Show(sell, $"Sell   +{system.SellValue(tower)} gold", true);

        circle.transform.position = tower.transform.position;
        circle.SetRadius(tower.Range);
    }

    static string Next(bool max, string value)
    {
        return max ? "" : $"  <color=#{ColorUtility.ToHtmlStringRGB(UiKit.Good)}>> {value}</color>";
    }

    static void Show(UnityEngine.UI.Button button, string text, bool possible)
    {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
        button.interactable = possible;
    }
}
