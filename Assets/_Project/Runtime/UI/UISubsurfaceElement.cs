using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Feeds the "Hivewreck/UI Subsurface" shader. Writes the element's size and animated
/// state weights (hover, press, selected, disabled) into the UI vertex stream, so every
/// button can share one material and still batch.
///
/// Vertex layout (read by the shader). The Unity 2020.1 canvas keeps only the first two
/// components of every UV channel, so every slot is a pair:
///   uv0.xy = (x 0..1, y 0..1) across the quad, halo margin included
///   uv1.xy = (width, height)
///   uv2.xy = (hover, press)
///   uv3.xy = (selected, disabled)
/// Corner radius and halo margin live on the material (_CornerRadius, _HaloPx).
///
/// State animation uses unscaled time, because the pause menu sets Time.timeScale to 0.
/// Vertices are only rebuilt while a weight is still moving.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Graphic))]
public class UISubsurfaceElement : BaseMeshEffect,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    private const AdditionalCanvasShaderChannels RequiredChannels =
        AdditionalCanvasShaderChannels.TexCoord1 |
        AdditionalCanvasShaderChannels.TexCoord2 |
        AdditionalCanvasShaderChannels.TexCoord3;

    private const float SettleEpsilon = 0.001f;
    private static readonly int HaloProperty = Shader.PropertyToID("_HaloPx");

    [Header("State response")]
    [Tooltip("Hover weight while selected by keyboard or gamepad without the pointer over it.")]
    [Range(0f, 1f)] public float focusGlow = 0.5f;
    [Tooltip("How fast hover and disabled weights move toward their target, in 1/seconds.")]
    [Min(0.1f)] public float hoverSpeed = 10f;
    [Tooltip("How fast press and selected weights move toward their target, in 1/seconds.")]
    [Min(0.1f)] public float pressSpeed = 22f;
    [Tooltip("How long a keyboard/gamepad Submit shows the pressed state, in seconds.")]
    [Min(0f)] public float submitPulse = 0.12f;

    [Tooltip("Optional. Found on this object if left empty. Panels without one never disable.")]
    public Selectable selectable;

    [Header("Label")]
    [Tooltip("Optional text or icon on top. Faded while disabled so the state reads at a glance.")]
    public Graphic label;
    [Tooltip("Label opacity while disabled. 0.85 keeps about 3:1 contrast on the disabled body.")]
    [Range(0f, 1f)] public float disabledLabelAlpha = 0.85f;

    private bool pointerInside;
    private bool pointerDown;
    private float submitTimer;

    private float lastHalo = -1f;

    private float hover;
    private float press;
    private float selected;
    private float disabled;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (selectable == null)
        {
            selectable = GetComponent<Selectable>();
        }
        SnapToTargets();
        EnsureCanvasChannels();
        SetGraphicDirty();
    }

    protected override void OnCanvasHierarchyChanged()
    {
        base.OnCanvasHierarchyChanged();
        EnsureCanvasChannels();
    }

    protected override void OnDisable()
    {
        pointerInside = false;
        pointerDown = false;
        submitTimer = 0f;
        if (label != null)
        {
            label.canvasRenderer.SetAlpha(1f);
        }
        base.OnDisable();
    }

    public void OnPointerEnter(PointerEventData eventData) { pointerInside = true; }
    public void OnPointerExit(PointerEventData eventData) { pointerInside = false; }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            pointerDown = true;
        }
        ForwardToSelectable(eventData, ExecuteEvents.pointerDownHandler);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            pointerDown = false;
        }
        ForwardToSelectable(eventData, ExecuteEvents.pointerUpHandler);
    }

    /// <summary>
    /// On a child such as a slider handle, this component catches the pointer events first
    /// and stops them there, so pass them on to the control it belongs to.
    /// </summary>
    private void ForwardToSelectable<T>(PointerEventData eventData, ExecuteEvents.EventFunction<T> handler)
        where T : IEventSystemHandler
    {
        if (selectable != null && selectable.gameObject != gameObject)
        {
            ExecuteEvents.Execute(selectable.gameObject, eventData, handler);
        }
    }

    public void OnSubmit(BaseEventData eventData) { submitTimer = submitPulse; }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            // Edit mode: no input, so show the resting state without animating.
            if (SnapToTargets() || HaloMargin() != lastHalo)
            {
                SetGraphicDirty();
            }
            return;
        }

        if (HaloMargin() != lastHalo)
        {
            SetGraphicDirty(); // material swapped or _HaloPx edited: the quad must be rebuilt
        }

        float dt = Time.unscaledDeltaTime;
        submitTimer = Mathf.Max(0f, submitTimer - dt);

        bool changed = false;
        changed |= Approach(ref hover, HoverTarget(), hoverSpeed, dt);
        changed |= Approach(ref press, PressTarget(), pressSpeed, dt);
        changed |= Approach(ref selected, SelectedTarget(), pressSpeed, dt);
        changed |= Approach(ref disabled, DisabledTarget(), hoverSpeed, dt);

        if (changed)
        {
            SetGraphicDirty();
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        float halo = HaloMargin();
        lastHalo = halo; // recorded even with no vertices, so Update does not re-dirty every frame
        if (!IsActive() || vh.currentVertCount == 0)
        {
            return;
        }

        // Pixel-perfect canvases build vertices from the adjusted rect, so normalise against it.
        Rect rect = graphic.GetPixelAdjustedRect();
        Vector2 size = new Vector2(Mathf.Max(rect.width, 1f), Mathf.Max(rect.height, 1f));
        Vector2 margin = new Vector2(halo, halo);
        Vector2 expandedMin = rect.min - margin;
        Vector2 expandedSize = size + margin * 2f;

        Vector4 sizeSlot = new Vector4(size.x, size.y, 0f, 0f);
        Vector4 pointerSlot = new Vector4(hover, press, 0f, 0f);
        Vector4 focusSlot = new Vector4(selected, disabled, 0f, 0f);

        UIVertex vertex = new UIVertex();
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);

            Vector2 normalized = new Vector2(
                (vertex.position.x - rect.xMin) / size.x,
                (vertex.position.y - rect.yMin) / size.y);

            // Scale the quad about its centre so the halo has room outside the rect.
            // Raycasts still use the RectTransform, so the hit area does not grow.
            Vector2 expanded = expandedMin + Vector2.Scale(normalized, expandedSize);
            vertex.position = new Vector3(expanded.x, expanded.y, vertex.position.z);
            vertex.uv0 = new Vector4(normalized.x, normalized.y, 0f, 0f);
            vertex.uv1 = sizeSlot;
            vertex.uv2 = pointerSlot;
            vertex.uv3 = focusSlot;

            vh.SetUIVertex(vertex, i);
        }
    }

    /// <summary>Quad margin the hover halo glows into; must match the material's _HaloPx.</summary>
    private float HaloMargin()
    {
        Material material = graphic != null ? graphic.material : null;
        if (material == null || !material.HasProperty(HaloProperty))
        {
            return 0f;
        }
        return Mathf.Max(0f, material.GetFloat(HaloProperty));
    }

    /// <summary>Panels (no Selectable) stay at rest; only buttons react to the pointer.</summary>
    private bool ReactsToInput { get { return selectable != null; } }

    private float HoverTarget()
    {
        if (!ReactsToInput || DisabledTarget() > 0.5f)
        {
            return 0f;
        }
        if (pointerInside)
        {
            return 1f;
        }
        return SelectedTarget() * focusGlow;
    }

    private float PressTarget()
    {
        if (!ReactsToInput || DisabledTarget() > 0.5f)
        {
            return 0f;
        }
        bool held = pointerDown && pointerInside;
        return held || submitTimer > 0f ? 1f : 0f;
    }

    private float SelectedTarget()
    {
        EventSystem system = EventSystem.current;
        return system != null && system.currentSelectedGameObject == gameObject ? 1f : 0f;
    }

    private float DisabledTarget()
    {
        return selectable != null && !selectable.IsInteractable() ? 1f : 0f;
    }

    /// <summary>Sets every weight to its target. Returns true if anything changed.</summary>
    private bool SnapToTargets()
    {
        bool playing = Application.isPlaying;
        float newDisabled = DisabledTarget();
        float newSelected = playing ? SelectedTarget() : 0f;
        float newHover = playing ? HoverTarget() : 0f;
        bool changed = newDisabled != disabled || newSelected != selected || newHover != hover || press != 0f;

        disabled = newDisabled;
        selected = newSelected;
        hover = newHover;
        press = 0f;
        return changed;
    }

    /// <summary>Exponential approach toward a target. Returns true if the value moved.</summary>
    private static bool Approach(ref float value, float target, float speed, float dt)
    {
        if (value == target)
        {
            return false;
        }
        if (Mathf.Abs(value - target) < SettleEpsilon)
        {
            value = target;
            return true;
        }
        value = Mathf.Lerp(value, target, 1f - Mathf.Exp(-speed * dt));
        return true;
    }

    private void SetGraphicDirty()
    {
        if (graphic != null)
        {
            graphic.SetVerticesDirty();
        }
        if (label != null)
        {
            // Per-renderer alpha: no mesh rebuild, no material change, batching kept.
            label.canvasRenderer.SetAlpha(Mathf.Lerp(1f, disabledLabelAlpha, disabled));
        }
    }

    private void EnsureCanvasChannels()
    {
        Canvas canvas = graphic != null ? graphic.canvas : null;
        if (canvas == null)
        {
            return;
        }
        AddChannels(canvas);
        AddChannels(canvas.rootCanvas);
    }

    private static void AddChannels(Canvas canvas)
    {
        if ((canvas.additionalShaderChannels & RequiredChannels) != RequiredChannels)
        {
            canvas.additionalShaderChannels |= RequiredChannels;
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SetGraphicDirty();
    }
#endif
}
