using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// Keeps a fixed-size crowd alive around the player.
/// Pedestrians that fall too far behind are recycled to a spot out of sight.
public class PedestrianCrowd : MonoBehaviour
{
    public GameObject[] pedestrianPrefabs;
    public Transform player;
    public int count = 40;
    public float minSpawnDistance = 10f;
    public float maxSpawnDistance = 60f;
    public float recycleDistance = 80f;

    readonly List<PedestrianAgent> agents = new List<PedestrianAgent>();
    Camera cam;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(0.2f);   // let MedinaBuilder bake the NavMesh first
        cam = Camera.main;

        if (!player)
        {
            var tp = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (tp) player = tp.transform;
            else
            {
                var pTag = GameObject.FindWithTag("Player");
                if (pTag) player = pTag.transform;
            }
        }
        if (!player) player = transform;

        for (int i = 0; i < count; i++)
        {
            if (!TryGetSpawnPoint(out var pos, false)) continue;
            GameObject go;
            if (pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 && pedestrianPrefabs[0] != null)
            {
                var prefab = pedestrianPrefabs[Random.Range(0, pedestrianPrefabs.Length)];
                go = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0, 360f), 0), transform);
            }
            else
            {
                go = CreateDefaultPedestrian(pos);
            }

            var ped = go.GetComponent<PedestrianAgent>();
            if (!ped) ped = go.AddComponent<PedestrianAgent>();
            agents.Add(ped);
        }

        while (true)
        {
            yield return new WaitForSeconds(1f);
            Recycle();
        }
    }

    GameObject CreateDefaultPedestrian(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Pedestrian";
        go.transform.position = pos + Vector3.up * 0.9f;
        go.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
        go.transform.SetParent(transform, true);

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(s);
        Color[] djellabaColors = {
            new Color(0.18f, 0.35f, 0.65f), // Blue
            new Color(0.85f, 0.82f, 0.75f), // Cream
            new Color(0.25f, 0.45f, 0.30f), // Olive Green
            new Color(0.65f, 0.22f, 0.22f), // Reddish Burgundy
            new Color(0.88f, 0.65f, 0.35f)  // Ochre / Gold
        };
        Color col = djellabaColors[Random.Range(0, djellabaColors.Length)];
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        go.GetComponent<Renderer>().sharedMaterial = mat;

        go.AddComponent<NavMeshAgent>();
        go.AddComponent<PedestrianAgent>();
        return go;
    }

    void Recycle()
    {
        if (!player) return;
        foreach (var ped in agents)
        {
            if (!ped) continue;
            float d = Vector3.Distance(ped.transform.position, player.position);
            if (d > recycleDistance && TryGetSpawnPoint(out var pos, true))
                ped.Teleport(pos);
        }
    }

    bool TryGetSpawnPoint(out Vector3 result, bool mustBeOffscreen)
    {
        if (!player) { result = Vector3.zero; return false; }
        for (int i = 0; i < 25; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector3 guess = player.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * dist;

            if (!NavMesh.SamplePosition(guess, out var hit, 12f, NavMesh.AllAreas)) continue;
            if (mustBeOffscreen && cam)
            {
                Vector3 vp = cam.WorldToViewportPoint(hit.position);
                bool visible = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
                if (visible) continue;
            }
            result = hit.position;
            return true;
        }
        result = Vector3.zero;
        return false;
    }
}
