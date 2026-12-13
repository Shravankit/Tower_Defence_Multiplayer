using UnityEngine;

/// <summary>Shows the tower model and its range on the tile under the mouse while an item is dragged.</summary>
public class DropPreview : MonoBehaviour
{
    MaterialPropertyBlock block;
    GameObject model;
    RangeCircle circle;

    public static DropPreview Create()
    {
        DropPreview preview = new GameObject("DropPreview").AddComponent<DropPreview>();
        preview.Build(TowerSystem.Instance.TowerPrefab);
        preview.Hide();
        return preview;
    }

    void Build(GameObject towerPrefab)
    {
        block = new MaterialPropertyBlock();
        model = new GameObject("Model");
        model.transform.SetParent(transform, false);

        // Only the meshes: the preview must not shoot or count as a tower
        foreach (MeshFilter source in towerPrefab.GetComponentsInChildren<MeshFilter>())
        {
            GameObject part = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(model.transform, false);
            part.transform.localPosition = towerPrefab.transform.InverseTransformPoint(source.transform.position);
            part.transform.localRotation = Quaternion.Inverse(towerPrefab.transform.rotation) * source.transform.rotation;
            part.transform.localScale = source.transform.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        }

        circle = RangeCircle.Create(transform);
        circle.SetRadius(towerPrefab.GetComponent<ToargetLocator>().Range);
    }

    public void Show(Vector2Int coordinates, bool valid, bool showModel)
    {
        Color color = valid ? UiKit.Good : UiKit.Danger;

        gameObject.SetActive(true);
        transform.position = new Vector3(coordinates.x * 10f, 0f, coordinates.y * 10f);
        model.SetActive(showModel);
        circle.Color = color;

        block.SetColor("_Color", color);
        block.SetColor("_BaseColor", color);
        foreach (MeshRenderer mesh in model.GetComponentsInChildren<MeshRenderer>()) mesh.SetPropertyBlock(block);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
