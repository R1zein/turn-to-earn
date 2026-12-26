using System.Collections.Generic;
using UnityEngine;
using Zenject;

[RequireComponent(typeof(NPCMotor), typeof(TargetSeeker), typeof(StatsHandler))]
public abstract class NPCFacade : MonoBehaviour
{
    [SerializeField, Min(0f)] private float attackDistance = 2f;
    [Inject] private WeaponSight sight;
    public AllResources requiredResources;

    protected Animator animator;
    protected NPCMotor motor;
    protected StatsHandler statsHandler;
    private Collider bodyCollider;
    private TargetSeeker seeker;
    private Targetable chosen;
    private Targetable barrier;
    private bool isHeldStill;
    private bool wasFollowingPortalRoute;
    private IReadOnlyList<Vector3> route;
    private int routeIndex;
    private float restUntil;

    private const float RouteArrival = 2f;
    private const float RouteRest = 3f;

    public StatsHandler Health => statsHandler;
    public Vector3 AimPoint => bodyCollider.bounds.center;
    protected virtual Vector3 AttackOrigin => AimPoint;
    // What it is after, or what stands in the way of that.
    protected Targetable Target => barrier != null ? barrier : chosen;
    protected virtual float EngageDistance => attackDistance;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        motor = GetComponent<NPCMotor>();
        bodyCollider = GetComponent<Collider>();
        seeker = GetComponent<TargetSeeker>();
        statsHandler = GetComponent<StatsHandler>();
    }

    private void OnEnable()
    {
        statsHandler.OnDeath += Death;
        seeker.OnTargetChanged += OnTargetChanged;
        chosen = seeker.Current;
    }

    private void OnDisable()
    {
        statsHandler.OnDeath -= Death;
        seeker.OnTargetChanged -= OnTargetChanged;
        chosen = null;
        barrier = null;
    }

    private void OnTargetChanged(Targetable target) => chosen = target;

    private void Update()
    {
        if (isHeldStill || statsHandler.IsDead)
            return;

        bool hasPortalOrder = motor.FollowPortalRoute();
        if (wasFollowingPortalRoute && !hasPortalOrder)
            seeker.RequestRescan();
        wasFollowingPortalRoute = hasPortalOrder;
        barrier = null;
        Vector3 point = default;
        bool engaging = !hasPortalOrder && CanEngage(out point);
        if (!engaging && !hasPortalOrder)
        {
            // It keeps its way in mind while it breaks through, so that a target that
            // walked off to the side is followed instead of the barrier.
            Advance();
            barrier = FindBarrier();
            engaging = barrier != null && CanEngage(out point);
        }
        if (engaging)
        {
            motor.Stop();
            motor.Face(point);
        }
        NPCAnimationControl(engaging);
    }

    // What has to be broken down to go on. Friends have nothing of the kind.
    protected virtual Targetable FindBarrier() => null;

    private void Advance()
    {
        if (chosen != null && chosen.IsAvailable)
            motor.MoveTo(seeker.NavigationPoint ?? chosen.ClosestPoint(transform.position));
        else if (route != null)
            FollowRoute();
        else
            motor.Stop();
    }

    // What it does while it has no target: walks these points in a circle, or stands at
    // the only one. It notices and loses targets by `profile` instead of its own.
    public void Roam(IReadOnlyList<Vector3> points, TargetProfile profile)
    {
        route = points;
        routeIndex = 0;
        seeker.Use(profile);
    }

    private void FollowRoute()
    {
        Vector3 offset = Vector3.ProjectOnPlane(route[routeIndex] - transform.position, Vector3.up);
        if (offset.sqrMagnitude > RouteArrival * RouteArrival)
        {
            motor.MoveTo(route[routeIndex]);
            restUntil = Time.time + RouteRest;
            return;
        }

        motor.Stop();
        if (route.Count > 1 && Time.time >= restUntil)
            routeIndex = (routeIndex + 1) % route.Count;
    }

    public bool IsNearTarget(float distance) => Target != null && Target.IsAvailable
        && (Target.ClosestPoint(AimPoint) - AimPoint).sqrMagnitude <= distance * distance;

    public void ReturnTo(Vector3 point)
    {
        motor.Relocate(point);
        seeker.RequestRescan();
    }

    private bool CanEngage(out Vector3 point)
    {
        point = Vector3.zero;
        if (Target == null || !Target.IsAvailable || motor.IsAirborne || motor.IsTraversingLink)
            return false;

        Vector3 origin = AttackOrigin;
        point = Target.ClosestPoint(origin);
        Vector3 direction = point - origin;
        if (direction.sqrMagnitude > EngageDistance * EngageDistance)
            return false;
        return direction.sqrMagnitude < 0.0001f
            || sight.Trace(transform, new Ray(origin, direction.normalized), direction.magnitude) is not RaycastHit hit
            || hit.transform.IsChildOf(Target.transform);
    }

    // A shooting-range dummy can settle vertically and still takes damage.
    public void HoldStill()
    {
        isHeldStill = true;
        seeker.enabled = false;
        motor.Park(RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ);
        animator.SetBool("Idle", true);
    }

    private void Death()
    {
        seeker.enabled = false;
        PlayDeath();
        bodyCollider.enabled = false;
        motor.Park(RigidbodyConstraints.FreezeAll);
        Destroy(gameObject, 3f);
    }

    protected virtual void PlayDeath() => animator.SetBool("Death", true);

    protected virtual void NPCAnimationControl(bool engaging)
    {
        animator.SetBool("Attack", engaging);
        animator.SetBool("Run", !engaging && motor.IsMoving);
        animator.SetBool("Idle", !engaging && !motor.IsMoving);
    }
}
