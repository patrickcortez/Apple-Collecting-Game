#nullable enable
#if TOOLS
using ExportTooltips.Core;
using ExportTooltips.Inspector;
using Godot;
using Godot.Collections;

namespace ExportTooltips;

/// <summary>
/// Main <see cref="EditorPlugin"/> entry point for the Export Tooltips plugin.
/// Uses native <see cref="Callable"/> method connections and <see cref="ISerializationListener"/>
/// so C# assembly reloads (Build / Run / Stop Debugging) never leave stale <c>ManagedCallable</c>
/// delegates or null runtime fields behind.
/// </summary>
[Tool]
public partial class ExportTooltipsPlugin : EditorPlugin, ISerializationListener
{
    private static readonly StringName SettingsChangedSignal = new("settings_changed");

    private readonly TooltipOptions _options = new();
    private XmlDocProvider? _xmlDocProvider;
    private TooltipResolver? _resolver;
    private ScriptTypeResolver? _scriptTypeResolver;
    private InspectorTooltipPatcher? _patcher;
    private TooltipInspectorPlugin? _inspectorPlugin;
    private EditorInspector? _connectedInspector;
    private SceneTree? _connectedTree;
    private GodotObject? _projectSettingsSingleton;
    private Node? _pendingHelpBit;
    private EditorProperty? _pendingHoveredProperty;
    private bool _isInitialized;

    public override void _EnterTree()
    {
        InitializePlugin();
    }

    public override void _ExitTree()
    {
        TeardownPlugin(restoreTooltips: true);
    }

    /// <summary>
    /// Called by Godot immediately before unloading the C# assembly on Build or Run.
    /// Disconnects all signals and tears down non-serializable runtime objects cleanly.
    /// </summary>
    public void OnBeforeSerialize()
    {
        TeardownPlugin(restoreTooltips: false);
    }

    /// <summary>
    /// Called by Godot immediately after reloading the C# assembly.
    /// Re-initializes the plugin so tooltips keep working seamlessly after builds and debugging sessions.
    /// </summary>
    public void OnAfterDeserialize()
    {
        CallDeferred(MethodName.ReinitializeAfterReload);
    }

    private void ReinitializeAfterReload()
    {
        if (IsInsideTree() && !_isInitialized)
        {
            InitializePlugin();
        }
    }

    private void InitializePlugin()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        RegisterProjectSettings();
        SyncOptionsFromProjectSettings();

        _xmlDocProvider = new XmlDocProvider();
        _resolver = new TooltipResolver(_xmlDocProvider, _options);
        _scriptTypeResolver = new ScriptTypeResolver();
        _patcher = new InspectorTooltipPatcher(_resolver, _scriptTypeResolver, _options);

        _inspectorPlugin = new TooltipInspectorPlugin();
        _inspectorPlugin.Initialize(_patcher, _scriptTypeResolver, _options);
        AddInspectorPlugin(_inspectorPlugin);

        // Connect using native (target, MethodName) Callables instead of C# += events so no
        // ManagedCallable delegate handles are held across C# assembly reloads.
        _projectSettingsSingleton = Engine.GetSingleton("ProjectSettings");
        if (_projectSettingsSingleton != null && GodotObject.IsInstanceValid(_projectSettingsSingleton))
        {
            var settingsCallable = new Callable(this, MethodName.OnProjectSettingsChanged);
            if (!_projectSettingsSingleton.IsConnected(SettingsChangedSignal, settingsCallable))
            {
                _projectSettingsSingleton.Connect(SettingsChangedSignal, settingsCallable);
            }
        }

        _connectedInspector = EditorInterface.Singleton?.GetInspector();
        if (_connectedInspector != null && GodotObject.IsInstanceValid(_connectedInspector))
        {
            var editedCallable = new Callable(this, MethodName.OnInspectorEditedObjectChanged);
            if (!_connectedInspector.IsConnected(EditorInspector.SignalName.EditedObjectChanged, editedCallable))
            {
                _connectedInspector.Connect(EditorInspector.SignalName.EditedObjectChanged, editedCallable);
            }
        }

        _connectedTree = GetTree();
        if (_connectedTree != null && GodotObject.IsInstanceValid(_connectedTree))
        {
            var nodeAddedCallable = new Callable(this, MethodName.OnSceneTreeNodeAdded);
            if (!_connectedTree.IsConnected(SceneTree.SignalName.NodeAdded, nodeAddedCallable))
            {
                _connectedTree.Connect(SceneTree.SignalName.NodeAdded, nodeAddedCallable);
            }
        }

        // Patch any object already selected in the Inspector when the plugin activates or reloads.
        _inspectorPlugin.ScheduleInspectorPatch();
    }

    private void TeardownPlugin(bool restoreTooltips)
    {
        _isInitialized = false;
        _pendingHelpBit = null;
        _pendingHoveredProperty = null;

        if (_projectSettingsSingleton != null && GodotObject.IsInstanceValid(_projectSettingsSingleton))
        {
            var settingsCallable = new Callable(this, MethodName.OnProjectSettingsChanged);
            if (_projectSettingsSingleton.IsConnected(SettingsChangedSignal, settingsCallable))
            {
                _projectSettingsSingleton.Disconnect(SettingsChangedSignal, settingsCallable);
            }
        }
        _projectSettingsSingleton = null;

        if (_connectedInspector != null && GodotObject.IsInstanceValid(_connectedInspector))
        {
            var editedCallable = new Callable(this, MethodName.OnInspectorEditedObjectChanged);
            if (_connectedInspector.IsConnected(EditorInspector.SignalName.EditedObjectChanged, editedCallable))
            {
                _connectedInspector.Disconnect(EditorInspector.SignalName.EditedObjectChanged, editedCallable);
            }
        }
        _connectedInspector = null;

        if (_connectedTree != null && GodotObject.IsInstanceValid(_connectedTree))
        {
            var nodeAddedCallable = new Callable(this, MethodName.OnSceneTreeNodeAdded);
            if (_connectedTree.IsConnected(SceneTree.SignalName.NodeAdded, nodeAddedCallable))
            {
                _connectedTree.Disconnect(SceneTree.SignalName.NodeAdded, nodeAddedCallable);
            }
        }
        _connectedTree = null;

        if (_inspectorPlugin != null)
        {
            RemoveInspectorPlugin(_inspectorPlugin);
            _inspectorPlugin.Cleanup();
            _inspectorPlugin = null;
        }

        if (restoreTooltips)
        {
            _patcher?.RestoreInspector(EditorInterface.Singleton?.GetInspector());
        }
        _patcher = null;

        _scriptTypeResolver?.Clear();
        _scriptTypeResolver = null;

        _resolver?.ClearCache();
        _resolver = null;

        _xmlDocProvider?.Clear();
        _xmlDocProvider = null;
    }

    private void OnInspectorEditedObjectChanged()
    {
        _inspectorPlugin?.ScheduleInspectorPatch();
    }

    private void OnSceneTreeNodeAdded(Node node)
    {
        if (!_isInitialized || _patcher == null || !GodotObject.IsInstanceValid(node))
        {
            return;
        }

        if (node.GetClass() != "EditorHelpBit")
        {
            return;
        }

        // Capture the hovered EditorProperty right now before the tooltip popup is laid out,
        // then patch the EditorHelpBit deferred once parse_symbol() has populated its RichTextLabel.
        _pendingHelpBit = node;
        _pendingHoveredProperty = _patcher.FindHoveredEditorProperty(EditorInterface.Singleton?.GetInspector());
        CallDeferred(MethodName.PatchPendingHelpBit);
    }

    private void PatchPendingHelpBit()
    {
        Node? helpBit = _pendingHelpBit;
        EditorProperty? capturedProperty = _pendingHoveredProperty;
        _pendingHelpBit = null;
        _pendingHoveredProperty = null;

        if (!_isInitialized || _patcher == null || helpBit == null || !GodotObject.IsInstanceValid(helpBit))
        {
            return;
        }

        bool patched = _patcher.TryPatchHelpBit(helpBit, EditorInterface.Singleton?.GetInspector(), capturedProperty);
        if (patched && _options.EnableDebugLogging)
        {
            GD.Print("[ExportTooltips] Applied tooltip via EditorHelpBit fallback.");
        }
    }

    private void OnProjectSettingsChanged()
    {
        if (!_isInitialized)
        {
            return;
        }

        TooltipSourcePriority prevPriority = _options.SourcePriority;
        TooltipMergeMode prevMergeMode = _options.MergeMode;
        bool prevIncludeRemarks = _options.IncludeXmlRemarks;
        bool prevDebugLogging = _options.EnableDebugLogging;

        SyncOptionsFromProjectSettings();

        bool relevantSettingChanged =
            prevPriority != _options.SourcePriority ||
            prevMergeMode != _options.MergeMode ||
            prevIncludeRemarks != _options.IncludeXmlRemarks ||
            prevDebugLogging != _options.EnableDebugLogging;

        if (!relevantSettingChanged)
        {
            return;
        }

        _resolver?.ClearCache();
        _inspectorPlugin?.ScheduleInspectorPatch();
    }

    private static void RegisterProjectSettings()
    {
        RegisterSetting(
            TooltipOptions.SettingSourcePriority,
            (int)TooltipSourcePriority.AttributeThenXml,
            Variant.Type.Int,
            PropertyHint.Enum,
            "Attribute Then XML,XML Then Attribute,Attribute Only,XML Only");

        RegisterSetting(
            TooltipOptions.SettingMergeMode,
            (int)TooltipMergeMode.Replace,
            Variant.Type.Int,
            PropertyHint.Enum,
            "Replace,Append,Preserve Existing");

        RegisterSetting(
            TooltipOptions.SettingIncludeXmlRemarks,
            true,
            Variant.Type.Bool,
            PropertyHint.None,
            string.Empty);

        RegisterSetting(
            TooltipOptions.SettingDebugLogging,
            false,
            Variant.Type.Bool,
            PropertyHint.None,
            string.Empty);
    }

    private static void RegisterSetting(
        string settingPath,
        Variant defaultValue,
        Variant.Type type,
        PropertyHint hint,
        string hintString)
    {
        if (!ProjectSettings.HasSetting(settingPath))
        {
            ProjectSettings.SetSetting(settingPath, defaultValue);
        }

        ProjectSettings.SetInitialValue(settingPath, defaultValue);
        ProjectSettings.SetAsBasic(settingPath, true);

        var propertyInfo = new Dictionary
        {
            { "name", settingPath },
            { "type", (int)type },
            { "hint", (int)hint },
            { "hint_string", hintString },
        };
        ProjectSettings.AddPropertyInfo(propertyInfo);
    }

    private void SyncOptionsFromProjectSettings()
    {
        _options.SourcePriority = (TooltipSourcePriority)GetIntSetting(
            TooltipOptions.SettingSourcePriority,
            (int)TooltipSourcePriority.AttributeThenXml);

        _options.MergeMode = (TooltipMergeMode)GetIntSetting(
            TooltipOptions.SettingMergeMode,
            (int)TooltipMergeMode.Replace);

        _options.IncludeXmlRemarks = GetBoolSetting(
            TooltipOptions.SettingIncludeXmlRemarks,
            true);

        _options.EnableDebugLogging = GetBoolSetting(
            TooltipOptions.SettingDebugLogging,
            false);
    }

    private static int GetIntSetting(string path, int fallback)
    {
        return ProjectSettings.HasSetting(path)
            ? ProjectSettings.GetSetting(path).AsInt32()
            : fallback;
    }

    private static bool GetBoolSetting(string path, bool fallback)
    {
        return ProjectSettings.HasSetting(path)
            ? ProjectSettings.GetSetting(path).AsBool()
            : fallback;
    }
}
#endif
