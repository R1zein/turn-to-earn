using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zenject;

// Models of one tool, from the starting tier to the best.
[Serializable]
public class ToolModels
{
    public GameObject[] tiers;
}

// The tool in hand: the number keys pick a slot, 1 is the first; a key past the last
// one does nothing. A slot shows the model of the tier the player has (Equipment).
public class ToolsSwap : MonoBehaviour
{
    [Tooltip("In the order of ToolKind: sword, pickaxe, axe, hammer")]
    [SerializeField] private ToolModels[] slots;
    private int toolIndex;
    private Camera worldCamera;
    private Camera toolCamera;
    private bool showTools = true;

    public void ShowTools(bool visible)
    {
        showTools = visible;
        if (toolCamera != null)
            toolCamera.enabled = visible;
    }

    [Inject] private InputService input;
    [Inject] private Equipment equipment;

    public event Action OnToolChanged;

    public int ToolIndex => toolIndex;

    private void Start()
    {
        worldCamera = GetComponent<Camera>();
        int viewmodelLayer = LayerMask.NameToLayer("Viewmodel");
        CreateToolCamera(1 << viewmodelLayer);
        foreach (ToolModels slot in slots)
        {
            foreach (GameObject tool in slot.tiers)
            {
                foreach (Renderer part in tool.GetComponentsInChildren<Renderer>(true))
                {
                    part.gameObject.layer = viewmodelLayer;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            PutAway(slot);
        }
        Equip();
    }

    private void CreateToolCamera(int toolLayerMask)
    {
        var cameraObject = new GameObject("Viewmodel Camera");
        cameraObject.transform.SetParent(transform, false);
        toolCamera = cameraObject.AddComponent<Camera>();
        toolCamera.CopyFrom(worldCamera);
        // CopyFrom can inherit the main menu's fixed view of the core.
        // The viewmodel must always follow the player camera's transform.
        toolCamera.ResetWorldToCameraMatrix();
        toolCamera.enabled = showTools;
        toolCamera.cullingMask = toolLayerMask;
        toolCamera.nearClipPlane = 0.02f;
        toolCamera.farClipPlane = 10f;

        UniversalAdditionalCameraData overlay = toolCamera.GetUniversalAdditionalCameraData();
        overlay.renderType = CameraRenderType.Overlay;
        worldCamera.cullingMask &= ~toolLayerMask;
        worldCamera.GetUniversalAdditionalCameraData().cameraStack.Add(toolCamera);
    }

    private void OnEnable()
    {
        input.OnToolSlot += Select;
        equipment.OnChanged += OnTierChanged;
    }

    private void OnDisable()
    {
        input.OnToolSlot -= Select;
        equipment.OnChanged -= OnTierChanged;
    }

    public void Select(int slot)
    {
        if (slot < 0 || slot >= slots.Length || toolIndex == slot)
            return;

        PutAway(slots[toolIndex]);
        toolIndex = slot;
        Equip();
        OnToolChanged?.Invoke();
    }

    // A better one was crafted: the model in hand is replaced at once.
    private void OnTierChanged(ToolKind kind)
    {
        if ((int)kind != toolIndex)
            return;

        PutAway(slots[toolIndex]);
        Equip();
    }

    private static void PutAway(ToolModels slot)
    {
        foreach (GameObject tool in slot.tiers)
            tool.SetActive(false);
    }

    private void Equip()
    {
        GameObject tool = slots[toolIndex].tiers[equipment.Level((ToolKind)toolIndex)];
        tool.SetActive(true);
        if (tool.TryGetComponent(out Animator animator))
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    private void OnDestroy()
    {
        if (toolCamera != null && worldCamera != null)
            worldCamera.GetUniversalAdditionalCameraData().cameraStack.Remove(toolCamera);
    }
}
