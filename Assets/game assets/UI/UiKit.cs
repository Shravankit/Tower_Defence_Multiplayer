using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Colors, generated sprites and small helpers shared by all UI of the game.</summary>
public static class UiKit
{
    public static readonly Color Panel = new Color(0.030f, 0.034f, 0.045f, 0.94f);
    public static readonly Color Slot = new Color(0.085f, 0.095f, 0.120f, 1f);
    public static readonly Color Accent = new Color(0.120f, 0.270f, 0.460f, 1f);
    public static readonly Color Text = new Color(0.86f, 0.88f, 0.91f, 1f);
    public static readonly Color MutedText = new Color(0.56f, 0.60f, 0.67f, 1f);
    public static readonly Color Good = new Color(0.27f, 0.66f, 0.37f, 1f);
    public static readonly Color Danger = new Color(0.86f, 0.31f, 0.29f, 1f);
    public static readonly Color Gold = new Color(0.88f, 0.69f, 0.27f, 1f);
    public static readonly Color Fire = new Color(0.90f, 0.44f, 0.17f, 1f);
    public static readonly Color Ice = new Color(0.38f, 0.69f, 0.88f, 1f);
    public static readonly Color Storm = new Color(0.66f, 0.48f, 0.89f, 1f);

    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    // ---------------------------------------------------------------- building blocks

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static void Stretch(RectTransform rect, float margin = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = Vector2.one * -margin;
    }

    public static UnityEngine.UI.Image Image(RectTransform rect, Color color, bool raycast = false, Sprite sprite = null)
    {
        UnityEngine.UI.Image image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite != null ? sprite : Rounded;
        image.type = sprite != null ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static TextMeshProUGUI Label(RectTransform rect, string text, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    public static UnityEngine.UI.Button Button(RectTransform rect, string text, UnityEngine.Events.UnityAction onClick)
    {
        UnityEngine.UI.Image image = Image(rect, Accent, true);
        UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            GameAudio.Play(Sound.Click);
            EventSystem.current.SetSelectedGameObject(null); // or the space bar would press it again
        });
        button.onClick.AddListener(onClick);

        RectTransform labelRect = Rect("Label", rect, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        Stretch(labelRect);
        Label(labelRect, text, 22f, Text);
        return button;
    }

    /// <summary>Gives an existing canvas the same look as the generated UI.</summary>
    public static void Restyle(GameObject root)
    {
        foreach (UnityEngine.UI.Image image in root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            bool isButton = image.GetComponent<UnityEngine.UI.Button>() != null;
            bool isInput = image.GetComponent<TMP_InputField>() != null;

            image.sprite = Rounded;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = isButton ? Accent : isInput ? Slot : Panel;
        }

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = text.name == "Placeholder" ? MutedText : Text;
        }

        foreach (UnityEngine.UI.Text text in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
        {
            text.color = Text;
        }
    }

    // ---------------------------------------------------------------- generated sprites

    public static Sprite Rounded => Get("rounded", 32, 10f, p => RoundedBox(p, 0.31f));
    public static Sprite Circle => Get("circle", 64, 0f, p => p.magnitude - 0.48f);

    public static Sprite TowerIcon => Get("tower", 96, 0f, p => Polygon(p,
        -0.30f, -0.44f, 0.30f, -0.44f, 0.22f, 0.08f, 0.34f, 0.14f, 0.34f, 0.44f, 0.20f, 0.44f, 0.20f, 0.32f, 0.07f, 0.32f,
        0.07f, 0.44f, -0.07f, 0.44f, -0.07f, 0.32f, -0.20f, 0.32f, -0.20f, 0.44f, -0.34f, 0.44f, -0.34f, 0.14f, -0.22f, 0.08f));

    public static Sprite ElementIcon(Element element)
    {
        switch (element)
        {
            case Element.Fire:
                return Get("fire", 96, 0f, p => Polygon(p,
                    0f, -0.44f, 0.22f, -0.36f, 0.32f, -0.14f, 0.26f, 0.08f, 0.14f, 0.00f, 0.10f, 0.26f, -0.04f, 0.46f,
                    -0.08f, 0.22f, -0.22f, 0.06f, -0.32f, -0.14f, -0.22f, -0.36f));
            case Element.Ice:
                return Get("ice", 96, 0f, p => Mathf.Min(Line(p, 0f), Line(p, 60f), Line(p, 120f)));
            default:
                return Get("storm", 96, 0f, p => Polygon(p,
                    0.08f, 0.46f, -0.28f, -0.06f, -0.04f, -0.06f, -0.12f, -0.46f, 0.28f, 0.10f, 0.04f, 0.10f, 0.22f, 0.46f));
        }
    }

    public static Sprite PowerIcon(PowerUp kind)
    {
        switch (kind)
        {
            case PowerUp.Freeze:
                return ElementIcon(Element.Ice);
            case PowerUp.Overcharge: // double arrow up
                return Get("overcharge", 96, 0f, p => Mathf.Min(Chevron(p - new Vector2(0f, 0.14f)), Chevron(p + new Vector2(0f, 0.20f))));
            case PowerUp.Repair: // plus
                return Get("repair", 96, 0f, p => Mathf.Min(Box(p, 0.13f, 0.42f), Box(p, 0.42f, 0.13f)));
            default: // rock with a tail
                return Get("meteor", 96, 0f, p => Mathf.Min((p - new Vector2(-0.14f, -0.14f)).magnitude - 0.28f,
                    Polygon(p, -0.34f, 0.04f, 0.46f, 0.46f, 0.04f, -0.34f)));
        }
    }

    public static Color PowerColor(PowerUp kind)
    {
        switch (kind)
        {
            case PowerUp.Freeze: return Ice;
            case PowerUp.Overcharge: return Gold;
            case PowerUp.Repair: return Good;
            default: return Fire;
        }
    }

    // Shapes are distances in a -0.5..0.5 square, negative = inside
    static Sprite Get(string key, int size, float border, System.Func<Vector2, float> shape)
    {
        if (sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = key,
            wrapMode = TextureWrapMode.Clamp,
        };
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - shape(point) * size));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0,
            SpriteMeshType.FullRect, Vector4.one * border);
        sprites[key] = sprite;
        return sprite;
    }

    static float Box(Vector2 p, float halfWidth, float halfHeight)
    {
        return Mathf.Max(Mathf.Abs(p.x) - halfWidth, Mathf.Abs(p.y) - halfHeight);
    }

    static float RoundedBox(Vector2 p, float radius)
    {
        float inner = 0.5f - radius;
        Vector2 q = new Vector2(Mathf.Max(Mathf.Abs(p.x) - inner, 0f), Mathf.Max(Mathf.Abs(p.y) - inner, 0f));
        return q.magnitude - radius;
    }

    static float Line(Vector2 p, float angle)
    {
        Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        float along = Mathf.Clamp(Vector2.Dot(p, direction), -0.4f, 0.4f);
        return (p - direction * along).magnitude - 0.06f;
    }

    static float Chevron(Vector2 p)
    {
        return Polygon(p, -0.34f, -0.14f, 0f, 0.20f, 0.34f, -0.14f, 0.34f, 0.04f, 0f, 0.38f, -0.34f, 0.04f);
    }

    static float Polygon(Vector2 p, params float[] points)
    {
        float distance = float.MaxValue;
        bool inside = false;
        int count = points.Length / 2;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            Vector2 a = new Vector2(points[i * 2], points[i * 2 + 1]);
            Vector2 b = new Vector2(points[j * 2], points[j * 2 + 1]);
            Vector2 edge = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude);

            distance = Mathf.Min(distance, (p - a - edge * t).magnitude);
            if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }

        return inside ? -distance : distance;
    }
}
