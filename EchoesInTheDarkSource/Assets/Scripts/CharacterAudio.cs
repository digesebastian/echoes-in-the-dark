using UnityEngine;
using FMODUnity;

public enum FloorLoudnessLevel
{
    Quiet,
    Normal,
    Loud,
    VeryLoud
}

[System.Serializable]
public struct LoudnessTierSettings
{
    [Range(0.2f, 2.5f)] public float circleMultiplier;
    [Range(0f, 2f)] public float volumeMultiplier;
}

[RequireComponent(typeof(Rigidbody2D))]
public class CharacterAudio : MonoBehaviour
{
    [Header("FMOD Setup")]
    public EventReference footstepEvent;
    public bool isPlayer = false; 
    
    [Header("Volume Setup")]
    [Range(0f, 15f)] public float volumeMultiplier = 1f;

    [Header("Floor Loudness Tiers (Normal = 1.0 Reference)")]
    public LoudnessTierSettings quietTier = new LoudnessTierSettings { circleMultiplier = 0.7f, volumeMultiplier = 0.6f };
    public LoudnessTierSettings normalTier = new LoudnessTierSettings { circleMultiplier = 1.0f, volumeMultiplier = 1.0f };
    public LoudnessTierSettings loudTier = new LoudnessTierSettings { circleMultiplier = 1.3f, volumeMultiplier = 1.35f };
    public LoudnessTierSettings veryLoudTier = new LoudnessTierSettings { circleMultiplier = 1.6f, volumeMultiplier = 1.7f };

    [Header("Surface Detection")]
    [Tooltip("The physics layer containing your floor zones")]
    public LayerMask floorLayer;
    public FloorLoudnessLevel concreteLoudness = FloorLoudnessLevel.Normal;
    public FloorLoudnessLevel woodLoudness = FloorLoudnessLevel.Loud;
    public FloorLoudnessLevel metalLoudness = FloorLoudnessLevel.VeryLoud;
    public FloorLoudnessLevel groundLoudness = FloorLoudnessLevel.Quiet;
    public FloorLoudnessLevel rockLoudness = FloorLoudnessLevel.Normal;

    [Header("Timing (Stopwatch)")]
    [Tooltip("Seconds between footsteps while walking")]
    public float walkStepInterval = 0.45f;

    public float CurrentCircleMultiplier { get; private set; } = 1f;

    private int currentSurfaceIndex = 0;
    private float currentTierVolumeMultiplier = 1f;
    private float stepTimer = 0f;
    private bool wasMoving = false; 
    private float currentMomentum = 0f;
    private Rigidbody2D rb;
    private FMOD.Studio.EventDescription footstepDesc; 

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        
        // Preload the audio samples into RAM so they play instantly without lag
        footstepDesc = RuntimeManager.GetEventDescription(footstepEvent);
        footstepDesc.loadSampleData();
    }

    void Update()
    {
        UpdateSurface();

        float currentVelocity = rb.linearVelocity.magnitude;
        bool isMoving = currentVelocity > 0.1f;
        
        int fmodSpeedParam = 1; 
        float targetInterval = walkStepInterval;

        if (currentVelocity > 6.5f) // Sprinting
        {
            fmodSpeedParam = 2;
            targetInterval = walkStepInterval * 0.6f; 
        }
        else if (isMoving && currentVelocity < 2.5f) // Sneaking
        {
            fmodSpeedParam = 0;
            targetInterval = walkStepInterval * 1.5f; 
        }

        // Dynamic Momentum Swell (Player Only)
        if (isPlayer)
        {
            float targetMomentum = 0f;
            float growthRate = 3.0f; // Fast decay when stopped

            if (isMoving)
            {
                targetMomentum = (fmodSpeedParam == 2) ? 1.0f : ((fmodSpeedParam == 1) ? 0.75f : 0.2f);
                growthRate = (fmodSpeedParam == 2) ? 0.6f : 0.4f; 
            }
            
            currentMomentum = Mathf.MoveTowards(currentMomentum, targetMomentum, Time.deltaTime * growthRate);
        }

        // Time tracker & micro-step fix
        if (isMoving)
        {
            if (!wasMoving)
            {
                PlayFootstep(fmodSpeedParam); // Instantly play the first step
                stepTimer = 0f;               
            }
            else
            {
                stepTimer += Time.deltaTime;
                if (stepTimer >= targetInterval)
                {
                    PlayFootstep(fmodSpeedParam);
                    stepTimer = 0f; 
                }
            }
        }
        else 
        {
            stepTimer = 0f;
        }

        wasMoving = isMoving;
    }

    private void UpdateSurface()
    {
        Collider2D floorCollider = Physics2D.OverlapPoint(rb.position, floorLayer);
        FloorLoudnessLevel loudness = FloorLoudnessLevel.Normal;

        if (floorCollider != null)
        {
            if (floorCollider.CompareTag("Concrete"))
            {
                currentSurfaceIndex = 0;
                loudness = concreteLoudness;
            }
            else if (floorCollider.CompareTag("Wood"))
            {
                currentSurfaceIndex = 1;
                loudness = woodLoudness;
            }
            else if (floorCollider.CompareTag("Metal"))
            {
                currentSurfaceIndex = 2;
                loudness = metalLoudness;
            }
            else if (floorCollider.CompareTag("Ground"))
            {
                currentSurfaceIndex = 3;
                loudness = groundLoudness;
            }
            else if (floorCollider.CompareTag("Rock"))
            {
                currentSurfaceIndex = 4;
                loudness = rockLoudness;
            }
        }
        else
        {
            currentSurfaceIndex = 0;
            loudness = concreteLoudness;
        }

        LoudnessTierSettings tier = GetTierSettings(loudness);
        CurrentCircleMultiplier = tier.circleMultiplier;
        currentTierVolumeMultiplier = tier.volumeMultiplier;
    }

    private LoudnessTierSettings GetTierSettings(FloorLoudnessLevel level)
    {
        return level switch
        {
            FloorLoudnessLevel.Quiet => quietTier,
            FloorLoudnessLevel.Loud => loudTier,
            FloorLoudnessLevel.VeryLoud => veryLoudTier,
            _ => normalTier
        };
    }

    private void PlayFootstep(int speedParam)
    {
        FMOD.Studio.EventInstance footstep = RuntimeManager.CreateInstance(footstepEvent);
        RuntimeManager.AttachInstanceToGameObject(footstep, gameObject); 
        
        footstep.setParameterByName("Surface", currentSurfaceIndex);
        footstep.setParameterByName("Speed", speedParam);
        footstep.setParameterByName("Momentum", isPlayer ? currentMomentum : 0f);
        
        // Master gain multiplied by the current floor tier's volume
        footstep.setVolume(volumeMultiplier * currentTierVolumeMultiplier);
        
        footstep.start();
        footstep.release();
    }

    void OnDestroy()
    {
        if (footstepDesc.isValid())
        {
            footstepDesc.unloadSampleData();
        }
    }
}