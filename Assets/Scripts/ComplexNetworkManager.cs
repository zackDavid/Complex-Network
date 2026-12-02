using System.Collections.Generic;
using UnityEngine;

public class ComplexNetworkManager : MonoBehaviour
{
    [Header("Referencias")]
    public GameObject nodePrefab;
    public Material edgeMaterial;

    [Header("Parámetros de Física")]
    [Range(0.1f, 5f)] public float repulsionForce = 1.5f;
    [Range(0.01f, 1f)] public float attractionForce = 0.08f;
    public float idealEdgeLength = 3.5f;
    public float damping = 0.85f;
    public float centerGravity = 0.02f;

    [Header("Colores de Comunidades (HDR)")]
    public Color[] communityColors = new Color[] {
        new Color(0.0f, 1.8f, 2.2f), // Cian (Núcleo)
        new Color(2.2f, 0.2f, 1.4f), // Magenta (Financiero)
        new Color(2.2f, 1.4f, 0.1f), // Ámbar (Usuarios)
        new Color(0.1f, 2.0f, 1.0f)  // Esmeralda (Cloud)
    };

    public List<NetworkNode> nodes = new List<NetworkNode>();
    public List<(NetworkNode a, NetworkNode b, LineRenderer line)> edges = new List<(NetworkNode, NetworkNode, LineRenderer)>();

    void Start()
    {
        GenerateScaleFreeCommunities(4, 16); // 64 nodos totales
    }

    void GenerateScaleFreeCommunities(int numCommunities, int nodesPerCommunity)
    {
        int idCounter = 0;

        for (int c = 0; c < numCommunities; c++)
        {
            List<NetworkNode> clusterNodes = new List<NetworkNode>();
            Vector3 clusterCenter = Random.onUnitSphere * 6f;

            for (int i = 0; i < nodesPerCommunity; i++)
            {
                Vector3 pos = clusterCenter + Random.insideUnitSphere * 3f;
                GameObject obj = Instantiate(nodePrefab, pos, Quaternion.identity, transform);
                NetworkNode node = obj.GetComponent<NetworkNode>();
                node.Initialize(idCounter++, c, communityColors[c]);
                nodes.Add(node);
                clusterNodes.Add(node);

                // Conexión preferencial: el nodo 0 es el Hub principal del clúster
                if (i > 0)
                {
                    int targetIndex = (i < 4 || Random.value < 0.6f) ? 0 : Random.Range(1, i);
                    CreateEdge(node, clusterNodes[targetIndex]);
                }
            }
        }

        // Crear 10 enlaces puente entre comunidades distintas
        for (int b = 0; b < 10; b++)
        {
            NetworkNode a = nodes[Random.Range(0, nodes.Count)];
            NetworkNode target = nodes[Random.Range(0, nodes.Count)];
            if (a.community != target.community && !a.neighbors.Contains(target))
            {
                CreateEdge(a, target);
            }
        }

        foreach (var n in nodes) n.UpdateScale();
    }

    void CreateEdge(NetworkNode a, NetworkNode b)
    {
        a.neighbors.Add(b);
        b.neighbors.Add(a);
        a.degree++;
        b.degree++;

        GameObject lineObj = new GameObject($"Edge_{a.id}_{b.id}");
        lineObj.transform.parent = transform;
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = edgeMaterial;
        lr.startWidth = 0.04f;
        lr.endWidth = 0.04f;
        lr.positionCount = 2;
        lr.startColor = new Color(1, 1, 1, 0.25f);
        lr.endColor = new Color(1, 1, 1, 0.25f);

        edges.Add((a, b, lr));
    }

    void FixedUpdate()
    {
        ApplyForces();
        UpdatePositionsAndEdges();
    }

    void ApplyForces()
    {
        int count = nodes.Count;

        // 1. Repulsión entre todos los nodos (Ley de Coulomb)
        for (int i = 0; i < count; i++)
        {
            for (int j = i + 1; j < count; j++)
            {
                Vector3 dir = nodes[i].transform.position - nodes[j].transform.position;
                float distSq = dir.sqrMagnitude + 0.1f; // Evitar división por cero
                Vector3 force = dir.normalized * (repulsionForce / distSq);

                nodes[i].velocity += force;
                nodes[j].velocity -= force;
            }
            // Gravedad suave hacia el centro (0,0,0) para que la red no se disperse
            nodes[i].velocity -= nodes[i].transform.position * centerGravity;
        }

        // 2. Atracción en los enlaces (Ley de Hooke)
        foreach (var edge in edges)
        {
            Vector3 dir = edge.b.transform.position - edge.a.transform.position;
            float dist = dir.magnitude;
            float displacement = dist - idealEdgeLength;
            Vector3 force = dir.normalized * (displacement * attractionForce);

            edge.a.velocity += force;
            edge.b.velocity -= force;
        }
    }

    void UpdatePositionsAndEdges()
    {
        foreach (var n in nodes)
        {
            n.velocity *= damping;
            n.transform.position += n.velocity * Time.fixedDeltaTime * 10f;
        }

        foreach (var edge in edges)
        {
            edge.line.SetPosition(0, edge.a.transform.position);
            edge.line.SetPosition(1, edge.b.transform.position);
        }
    }

    void HandleSelection()
{
    if (Input.GetMouseButtonDown(0))
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            NetworkNode selected = hit.collider.GetComponent<NetworkNode>();
            if (selected != null)
            {
                foreach (var n in nodes)
                {
                    bool isFocus = (n == selected || selected.neighbors.Contains(n));
                    n.SetVisualState(isFocus ? 2.0f : 0.15f); // Resalta o atenúa
                }
            }
        }
    }
}
}