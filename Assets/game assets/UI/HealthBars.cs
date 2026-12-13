using System.Collections.Generic;
using TMPro;
using UnityEngine;

public interface IHealthBar
{
    Vector3 BarPosition { get; }
    float Health01 { get; }
    string BarLabel { get; }
    float BarWidth { get; }
    Color BarColor { get; }
}

/// <summary>Draws one bar on the screen for every enemy and tower, readable at every zoom level.</summary>
public class HealthBars : MonoBehaviour
{
    public static HealthBars Instance { get; private set; }

    const float FullSizePixelsPerTile = 90f;
    const float LabelMinScale = 0.75f;

    class Bar
    {
        public RectTransform Root;
        public RectTransform Back;
        public RectTransform Fill;
        public UnityEngine.UI.Image FillImage;
        public RectTransform Plate;
        public TextMeshProUGUI Label;
        public float Shown;
    }

    readonly Dictionary<IHealthBar, Bar> bars = new Dictionary<IHealthBar, Bar>();
    readonly Stack<Bar> unused = new Stack<Bar>();

    void Awake()
    {
        Instance = this;
    }

    public void Track(IHealthBar target)
    {
        if (bars.ContainsKey(target)) return;

        Bar bar = unused.Count > 0 ? unused.Pop() : Create();
        bar.Back.sizeDelta = new Vector2(target.BarWidth, 12f);
        SetLabel(bar, target.BarLabel);
        bar.Shown = target.Health01;
        bars[target] = bar;
    }

    public void Untrack(IHealthBar target)
    {
        if (!bars.TryGetValue(target, out Bar bar)) return;

        bars.Remove(target);

        // The UI may already be gone while the scene closes
        if (bar.Root == null) return;

        bar.Root.gameObject.SetActive(false);
        unused.Push(bar);
    }

    void LateUpdate()
    {
        Camera view = Camera.main;
        if (view == null) return;

        foreach (KeyValuePair<IHealthBar, Bar> pair in bars)
        {
            IHealthBar target = pair.Key;
            Bar bar = pair.Value;
            Vector3 world = target.BarPosition;
            Vector3 screen = view.WorldToScreenPoint(world);
            bool visible = screen.z > 0f && view.pixelRect.Contains(screen);

            if (bar.Root.gameObject.activeSelf != visible) bar.Root.gameObject.SetActive(visible);
            if (!visible) continue;

            float pixelsPerTile = (view.WorldToScreenPoint(world + view.transform.right * 10f) - screen).magnitude;
            float scale = Mathf.Clamp(pixelsPerTile / FullSizePixelsPerTile, 0.5f, 1f);

            bar.Root.position = new Vector3(screen.x, screen.y, 0f);
            bar.Root.localScale = Vector3.one * scale;
            bar.Plate.gameObject.SetActive(scale >= LabelMinScale);
            if (bar.Label.text != target.BarLabel) SetLabel(bar, target.BarLabel);

            bar.Shown = Mathf.MoveTowards(bar.Shown, target.Health01, Time.deltaTime * 2f);
            bar.Fill.anchorMax = new Vector2(bar.Shown, 1f);
            bar.FillImage.color = target.BarColor;
        }
    }

    static void SetLabel(Bar bar, string text)
    {
        bar.Label.text = text;
        bar.Plate.sizeDelta = new Vector2(bar.Label.GetPreferredValues(text).x + 12f, 20f);
    }

    Bar Create()
    {
        Bar bar = new Bar { Root = UiKit.Rect("HealthBar", transform, Vector2.one * 0.5f, Vector2.zero, Vector2.zero) };

        bar.Back = UiKit.Rect("Back", bar.Root, Vector2.one * 0.5f, Vector2.zero, new Vector2(64f, 12f));
        bar.Back.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.8f);
        bar.Back.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        RectTransform inner = UiKit.Rect("Inner", bar.Back, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(inner, 2f);

        bar.Fill = UiKit.Rect("Fill", inner, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(bar.Fill);
        bar.FillImage = bar.Fill.gameObject.AddComponent<UnityEngine.UI.Image>();
        bar.FillImage.raycastTarget = false;

        bar.Plate = UiKit.Rect("Plate", bar.Root, Vector2.one * 0.5f, new Vector2(0f, 18f), new Vector2(60f, 20f));
        UiKit.Image(bar.Plate, UiKit.Panel);

        RectTransform label = UiKit.Rect("Label", bar.Plate, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(label);
        bar.Label = UiKit.Label(label, "", 14f, UiKit.Text);
        bar.Label.fontStyle = FontStyles.Bold;

        bar.Root.gameObject.SetActive(false);
        return bar;
    }
}
