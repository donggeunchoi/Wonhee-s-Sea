using System.Collections.Generic;
using UnityEngine;

public class FishSpawner : MonoBehaviour
{
    [SerializeField] private Transform _player;
    [SerializeField] private DepthCalculator _depthCalculator;
    [SerializeField] private List<FishRoot> _fishPrefabs = new List<FishRoot>();

    [SerializeField] private List<SpeciesSpawnOverride> _speciesSpawnOverrides = new List<SpeciesSpawnOverride>();
    [SerializeField, Min(1)] private int _maxAlivePerSpecies = 6;
    [SerializeField, Min(0.1f)] private float _refreshInterval = 2f;
    [SerializeField] private Vector2 _horizontalBounds = new Vector2(-10f, 10f);
    [SerializeField] private Vector2 _depthBounds = new Vector2(0f, 100f);
    [SerializeField] private LayerMask _spawnObstacleLayers;
    [SerializeField, Min(1)] private int _activationsPerFrame = 2;
    [SerializeField, Min(0)] private int _nearbyPerSpecies;

    [Header("스폰 테스트")]
    [SerializeField] private bool _ignoreSpawnLimit;

    private const float ActivationMargin = 5f;
    private const float DeactivationMargin = 9f;
    private const float SafeDistance = 4f;
    private const int SpawnAttempts = 8;
    private const float SpawnClearance = 0.25f;
    private const float ViewSpawnClearance = 0.5f;
    private const float FishSpawnSpacing = 1.1f;

    [System.Serializable]
    private sealed class SpeciesSpawnOverride
    {
        public FishRoot Prefab;
        [Min(0)] public int MaxAlive;
        [Min(0f)] public float RespawnDelay;
    }

    private sealed class FishSlot
    {
        public FishRoot Prefab;
        public float MinY;
        public float MaxY;
        public Vector3 Position;
        public FishRoot Instance;
        public bool Alive;
        public float RespawnTime;
        public float RespawnDelay;
    }

    private readonly List<FishSlot> _slots = new List<FishSlot>();
    private readonly Dictionary<int, int> _nearbyCounts = new Dictionary<int, int>();
    private Camera _camera;
    private float _nextNearbyRefresh;

    private void Start()
    {
        if (_player != null && _depthCalculator != null && _player.TryGetComponent(out PlayerMovement movement))
            movement.SetSurfaceBoundary(_depthCalculator);

        if (_player == null || _depthCalculator == null || JsonManager.Ins == null)
        {
            Debug.LogError("FishSpawner: missing player, depth calculator, or fish data.", this);
            enabled = false;
            return;
        }

        _camera = Camera.main;
        var user = UserManager.Ins;
        var allowedIds = user?.dungeonSpawnFishIds;
        var quest = user?.ActiveMainQuest;
        int questFishId = quest != null && ( quest.CollectionType1 == ( int ) ECollectionType.DungeonFishCaught || quest.CollectionType1 == ( int ) ECollectionType.Fish ) ? quest.CollectionType2 : 0;
        var registeredIds = new HashSet<int>();

        foreach (FishRoot prefab in _fishPrefabs)
        {
            if (prefab == null || (allowedIds != null && allowedIds.Count > 0 &&
                !allowedIds.Contains(prefab.FishId) && prefab.FishId != questFishId))
                continue;

            FishData data = JsonManager.Ins.GetDataByKey<FishData>(prefab.FishId, fish => fish.fishId);
            if (data == null || !registeredIds.Add(prefab.FishId))
                continue;

            float minDepth = Mathf.Max(0f, _depthBounds.x);
            float maxDepth = _depthBounds.y;
            if (!_ignoreSpawnLimit)
            {
                minDepth = Mathf.Max(minDepth, data.minDepth);
                maxDepth = Mathf.Min(maxDepth, data.maxDepth);
            }

            if (minDepth > maxDepth)
                continue;

            SpeciesSpawnOverride spawnOverride = _speciesSpawnOverrides.Find(entry => entry != null && entry.Prefab == prefab);
            int maxAlive = spawnOverride != null && spawnOverride.MaxAlive > 0 ? spawnOverride.MaxAlive : _maxAlivePerSpecies;
            float respawnDelay = spawnOverride != null && spawnOverride.RespawnDelay > 0f ? spawnOverride.RespawnDelay : _refreshInterval;
            for (int i = 0; i < maxAlive; i++)
            {
                var slot = new FishSlot
                {
                    Prefab = prefab,
                    RespawnDelay = respawnDelay,
                    MinY = _depthCalculator.SurfaceY - maxDepth,
                    MaxY = _depthCalculator.SurfaceY - minDepth
                };
                for( int attempt = 0; attempt < SpawnAttempts; attempt++ )
                {
                    Vector3 position = RandomPosition( slot );
                    if( IsSpawnBlocked( position ) || IsNearFish( slot, position ) )
                        continue;

                    slot.Position = position;
                    slot.Alive = true;
                    break;
                }
                _slots.Add(slot);
            }
        }
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || _player == null)
            return;

        Vector2 center = _camera != null ? _camera.transform.position : _player.position;
        float halfHeight = _camera != null && _camera.orthographic ? _camera.orthographicSize : 6f;
        float halfWidth = _camera != null ? halfHeight * _camera.aspect : 10f;
        var view = new Vector2(halfWidth, halfHeight);
        if( _nearbyPerSpecies > 0 && Time.time >= _nextNearbyRefresh )
        {
            PlaceNearbySlots( center, view );
            _nextNearbyRefresh = Time.time + _refreshInterval;
        }

        int activationsLeft = _activationsPerFrame;

        foreach (FishSlot slot in _slots)
        {
            if (!slot.Alive && Time.time >= slot.RespawnTime)
                TryRespawn(slot, center, view);

            if (!slot.Alive)
                continue;

            if (slot.Instance != null && slot.Instance.gameObject.activeSelf)
            {
                slot.Position = slot.Instance.transform.position;
                if (!IsWithinView(slot.Position, center, view, DeactivationMargin))
                {
                    slot.Instance.HpUI?.Hide();
                    slot.Instance.gameObject.SetActive(false);
                }
                continue;
            }

            if (activationsLeft <= 0 || !IsWithinView(slot.Position, center, view, ActivationMargin))
                continue;

            if( !TryPrepareActivation( slot, center, view ) )
                continue;

            Activate(slot);
            activationsLeft--;
        }
    }

    private bool TryPrepareActivation( FishSlot slot, Vector2 center, Vector2 view )
    {
        if( slot.Instance != null && !slot.Instance.Stats.IsDead )
            return !IsWithinView( slot.Position, center, view, ViewSpawnClearance );

        if( IsValidSpawnPosition( slot, slot.Position, center, view ) )
            return true;

        for( int attempt = 0; attempt < SpawnAttempts; attempt++ )
        {
            if( !TryGetNearbyPosition( slot, center, view, out Vector3 position ) ||
                !IsValidSpawnPosition( slot, position, center, view ) )
                continue;

            slot.Position = position;
            return true;
        }

        slot.Alive = false;
        slot.RespawnTime = Time.time + slot.RespawnDelay;
        return false;
    }

    private void Activate(FishSlot slot)
    {
        if (slot.Instance == null)
        {
            slot.Instance = Instantiate(slot.Prefab, slot.Position, Quaternion.identity, transform);
            slot.Instance.Controller.SetSurfaceBoundary(_depthCalculator);
            slot.Instance.Controller.SetObstacleLayers( _spawnObstacleLayers );
            slot.Instance.Stats.SetDeathHandler(() => Release(slot));
            return;
        }

        if (slot.Instance.Stats.IsDead)
            ResetForRespawn(slot.Instance, slot.Position);

        slot.Instance.gameObject.SetActive(true);
    }

    private static void ResetForRespawn(FishRoot fish, Vector3 position)
    {
        fish.transform.position = position;
        if (fish.Rb != null)
        {
            fish.Rb.position = position;
            fish.Rb.velocity = Vector2.zero;
            fish.Rb.angularVelocity = 0f;
        }

        fish.Stats.Init(fish);
        fish.Sensor.Init(fish);
        fish.Controller.ResetForSpawn();
        fish.HpUI?.Init(fish.Stats);
    }

    private void Release(FishSlot slot)
    {
        slot.Alive = false;
        slot.RespawnTime = Time.time + slot.RespawnDelay;
        slot.Instance.gameObject.SetActive(false);
    }

    private void TryRespawn(FishSlot slot, Vector2 center, Vector2 view)
    {
        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            Vector3 position = RandomPosition(slot);
            if( _nearbyPerSpecies > 0 && attempt < SpawnAttempts / 2 &&
                TryGetNearbyPosition( slot, center, view, out Vector3 nearby ) )
                position = nearby;

            if( !IsValidSpawnPosition( slot, position, center, view ) )
                continue;

            slot.Position = position;
            slot.Alive = true;
            return;
        }

        slot.RespawnTime = Time.time + slot.RespawnDelay;
    }

    private void PlaceNearbySlots( Vector2 center, Vector2 view )
    {
        var nearbyView = new Vector2( view.x + 2f, view.y );
        _nearbyCounts.Clear();
        foreach( FishSlot slot in _slots )
        {
            if( !slot.Alive || !IsWithinView( slot.Position, center, nearbyView, 0f ) )
                continue;

            int fishId = slot.Prefab.FishId;
            _nearbyCounts.TryGetValue( fishId, out int count );
            _nearbyCounts[ fishId ] = count + 1;
        }

        foreach( FishSlot slot in _slots )
        {
            if( !slot.Alive || slot.Instance != null ||
                IsWithinView( slot.Position, center, nearbyView, 0f ) )
                continue;

            int fishId = slot.Prefab.FishId;
            _nearbyCounts.TryGetValue( fishId, out int count );
            if( count >= _nearbyPerSpecies )
                continue;

            for( int attempt = 0; attempt < SpawnAttempts; attempt++ )
            {
                if( !TryGetNearbyPosition( slot, center, view, out Vector3 position ) ||
                    !IsValidSpawnPosition( slot, position, center, view ) )
                    continue;

                slot.Position = position;
                _nearbyCounts[ fishId ] = count + 1;
                break;
            }
        }
    }

    private bool TryGetNearbyPosition( FishSlot slot, Vector2 center, Vector2 view, out Vector3 position )
    {
        position = default;
        float minY = Mathf.Max( slot.MinY, center.y - view.y );
        float maxY = Mathf.Min( slot.MaxY, center.y + view.y );
        if( minY > maxY )
            return false;

        float left = center.x - view.x;
        float right = center.x + view.x;
        float minX = Mathf.Max( _horizontalBounds.x, right + ViewSpawnClearance + SpawnClearance );
        float maxX = Mathf.Min( _horizontalBounds.y, right + 2f );
        float leftMin = Mathf.Max( _horizontalBounds.x, left - 2f );
        float leftMax = Mathf.Min( _horizontalBounds.y, left - ViewSpawnClearance - SpawnClearance );
        if( leftMin <= leftMax && ( minX > maxX || Random.value < 0.5f ) )
        {
            minX = leftMin;
            maxX = leftMax;
        }

        if( minX > maxX )
            return false;

        position = new Vector3( Random.Range( minX, maxX ), Random.Range( minY, maxY ), 0f );
        return true;
    }

    private bool IsValidSpawnPosition( FishSlot slot, Vector3 position, Vector2 center, Vector2 view )
    {
        return !IsWithinView( position, center, view, ViewSpawnClearance ) &&
            ((Vector2)(position - _player.position)).sqrMagnitude >= SafeDistance * SafeDistance &&
            !IsSpawnBlocked( position ) && !IsNearFish( slot, position );
    }

    private bool IsNearFish( FishSlot slot, Vector2 position )
    {
        foreach( FishSlot other in _slots )
        {
            if( other == slot || !other.Alive )
                continue;

            Vector2 otherPosition = other.Instance != null && other.Instance.gameObject.activeSelf
                ? other.Instance.transform.position
                : other.Position;
            if( ( otherPosition - position ).sqrMagnitude < FishSpawnSpacing * FishSpawnSpacing )
                return true;
        }

        return false;
    }

    private Vector3 RandomPosition(FishSlot slot)
    {
        return new Vector3(Random.Range(_horizontalBounds.x, _horizontalBounds.y),
            Random.Range(slot.MinY, slot.MaxY), 0f);
    }

    private bool IsSpawnBlocked( Vector2 position )
    {
        return _spawnObstacleLayers.value != 0 &&
            Physics2D.OverlapCircle( position, SpawnClearance, _spawnObstacleLayers.value ) != null;
    }

    private static bool IsWithinView(Vector2 position, Vector2 center, Vector2 view, float margin)
    {
        Vector2 offset = position - center;
        return Mathf.Abs(offset.x) <= view.x + margin && Mathf.Abs(offset.y) <= view.y + margin;
    }
}
