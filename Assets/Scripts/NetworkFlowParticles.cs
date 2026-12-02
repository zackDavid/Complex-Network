using System.Collections.Generic;
using UnityEngine;

public class NetworkFlowParticles : MonoBehaviour
{
    public ComplexNetworkManager networkManager;
    public ParticleSystem flowSystem;

    [Tooltip("Partículas que viajan simultáneamente por cada enlace")]
    [Range(1, 5)] public int particlesPerEdge = 2;

    [Tooltip("Velocidad de desplazamiento a lo largo del enlace")]
    public float flowSpeed = 0.75f;

    private struct FlowSlot
    {
        public int edgeIndex;
        public float phaseOffset;
        public Color color;
    }

    private readonly List<FlowSlot> slots = new List<FlowSlot>();
    private ParticleSystem.Particle[] particleBuffer;
    private int lastEdgeCount = -1;

    void Start()
    {
        if (flowSystem == null)
            flowSystem = GetComponent<ParticleSystem>();

        if (networkManager == null)
            networkManager = FindFirstObjectByType<ComplexNetworkManager>();
    
        if (flowSystem == null)
            flowSystem = GetComponent<ParticleSystem>();

        if (networkManager == null)
            networkManager = FindFirstObjectByType<ComplexNetworkManager>();

        ApplyCircularTextureToMaterial();
    
    }

void RebuildParticlesIfNeeded()
    {
        if (networkManager == null || networkManager.edges.Count == 0)
            return;

        if (networkManager.edges.Count == lastEdgeCount && particleBuffer != null && particleBuffer.Length == slots.Count)
            return;

        lastEdgeCount = networkManager.edges.Count;
        slots.Clear();

        for (int e = 0; e < lastEdgeCount; e++)
        {
            var edge = networkManager.edges[e];
            int comm = edge.a.community;
            Color baseCol = (networkManager.communityColors != null && comm >= 0 && comm < networkManager.communityColors.Length)
                ? networkManager.communityColors[comm]
                : Color.white;

            for (int p = 0; p < particlesPerEdge; p++)
            {
                slots.Add(new FlowSlot
                {
                    edgeIndex = e,
                    phaseOffset = (float)p / particlesPerEdge + Random.Range(0f, 0.25f),
                    color = baseCol * 1.4f
                });
            }
        }

        flowSystem.Clear();
        var emitParams = new ParticleSystem.EmitParams();
        for (int i = 0; i < slots.Count; i++)
        {
            emitParams.position = Vector3.zero;
            emitParams.startColor = slots[i].color;
            emitParams.startSize = 0.35f;
            emitParams.startLifetime = 999f;
            flowSystem.Emit(emitParams, 1);
        }

        particleBuffer = new ParticleSystem.Particle[slots.Count];
    }

    void ApplyCircularTextureToMaterial()
    {
        var renderer = flowSystem.GetComponent<ParticleSystemRenderer>();
        if (renderer == null || renderer.sharedMaterial == null) return;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                // Bordes suaves (1 en el centro, 0 fuera del radio)
                float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1.0f, dist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        Material mat = renderer.material;
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", tex);
    }

    void Update()
    {
        if (networkManager == null || flowSystem == null) return;

        RebuildParticlesIfNeeded();
        if (slots.Count == 0) return;

        int alive = flowSystem.GetParticles(particleBuffer);
        if (alive < slots.Count)
        {
            RebuildParticlesIfNeeded();
            alive = flowSystem.GetParticles(particleBuffer);
        }

        float tBase = Time.time * flowSpeed;
        var edges = networkManager.edges;

        for (int i = 0; i < alive && i < slots.Count; i++)
        {
            FlowSlot slot = slots[i];
            if (slot.edgeIndex < 0 || slot.edgeIndex >= edges.Count) continue;

            var edge = edges[slot.edgeIndex];
            if (edge.a == null || edge.b == null) continue;

            // Progreso cíclico de 0.0 a 1.0 a lo largo del enlace
            float progress = (tBase + slot.phaseOffset) % 1f;

            Vector3 posA = edge.a.transform.position;
            Vector3 posB = edge.b.transform.position;

            particleBuffer[i].position = Vector3.Lerp(posA, posB, progress);
            particleBuffer[i].remainingLifetime = 999f;
        }

        flowSystem.SetParticles(particleBuffer, alive);
    }
}
