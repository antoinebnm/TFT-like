using UnityEngine;

public class GameManager : MonoBehaviour
{
    public ChampionSpawner spawner;
    public ChampionData[] pool;

    // TODO: delete - leftover test spawn. Buying from the shop now populates the bench.
    [SerializeField]
    private bool spawnTestChampionsOnStart = false;

    void Start()
    {
        if (!spawnTestChampionsOnStart)
            return;

        if (spawner == null || pool == null || pool.Length == 0)
        {
            Debug.LogError("GameManager: spawner or pool is not set.");
            return;
        }

        // TEMP: spawn 3 champs
        for (int i = 0; i < Mathf.Min(3, pool.Length); i++)
        {
            spawner.SpawnChampion(pool[i]);
        }
    }
}
