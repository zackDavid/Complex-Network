using System.Collections.Generic;
using UnityEngine;

public class NetworkNode : MonoBehaviour
{
    public int id;
    public int community; // 0 a 3
    public int degree;
    public Vector3 velocity;
    public List<NetworkNode> neighbors = new List<NetworkNode>();

    private Renderer rend;
    private MaterialPropertyBlock propBlock;
    private Color baseColor;

    public void Initialize(int id, int community, Color color)
    {
        this.id = id;
        this.community = community;
        this.baseColor = color;
        rend = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();
        SetVisualState(1f); // Brillo normal
    }

    public void UpdateScale()
    {
        // Escala proporcional al grado (hubs más grandes)
        float size = 0.35f + Mathf.Sqrt(degree) * 0.25f;
        transform.localScale = Vector3.one * size;
    }

    public void SetVisualState(float intensityMultiplier)
    {
        rend.GetPropertyBlock(propBlock);
        // Color HDR para activar el Bloom en URP
        propBlock.SetColor("_BaseColor", baseColor * intensityMultiplier);
        rend.SetPropertyBlock(propBlock);
    }
}
