using UnityEngine;
using Zenject;

// A wall module. Its palisade runs along the prefab's X through the pivot; the
// walkway is on the +Z side. WallCorners joins placed segments that meet at a corner,
// WallStairs those standing in one line at different heights.
public class WallSegment : MonoBehaviour
{
    // Gates keep the fixed frame on a child, separate from both animated doors.
    [SerializeField] private MeshFilter frame;
    public MeshFilter Frame => frame != null ? frame : GetComponent<MeshFilter>();
    public bool IsGate => frame != null;
    public float HalfLength => IsGate ? 3f : 2f * transform.localScale.x;

    [Inject] private WallCorners corners;
    [Inject] private WallStairs stairs;
    [Inject] private WallMeshCuts cuts;

    public Vector3 Along => transform.right;

    public GridFootprint Cells => GetComponent<GridBuilding>().Footprint;

    private bool isJoined;

    public void Join()
    {
        isJoined = true;
        corners.Add(this);
        stairs.Add(this);
    }

    private void OnDisable()
    {
        if (!isJoined)
            return;

        isJoined = false;
        corners.Remove(this);
        stairs.Remove(this);
        cuts.Forget(this);
    }
}
