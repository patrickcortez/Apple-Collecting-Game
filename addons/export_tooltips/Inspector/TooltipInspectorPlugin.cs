#nullable enable
#if TOOLS
using ExportTooltips.Core;
using Godot;

namespace ExportTooltips.Inspector;

/// <summary>
/// <see cref="EditorInspectorPlugin"/> hook that detects when Godot finishes building the Inspector
/// for any C# script <see cref="GodotObject"/> (both <c>[Tool]</c> and non-<c>[Tool]</c>, root nodes
/// and nested Resources) and schedules a single debounced deferred pass to inject resolved tooltips.
/// </summary>
[Tool]
public partial class TooltipInspectorPlugin : EditorInspectorPlugin
{
    private InspectorTooltipPatcher? _patcher;
    private ScriptTypeResolver? _scriptTypeResolver;
    private TooltipOptions? _options;
    private bool _patchScheduled;
    private bool _isCleanedUp;

    /// <summary>
    /// Parameterless constructor required by Godot's C# binding layer.
    /// </summary>
    public TooltipInspectorPlugin()
    {
    }

    public void Initialize(
        InspectorTooltipPatcher patcher,
        ScriptTypeResolver scriptTypeResolver,
        TooltipOptions options)
    {
        _patcher = patcher;
        _scriptTypeResolver = scriptTypeResolver;
        _options = options;
        _isCleanedUp = false;
        _patchScheduled = false;
    }

    public void Cleanup()
    {
        _isCleanedUp = true;
        _patchScheduled = false;
        _patcher = null;
        _scriptTypeResolver = null;
        _options = null;
    }

    public override bool _CanHandle(GodotObject @object)
    {
        if (_isCleanedUp || _scriptTypeResolver == null || @object == null || !GodotObject.IsInstanceValid(@object))
        {
            return false;
        }

        return _scriptTypeResolver.ResolveType(@object) != null;
    }

    public override void _ParseEnd(GodotObject @object)
    {
        ScheduleInspectorPatch();
    }

    /// <summary>
    /// Schedules a debounced deferred scan of the active <see cref="EditorInspector"/> using
    /// Godot's native <see cref="GodotObject.CallDeferred(StringName, Variant[])"/> dispatch
    /// (avoiding <c>ManagedCallable</c> delegate handles that break across C# assembly reloads).
    /// </summary>
    public void ScheduleInspectorPatch()
    {
        if (_isCleanedUp || _patchScheduled || _patcher == null)
        {
            return;
        }

        _patchScheduled = true;
        CallDeferred(MethodName.RunDeferredPatch);
    }

    private void RunDeferredPatch()
    {
        _patchScheduled = false;
        if (_isCleanedUp || _patcher == null)
        {
            return;
        }

        EditorInspector? inspector = EditorInterface.Singleton?.GetInspector();
        int patchedCount = _patcher.PatchInspector(inspector);

        if (_options?.EnableDebugLogging == true && patchedCount > 0)
        {
            GD.Print($"[ExportTooltips] Patched {patchedCount} inspector property tooltip(s).");
        }
    }
}
#endif
