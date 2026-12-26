using System;
using UnityEngine;
using UnityEngine.AI;

// The agent plans and avoids neighbours. Physics owns the body's movement.
[RequireComponent(typeof(NavMeshAgent), typeof(Rigidbody), typeof(CapsuleCollider))]
public class NPCMotor : MonoBehaviour
{
    private const float RepathInterval = 0.35f;
    private const float DestinationShift = 0.5f;
    private const float ReattachDistance = 2f;
    private const float GroundLift = 0.2f;
    private const float GroundContact = 0.08f;
    private const float GroundFollow = 0.32f;
    private const float MaxStickSpeed = 5f;
    private const float PushGrace = 0.12f;
    private const float SteepestNormal = 0.38f;    // y of the normal, about 67 degrees

    private readonly RaycastHit[] groundHits = new RaycastHit[8];
    private NavMeshAgent agent;
    private Rigidbody body;
    private CapsuleCollider capsule;
    private int groundLayers;
    private float footRadius;    // of the widest collider it stands on: a spider's is a sphere
    private Vector3 orderedPoint;
    private float nextRepath;
    private float pushUntil;
    private bool hasOrder;
    private bool hasRequestedPath;
    private Vector3? facingPoint;
    private Vector3? portalExit;
    private NavMeshPath portalPath;

    public bool IsGrounded { get; private set; }
    public bool IsAirborne { get; private set; }
    public Vector3 Velocity => body.linearVelocity;
    public bool IsMoving => Horizontal(Velocity).sqrMagnitude > 0.04f;
    public bool IsTraversingLink => IsOnNavMesh && agent.isOnOffMeshLink;
    public bool CanPlanRoute => IsOnNavMesh && !IsAirborne && !IsTraversingLink;
    public bool HasPortalOrder => portalExit.HasValue;
    public event Action PathInterrupted;
    private bool IsOnNavMesh => agent.enabled && agent.isOnNavMesh;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        body = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        // A barricade is low: a wide body would ride up its edge and strike over it.
        groundLayers = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(Barricade.Layer);
        footRadius = capsule.radius;
        if (TryGetComponent(out SphereCollider sphere) && !sphere.isTrigger)
            footRadius = Mathf.Max(footRadius, sphere.radius);
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.autoTraverseOffMeshLink = false;
    }

    private void OnEnable() => agent.enabled = true;

    private void OnDisable()
    {
        agent.enabled = false;
        hasOrder = false;
        hasRequestedPath = false;
    }

    public bool TrySample(Vector3 point, float radius, out NavMeshHit hit)
    {
        // The spawner also samples using the agent settings on a prefab asset.
        NavMeshAgent settings = agent != null ? agent : GetComponent<NavMeshAgent>();
        var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = settings.areaMask };
        return NavMesh.SamplePosition(point, out hit, radius, filter);
    }

    public bool HasRoute(Vector3 point, NavMeshPath path) => CanPlanRoute
        && agent.CalculatePath(point, path) && path.status == NavMeshPathStatus.PathComplete;

    private bool HasOrder => hasOrder && IsOnNavMesh
        && (agent.pathPending || (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete));

    public void SetPortalExit(Vector3 point) => portalExit = point;

    public bool FollowPortalRoute()
    {
        if (portalExit is not Vector3 point)
            return false;
        if (IsTraversingLink || IsAirborne || !IsOnNavMesh)
            return true;

        portalPath ??= new NavMeshPath();
        if ((point - body.position).sqrMagnitude > 1f && (HasOrder || HasRoute(point, portalPath)))
        {
            MoveTo(point);
            return true;
        }

        portalExit = null;
        hasOrder = false;
        hasRequestedPath = false;
        return false;
    }

    public void Park(RigidbodyConstraints constraints)
    {
        body.constraints = constraints;
        enabled = false;
    }

    public void MoveTo(Vector3 point)
    {
        facingPoint = null;
        if (!IsOnNavMesh || IsAirborne || IsTraversingLink)
            return;

        agent.isStopped = false;
        if (hasRequestedPath && Time.time < nextRepath && (point - orderedPoint).sqrMagnitude < DestinationShift * DestinationShift)
            return;

        hasRequestedPath = true;
        orderedPoint = point;
        nextRepath = Time.time + RepathInterval;
        hasOrder = agent.SetDestination(point);
        if (!hasOrder && !HasPortalOrder)
            PathInterrupted?.Invoke();
    }

    // The first solid body on these layers that its own body would run into within `reach`
    // on the way it is walking now.
    public Collider ObstacleAhead(float reach, int layers)
    {
        if (!CanPlanRoute || !agent.hasPath)
            return null;

        // The body starts pressed against what it has already reached: a little thinner,
        // it does not overlap it, and the cast sees it.
        float radius = footRadius * 0.9f;
        Bounds bounds = capsule.bounds;
        Vector3 bottom = new Vector3(bounds.center.x, bounds.min.y + footRadius, bounds.center.z);
        Vector3 top = bottom + Vector3.up * Mathf.Max(0f, bounds.size.y - 2f * footRadius);
        Vector3 heading = Horizontal(agent.steeringTarget - body.position).normalized;
        return Physics.CapsuleCast(bottom, top, radius, heading, out RaycastHit hit, reach, layers, QueryTriggerInteraction.Ignore)
            ? hit.collider
            : null;
    }

    public void Stop()
    {
        facingPoint = null;
        if (IsOnNavMesh && !IsTraversingLink)
            agent.isStopped = true;
    }

    public void Face(Vector3 point)
    {
        facingPoint = point;
    }

    public void Push(Vector3 impulse)
    {
        Stop();
        IsAirborne = true;
        IsGrounded = false;
        pushUntil = Time.time + PushGrace;
        body.AddForce(impulse, ForceMode.Impulse);
    }

    // Puts the body somewhere else at once and forgets where it was going.
    public void Relocate(Vector3 point)
    {
        IsAirborne = false;
        agent.Warp(point);
        body.position = point;
        body.linearVelocity = Vector3.zero;
        hasOrder = false;
        hasRequestedPath = false;
    }

    private void Update()
    {
        if (!CanPlanRoute)
            return;

        agent.nextPosition = body.position;
        if (!hasOrder || agent.isStopped || agent.pathPending || agent.pathStatus == NavMeshPathStatus.PathComplete)
            return;

        hasOrder = false;
        float arrival = Mathf.Max(agent.stoppingDistance, DestinationShift);
        if (!HasPortalOrder && Horizontal(orderedPoint - body.position).sqrMagnitude > arrival * arrival)
            PathInterrupted?.Invoke();
    }

    private void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        RaycastHit ground = default;
        float gap = 0f;
        IsGrounded = (!IsAirborne || (Time.time >= pushUntil && velocity.y <= 0.1f))
            && FindGround(out ground, out gap);
        if (IsGrounded && (IsAirborne || !IsOnNavMesh))
            Reattach();
        if (IsAirborne)
            return;

        if (!IsGrounded)
            return;

        Vector3 wish = DesiredVelocity();
        float dt = Time.fixedDeltaTime;
        Vector3 planar = Vector3.MoveTowards(Horizontal(velocity), wish, agent.acceleration * dt);
        Vector3 normal = ground.normal;
        float vertical = -Vector3.Dot(planar, normal) / normal.y;
        // Follow the down-slope or a short step when leaving a crest. Pressed into the
        // surface, not straight down: down would also push the body along the slope.
        Vector3 stick = normal * Mathf.Clamp(gap * normal.y / dt, 0f, MaxStickSpeed);
        // Gravity acts after this and would drag the body down the slope: on a steep one
        // that beats its acceleration, and it stands or slides where the NavMesh lets it go.
        Vector3 slide = Vector3.ProjectOnPlane(Physics.gravity, normal) * dt;
        body.linearVelocity = planar + Vector3.up * vertical - stick - slide;
        Turn(facingPoint is Vector3 point && !IsTraversingLink ? Horizontal(point - body.position) : planar);
    }

    private bool FindGround(out RaycastHit support, out float gap)
    {
        Bounds bounds = capsule.bounds;
        float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.7f;
        Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius + GroundLift, bounds.center.z);
        float reach = IsGrounded ? GroundFollow : GroundContact;
        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits,
            GroundLift + reach + SlopeDrop(radius, SteepestNormal), groundLayers, QueryTriggerInteraction.Ignore);
        support = default;
        gap = 0f;
        float closest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];
            if (hit.rigidbody == body || (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                || hit.normal.y < SteepestNormal || hit.distance >= closest)
                continue;

            float hitGap = hit.distance - GroundLift - SlopeDrop(radius, hit.normal.y);
            if (hitGap > reach)
                continue;
            closest = hit.distance;
            support = hit;
            gap = hitGap;
        }
        return closest < float.PositiveInfinity;
    }

    // The probe is thinner than the body, so on a slope it goes this much lower than a body
    // that already touches the ground. Not a gap: pressing the body down into it would only
    // push it down the slope.
    private float SlopeDrop(float probeRadius, float normalY) => (footRadius - probeRadius) * (1f / normalY - 1f);

    private void Reattach()
    {
        IsAirborne = false;
        if (IsOnNavMesh && (agent.nextPosition - body.position).sqrMagnitude < DestinationShift * DestinationShift)
            return;

        if (TrySample(body.position, ReattachDistance, out NavMeshHit hit))
        {
            Vector3 physicalPosition = body.position;
            agent.Warp(hit.position);
            body.position = physicalPosition;
        }
        hasOrder = false;
        hasRequestedPath = false;
    }

    private Vector3 DesiredVelocity()
    {
        if (!IsOnNavMesh)
            return Vector3.zero;
        if (!IsTraversingLink)
            return agent.isStopped ? Vector3.zero : Horizontal(agent.desiredVelocity);

        // The mountain route already has a directed link. Let the body walk
        // along its slope and hand control back to the agent at the landing.
        Vector3 end = agent.currentOffMeshLinkData.endPos + Vector3.up * agent.baseOffset;
        Vector3 offset = end - body.position;
        Vector3 direction = Horizontal(offset);
        if (direction.sqrMagnitude <= 0.25f && Mathf.Abs(offset.y) < 1.1f)
        {
            agent.CompleteOffMeshLink();
            return Vector3.zero;
        }
        return Vector3.ClampMagnitude(direction / Time.fixedDeltaTime, agent.speed);
    }

    private void Turn(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.01f)
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(direction),
                agent.angularSpeed * Time.fixedDeltaTime));
    }

    private Vector3 Horizontal(Vector3 vector) => new Vector3(vector.x, 0f, vector.z);
}
