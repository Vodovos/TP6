using System.Collections.Generic;
using UnityEngine;

public class ItemSpawnerManager : MonoBehaviour
{
    [Header("Configuración General")]
    [SerializeField] private int minThreshold = 3;
    [SerializeField] private int maxItems = 5;

    [Header("Munición (Cubos)")]
    [SerializeField] private GameObject ammoPrefab;
    [SerializeField] private Transform[] ammoSpawnPoints;

    [Header("Monedas (Esferas)")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private Transform[] coinSpawnPoints;

    private readonly List<GameObject> spawnedAmmo = new List<GameObject>();
    private readonly List<GameObject> spawnedCoins = new List<GameObject>();

    void Start()
    {
        foreach (AmmoItem item in FindObjectsByType<AmmoItem>(FindObjectsSortMode.None))
        {
            spawnedAmmo.Add(item.gameObject);
        }

        foreach (CoinItem item in FindObjectsByType<CoinItem>(FindObjectsSortMode.None))
        {
            spawnedCoins.Add(item.gameObject);
        }
    }

    void Update()
    {
        spawnedAmmo.RemoveAll(item => item == null);
        spawnedCoins.RemoveAll(item => item == null);

        if (spawnedAmmo.Count < minThreshold)
        {
            int toSpawn = maxItems - spawnedAmmo.Count;
            SpawnBatch(ammoPrefab, ammoSpawnPoints, spawnedAmmo, toSpawn, "Munición");
        }

        if (spawnedCoins.Count < minThreshold)
        {
            int toSpawn = maxItems - spawnedCoins.Count;
            SpawnBatch(coinPrefab, coinSpawnPoints, spawnedCoins, toSpawn, "Moneda");
        }
    }

    void SpawnBatch(GameObject prefab, Transform[] spawnPoints, List<GameObject> activeList, int count, string itemName)
    {
        if (prefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

        List<Transform> freePoints = new List<Transform>();
        foreach (Transform point in spawnPoints)
        {
            if (point == null) continue;

            bool occupied = false;
            foreach (GameObject activeItem in activeList)
            {
                if (activeItem != null && Vector3.Distance(activeItem.transform.position, point.position) < 0.75f)
                {
                    occupied = true;
                    break;
                }
            }

            if (!occupied)
            {
                freePoints.Add(point);
            }
        }

        for (int i = 0; i < count; i++)
        {
            Transform chosenPoint = null;

            if (freePoints.Count > 0)
            {
                int randomIndex = Random.Range(0, freePoints.Count);
                chosenPoint = freePoints[randomIndex];
                freePoints.RemoveAt(randomIndex);
            }
            else
            {
                chosenPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            }

            if (chosenPoint != null)
            {
                GameObject newItem = Instantiate(prefab, chosenPoint.position, prefab.transform.rotation);
                activeList.Add(newItem);
            }
        }

        Debug.Log($"[Spawner] Respawneados {count} ítems de {itemName}. Total activo en escena: {activeList.Count}");
    }
}