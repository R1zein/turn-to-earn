using System.Collections.Generic;
using UnityEngine;

// Game-wide tuning. Read-only at runtime: nothing writes into this asset.
[CreateAssetMenu(menuName = "Data/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Time")]
    [SerializeField] private float secondsPerHour = 20;
    [SerializeField, Range(0, 24)] private int startHour = 7;
    [SerializeField] private TimePeriod[] dayPeriods;

    [Header("Sky (curves and gradients span the whole day: hour 0..24, gradient 0..1)")]
    [Tooltip("The sun rises when this period begins")]
    [SerializeField] private TimePeriod dawnPeriod;
    [Tooltip("The sun sets when this period ends")]
    [SerializeField] private TimePeriod duskPeriod;
    [SerializeField] private Material daySkybox;
    [SerializeField] private Material nightSkybox;
    [SerializeField, Range(0, 90)] private float noonSunElevation = 55;
    [SerializeField, Range(0, 90)] private float moonElevation = 40;
    [Tooltip("Compass direction of the sun at noon; it rises 90 deg before and sets 90 deg after")]
    [SerializeField] private float noonSunYaw = 307;
    [SerializeField] private Gradient sunColor = new Gradient();
    [SerializeField] private AnimationCurve sunIntensity = AnimationCurve.Constant(0, 24, 1);
    [SerializeField] private AnimationCurve ambientIntensity = AnimationCurve.Constant(0, 24, 1);
    [Tooltip("Exposure of whichever skybox is up; keep it low at sunrise and sunset, where they swap")]
    [SerializeField] private AnimationCurve skyExposure = AnimationCurve.Constant(0, 24, 1);
    [SerializeField] private Gradient fogColor = new Gradient();

    [Header("Waves")]
    [Tooltip("A wave starts at every portal each time this period begins")]
    [SerializeField] private TimePeriod wavePeriod;
    [SerializeField] private Enemy waveEnemy;
    [Tooltip("One more species unlocks each night from night two, in this order")]
    [SerializeField] private Enemy[] nightCreatures = System.Array.Empty<Enemy>();
    [Tooltip("Enemies per portal on the first wave; each wave adds 2 per wave number")]
    [SerializeField] private int waveBaseCount = 5;
    [SerializeField] private float waveSpawnInterval = 1;
    [Tooltip("Heavy enemy that joins the waves from wave Spider First Wave on")]
    [SerializeField] private Enemy spiderEnemy;
    [Tooltip("Number of the first wave (1-based) with spiders")]
    [SerializeField] private int spiderFirstWave = 3;
    [Tooltip("Spiders per wave, across all portals, added for every wave from the first spider wave on")]
    [SerializeField] private int spidersPerWave = 1;

    [Header("Camps: enemies living on the map, apart from the waves")]
    [Tooltip("What guards and patrols go after and from how far; its Max Distance is how near the player has to come")]
    [SerializeField] private TargetProfile campProfile;
    [Tooltip("A camp's enemies appear when the player is this near its centre, m, and not nearer than half of it")]
    [SerializeField] private float campWakeDistance = 140f;
    [Tooltip("They vanish when the player is this far, m")]
    [SerializeField] private float campSleepDistance = 180f;
    [Tooltip("Seconds before a camp killed to the last one comes back")]
    [SerializeField] private float campRespawnSeconds = 600f;

    [Header("Core of the base: strikes back when it is hurt")]
    [Tooltip("A discharge each time the core loses this share of its full health")]
    [SerializeField, Range(0.01f, 1f)] private float coreDischargeShare = 0.05f;
    [Tooltip("Enemies struck by one discharge, the nearest first")]
    [SerializeField] private int coreDischargeTargets = 5;
    [SerializeField] private float coreDischargeDamage = 60f;
    [Tooltip("How far lightning reaches from the core, m")]
    [SerializeField] private float coreDischargeRadius = 15f;
    [SerializeField] private LightningBolt coreBolt;
    [Tooltip("Visual spawned on each enemy struck")]
    [SerializeField] private GameObject coreBoltHit;

    [Header("Drone bomb")]
    [SerializeField] private DroneBomb bombPrefab;
    [Tooltip("Blast radius, m. With the damages below a 100 HP zombie dies within ~7 m: a crowd of ten")]
    [SerializeField] private float bombRadius = 9f;
    [SerializeField] private float bombCenterDamage = 300f;
    [Tooltip("Damage right at the edge of the radius; it falls linearly from the centre")]
    [SerializeField] private float bombEdgeDamage = 50f;
    [Tooltip("Visual spawned at the blast")]
    [SerializeField] private GameObject bombEffect;
    [Tooltip("Scale of the visual: its flash is 4 m across at 1, so 2.5 roughly matches the radius")]
    [SerializeField] private float bombEffectScale = 2.5f;

    [Header("Shooting range (drone scene)")]
    [Tooltip("Dummy placed on every spot of the range; it stands still")]
    [SerializeField] private Enemy rangeTarget;
    [Tooltip("Seconds before a killed dummy is replaced")]
    [SerializeField] private float rangeRespawnDelay = 3f;

    [Header("Build grid")]
    [Tooltip("How far from the core of the base anything can be built, m")]
    [SerializeField] private float buildRadius = 60f;
    [Tooltip("Cell side, m. Footprints are set per building on GridBuilding: wall 4x2, tower 3x3, gate 6x2")]
    [SerializeField] private float buildCellSize = 1f;
    [Tooltip("Buildings stand on multiples of this height, m, so neighbours on almost level ground line up")]
    [SerializeField] private float buildHeightStep = 0.5f;
    [Tooltip("Cells drawn around the aimed building")]
    [SerializeField] private int buildGridRadius = 14;
    [Tooltip("How far from its spot next to a socket the aim can be for a building to snap there, m")]
    [SerializeField] private float buildSnapDistance = 2.5f;
    [Tooltip("Icon of the DISMANTLE card in the build menu")]
    [SerializeField] private Sprite dismantleIcon;

    [Header("Shop and building")]
    [SerializeField] private BotOffer[] botOffers;
    [SerializeField] private BuildOption[] buildOptions;
    [Tooltip("Post at the corner where two placed walls meet")]
    [SerializeField] private GameObject wallCornerPost;
    [Tooltip("Piece of wall continuing past its +X end to the corner post")]
    [SerializeField] private GameObject wallArmRight;
    [Tooltip("Piece of wall continuing past its -X end to the corner post")]
    [SerializeField] private GameObject wallArmLeft;
    [Tooltip("One step of the stairs between walls at different heights: 0.25 m rise, 0.4 m run")]
    [SerializeField] private GameObject wallStairStep;
    [Tooltip("Corner of two walls with both walkways inside the L, in the through wall's frame at its +X end. Until set, a post and an arm stand in")]
    [SerializeField] private GameObject wallCornerInner;
    [Tooltip("Same, the butting wall one height step lower")]
    [SerializeField] private GameObject wallCornerInnerButtLower;
    [Tooltip("Same, the butting wall one height step higher")]
    [SerializeField] private GameObject wallCornerInnerButtHigher;
    [Tooltip("Corner of two walls with both walkways outside the L, in the through wall's frame at its +X end")]
    [SerializeField] private GameObject wallCornerOuter;
    [SerializeField] private GameObject wallCornerOuterButtLower;
    [SerializeField] private GameObject wallCornerOuterButtHigher;

    [Header("Water")]
    [Tooltip("Player speed while swimming (walk is 5, run 9)")]
    [SerializeField] private float swimSpeed = 2.5f;

    [Header("World markers")]
    [Tooltip("Health bars further than this from the camera are hidden")]
    [SerializeField] private float healthBarDistance = 30;

    [Header("Input")]
    // Measured 2026-10-08 on Windows with both input backends active: old
    // GetAxisRaw("Mouse X/Y") was exactly 0.05 of the Input System delta, every frame.
    [Tooltip("Input System mouse delta -> old Input Manager \"Mouse X/Y\" units, which the look sensitivity was tuned against")]
    [SerializeField] private float lookScale = 0.05f;
    // Input System normalizes scroll to +-1 per notch, same as old mouseScrollDelta on Windows.
    [Tooltip("Input System scroll -> old Input.mouseScrollDelta units")]
    [SerializeField] private float scrollScale = 1f;
    [Tooltip("Drone: on-screen cursor pixels per pixel of mouse movement")]
    [SerializeField] private float droneCursorSpeed = 1f;
    [Tooltip("Drone aiming (RMB): degrees the aim turns per pixel of mouse movement")]
    [SerializeField] private float droneAimSensitivity = 0.1f;

    public float SecondsPerHour => secondsPerHour;
    public int StartHour => startHour;
    public IReadOnlyList<TimePeriod> DayPeriods => dayPeriods;

    public float SunriseHour => dawnPeriod.periodStart;
    public float SunsetHour => duskPeriod.periodEnd;
    // From the start of dusk to the end of dawn: torches burn.
    public bool IsDark(float hour) => hour >= duskPeriod.periodStart || hour < dawnPeriod.periodEnd;
    public Material DaySkybox => daySkybox;
    public Material NightSkybox => nightSkybox;
    public float NoonSunElevation => noonSunElevation;
    public float MoonElevation => moonElevation;
    public float NoonSunYaw => noonSunYaw;
    public Gradient SunColor => sunColor;
    public AnimationCurve SunIntensity => sunIntensity;
    public AnimationCurve AmbientIntensity => ambientIntensity;
    public AnimationCurve SkyExposure => skyExposure;
    public Gradient FogColor => fogColor;

    public TimePeriod WavePeriod => wavePeriod;
    public Enemy WaveEnemy => waveEnemy;
    public IReadOnlyList<Enemy> NightCreatures => nightCreatures;
    public int WaveBaseCount => waveBaseCount;
    public float WaveSpawnInterval => waveSpawnInterval;
    public Enemy SpiderEnemy => spiderEnemy;
    public int SpiderFirstWave => spiderFirstWave;
    public int SpidersPerWave => spidersPerWave;
    public DroneBomb BombPrefab => bombPrefab;
    public float BombRadius => bombRadius;
    public float BombCenterDamage => bombCenterDamage;
    public float BombEdgeDamage => bombEdgeDamage;
    public GameObject BombEffect => bombEffect;
    public float BombEffectScale => bombEffectScale;
    public Enemy RangeTarget => rangeTarget;
    public float RangeRespawnDelay => rangeRespawnDelay;

    public TargetProfile CampProfile => campProfile;
    public float CampWakeDistance => campWakeDistance;
    public float CampSleepDistance => campSleepDistance;
    public float CampRespawnSeconds => campRespawnSeconds;

    public float CoreDischargeShare => coreDischargeShare;
    public int CoreDischargeTargets => coreDischargeTargets;
    public float CoreDischargeDamage => coreDischargeDamage;
    public float CoreDischargeRadius => coreDischargeRadius;
    public LightningBolt CoreBolt => coreBolt;
    public GameObject CoreBoltHit => coreBoltHit;

    public float BuildRadius => buildRadius;
    public float BuildCellSize => buildCellSize;
    public float BuildHeightStep => buildHeightStep;
    public int BuildGridRadius => buildGridRadius;
    public float BuildSnapDistance => buildSnapDistance;
    public Sprite DismantleIcon => dismantleIcon;

    public IReadOnlyList<BotOffer> BotOffers => botOffers;
    public IReadOnlyList<BuildOption> BuildOptions => buildOptions;
    public GameObject WallCornerPost => wallCornerPost;
    public GameObject WallArmRight => wallArmRight;
    public GameObject WallArmLeft => wallArmLeft;
    public GameObject WallStairStep => wallStairStep;
    public GameObject WallCornerInner => wallCornerInner;
    public GameObject WallCornerInnerButtLower => wallCornerInnerButtLower;
    public GameObject WallCornerInnerButtHigher => wallCornerInnerButtHigher;
    public GameObject WallCornerOuter => wallCornerOuter;
    public GameObject WallCornerOuterButtLower => wallCornerOuterButtLower;
    public GameObject WallCornerOuterButtHigher => wallCornerOuterButtHigher;

    public float SwimSpeed => swimSpeed;
    public float HealthBarDistance => healthBarDistance;

    public float LookScale => lookScale;
    public float DroneCursorSpeed => droneCursorSpeed;
    public float DroneAimSensitivity => droneAimSensitivity;
    public float ScrollScale => scrollScale;
}
