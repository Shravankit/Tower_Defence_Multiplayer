using UnityEngine;

/// <summary>A circle on the ground that shows the range of a tower.</summary>
public class RangeCircle : MonoBehaviour
{
    const int Steps = 48;

    LineRenderer line;
    float shownRadius;

    public Color Color
    {
        set => line.startColor = line.endColor = value;
    }

    public static RangeCircle Create(Transform parent)
    {
        RangeCircle circle = new GameObject("Range").AddComponent<RangeCircle>();
        circle.transform.SetParent(parent, false);

        circle.line = circle.gameObject.AddComponent<LineRenderer>();
        circle.line.useWorldSpace = false;
        circle.line.loop = true;
        circle.line.widthMultiplier = 0.6f;
        circle.line.material = new Material(Shader.Find("Sprites/Default"));
        circle.line.positionCount = Steps;
        return circle;
    }

    public void SetRadius(float radius)
    {
        if (radius == shownRadius) return;

        shownRadius = radius;

        for (int i = 0; i < Steps; i++)
        {
            float angle = i * Mathf.PI * 2f / Steps;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.6f, Mathf.Sin(angle) * radius));
        }
    }
}
