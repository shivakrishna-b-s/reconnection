using Fusion;
using UnityEngine;

/// <summary>
/// Simple collectable object that is pooled.  When it's collected, the timer resets and a new location is picked.
/// </summary>
public class CollectableBehaviour : NetworkBehaviour
{
    [SerializeField, Tooltip("The minimum position at which collectables can be generated.")]
    private Vector3 startMin;

    [SerializeField, Tooltip("The maximum position at which collectables can be generated.")]
    private Vector3 startMax;

    [SerializeField, Tooltip("The minimum amount of time in seconds of the delay before a collectable is respawned.")]
    private float pickDelayMin;

    [SerializeField, Tooltip("The maximum amount of time in seconds of the delay before a collectable is respawned.")]
    private float pickDelayMax;

    [Networked, OnChangedRender(nameof(OnCollectedChanged)), Tooltip("Can this collectable currently be collected.")]
    public NetworkBool canCollect { get; set; }

    [SerializeField(), Tooltip("The GameObject the represents the renderer for this collectable.")]
    GameObject collectableRenderer;

    /// <summary>
    /// The timer at which the collectable is respawned.
    /// </summary>
    [Networked()]
    public TickTimer respawnTimer { get; set; }

    /// <summary>
    /// a local timer that checks that "fakes" the collectable being collected locally but when elapsed will force OnCollectChanged to trigger.  
    /// Starts as 0.2 to prevent sfx triggering on spawn.
    /// </summary>
    float localCollectionTime = 0.2f;

    [SerializeField, Tooltip("How long before the local collection will check to see if it was actually collected or not.")]
    float localCollectionTimeMax = 3f;

    [SerializeField, Tooltip("Reference to the collectable's audio source.")]
    AudioSource sfx;

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            Vector3 randomPos = Vector3.zero;
            randomPos.x        = Random.Range(startMin.x, startMax.x);
            randomPos.z        = Random.Range(startMin.z, startMax.z);
            transform.position = randomPos;

            respawnTimer = TickTimer.CreateFromSeconds(Runner, Random.Range(pickDelayMin, pickDelayMax));
        }

        OnCollectedChanged();
    }

    public void ForcePositionSync()
    {
        var networkTransform = GetComponent<NetworkTransform>();
        transform.position = networkTransform.Data.Position;
        transform.rotation = networkTransform.Data.Rotation;
    }

    private void OnCollectedChanged()
    {
        collectableRenderer.SetActive(canCollect);
        
        // This means the object has been collected
        if (localCollectionTime <= 0f && !canCollect)
            sfx.Play();

        localCollectionTime = 0f;
    }

    public override void FixedUpdateNetwork()
    {
        if (!canCollect && respawnTimer.Expired(Runner))
        {
            // Sets a new random position when the collectable respawns.
            Vector3 randomPos = Vector3.zero;
            randomPos.x = Random.Range(startMin.x, startMax.x);
            randomPos.z = Random.Range(startMin.z, startMax.z);
            transform.position = randomPos;

            canCollect = true;
        }
    }

    public void Collect()
    {
        canCollect = false;
        respawnTimer = TickTimer.CreateFromSeconds(Runner, Random.Range(pickDelayMin, pickDelayMax));
    }

    internal void LocalCollect()
    {
        if (localCollectionTime <= 0f)
        {
            localCollectionTime = localCollectionTimeMax;
            collectableRenderer.SetActive(false);
            sfx.Play();
        }
    }

    private void Update()
    {
        if (localCollectionTime > localCollectionTimeMax)
        {
            localCollectionTime -= Time.deltaTime;
            if (localCollectionTime <= 0)
            {
                OnCollectedChanged();
            }
        }
    }
}