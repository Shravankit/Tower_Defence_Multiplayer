using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Floating numbers, bursts and the freeze and meteor effects. Added by the GameHud; without it all calls do nothing.</summary>
public class GameEffects : MonoBehaviour
{
    /// <summary>Seconds a meteor falls. The boom in the Meteor sound comes at the same moment.</summary>
    public const float MeteorFall = 0.4f;

    const float PopupSeconds = 1.1f;

    static readonly Color rock = new Color(0.45f, 0.43f, 0.42f);

    class Popup
    {
        public RectTransform Rect;
        public TextMeshProUGUI Label;
        public Vector3 World;
        public float Age;
    }

    static GameEffects instance;

    readonly List<Popup> popups = new List<Popup>();
    readonly Stack<Popup> unused = new Stack<Popup>();

    RectTransform popupLayer;
    UnityEngine.UI.Image frost;
    ParticleSystem particles;
    Material particleMaterial;

    public void Setup(RectTransform canvas)
    {
        instance = this;

        RectTransform frostRect = UiKit.Rect("Frost", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(frostRect);
        frost = frostRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        frost.raycastTarget = false;
        frost.enabled = false;

        popupLayer = UiKit.Rect("Popups", canvas, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        UiKit.Stretch(popupLayer);

        BuildParticles();
    }

    // One system for all bursts, it only emits when a burst is wanted
    void BuildParticles()
    {
        particles = new GameObject("Burst Particles").AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 3000;
        main.gravityModifier = 2.5f;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = false;

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        particleMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = UiKit.Circle.texture };
        particles.GetComponent<ParticleSystemRenderer>().material = particleMaterial;
    }

    void OnDestroy()
    {
        if (particleMaterial != null) Destroy(particleMaterial);
    }

    // ---------------------------------------------------------------- floating numbers

    public static void Text(Vector3 position, string text, Color color)
    {
        if (instance != null) instance.AddPopup(position, text, color);
    }

    void AddPopup(Vector3 position, string text, Color color)
    {
        Popup popup = unused.Count > 0 ? unused.Pop() : CreatePopup();
        popup.World = position + Vector3.up * 5f;
        popup.Age = 0f;
        popup.Label.text = text;
        popup.Label.color = color;
        popups.Add(popup);
        MovePopup(popup);
        popup.Rect.gameObject.SetActive(true);
    }

    Popup CreatePopup()
    {
        RectTransform rect = UiKit.Rect("Popup", popupLayer, Vector2.one * 0.5f, Vector2.zero, new Vector2(120f, 34f));
        TextMeshProUGUI label = UiKit.Label(rect, "", 26f, Color.white);
        label.fontStyle = FontStyles.Bold;
        return new Popup { Rect = rect, Label = label };
    }

    void LateUpdate()
    {
        frost.enabled = PowerUps.EnemiesFrozen;
        if (frost.enabled)
        {
            float strength = Mathf.Clamp01(PowerUps.Instance.Remaining01(PowerUp.Freeze) * 4f);
            Color color = UiKit.Ice;
            color.a = strength * (0.16f + 0.03f * Mathf.Sin(Time.time * 3f));
            frost.color = color;
        }

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup popup = popups[i];
            popup.Age += Time.deltaTime;

            if (popup.Age < PopupSeconds)
            {
                MovePopup(popup);
                continue;
            }

            popup.Rect.gameObject.SetActive(false);
            popups.RemoveAt(i);
            unused.Push(popup);
        }
    }

    void MovePopup(Popup popup)
    {
        Camera view = Camera.main;
        if (view == null) return;

        float age = popup.Age / PopupSeconds;
        Vector3 screen = view.WorldToScreenPoint(popup.World);
        float rise = 60f * (1f - (1f - age) * (1f - age)) * popupLayer.lossyScale.y;

        popup.Rect.position = new Vector3(screen.x, screen.y + rise, 0f);
        popup.Rect.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, age * 6f);
        popup.Label.alpha = Mathf.Clamp01((1f - age) * 2.5f);
    }

    // ---------------------------------------------------------------- bursts

    public static void EnemyDied(Vector3 position, float size)
    {
        if (instance == null) return;

        Vector3 centre = position + Vector3.up * 2.5f * size;
        instance.Burst(centre, UiKit.Danger, 12, 13f * size, 1.3f * size);
        instance.Burst(centre, UiKit.Gold, 6, 16f * size, 0.9f * size);
    }

    public static void TowerLost(Vector3 position)
    {
        if (instance == null) return;

        Vector3 centre = position + Vector3.up * 4f;
        instance.Burst(centre, rock, 24, 18f, 2f);
        instance.Burst(centre, UiKit.Fire, 12, 14f, 1.8f);
    }

    public static void TowerChanged(Vector3 position, Color color)
    {
        if (instance != null) instance.Burst(position + Vector3.up * 4f, color, 14, 14f, 1.1f);
    }

    public static void Freeze()
    {
        if (instance == null) return;

        foreach (Enemies enemy in Enemies.Active)
        {
            instance.Burst(enemy.transform.position + Vector3.up * 3f, UiKit.Ice, 10, 9f, 1.2f);
        }
    }

    void Burst(Vector3 position, Color color, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) + 0.4f;
            Color shade = color * Random.Range(0.75f, 1.2f);
            shade.a = 1f;
            Emit(position, direction * (speed * Random.Range(0.4f, 1f)), shade, size * Random.Range(0.6f, 1.2f), Random.Range(0.35f, 0.75f));
        }
    }

    void Emit(Vector3 position, Vector3 velocity, Color color, float size, float seconds)
    {
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startColor = color,
            startSize = size,
            startLifetime = seconds,
        };
        particles.Emit(emit, 1);
    }

    // ---------------------------------------------------------------- meteor

    /// <summary>One burning rock falls onto every enemy. The damage belongs to the PowerUps.</summary>
    public static void Meteors()
    {
        if (instance == null) return;

        foreach (Enemies enemy in Enemies.Active) instance.StartCoroutine(instance.Fall(enemy.transform));
    }

    IEnumerator Fall(Transform target)
    {
        Vector3 start = new Vector3(-25f, 70f, 15f);
        Vector3 goal = target.position;

        for (float time = 0f; time < MeteorFall; time += Time.deltaTime)
        {
            if (target.gameObject.activeSelf) goal = target.position;

            float part = time / MeteorFall;
            Vector3 position = goal + start * (1f - part * part);

            Emit(position, Vector3.zero, rock, 4f, 0.06f);
            Emit(position + Random.insideUnitSphere, Vector3.zero, UiKit.Fire, 3.5f, 0.3f);
            Emit(position + Random.insideUnitSphere, Vector3.zero, UiKit.Gold, 2f, 0.2f);
            yield return null;
        }

        Emit(goal + Vector3.up * 2f, Vector3.zero, new Color(1f, 0.85f, 0.55f), 12f, 0.15f);
        Burst(goal + Vector3.up, UiKit.Fire, 16, 20f, 2f);
        Burst(goal + Vector3.up, rock, 8, 15f, 1.4f);
    }
}
