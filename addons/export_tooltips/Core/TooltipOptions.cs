#nullable enable
#if TOOLS
namespace ExportTooltips.Core;

/// <summary>
/// Controls which documentation sources are consulted and in what order.
/// </summary>
public enum TooltipSourcePriority
{
    /// <summary>
    /// Prefer <see cref="ExportTooltipAttribute"/>; fall back to C# XML documentation comments.
    /// </summary>
    AttributeThenXml = 0,

    /// <summary>
    /// Prefer C# XML documentation comments; fall back to <see cref="ExportTooltipAttribute"/>.
    /// </summary>
    XmlThenAttribute = 1,

    /// <summary>
    /// Use only <see cref="ExportTooltipAttribute"/>.
    /// </summary>
    AttributeOnly = 2,

    /// <summary>
    /// Use only C# XML documentation comments.
    /// </summary>
    XmlOnly = 3,
}

/// <summary>
/// Controls how resolved tooltips interact with any description text already present on an Inspector property.
/// </summary>
public enum TooltipMergeMode
{
    /// <summary>
    /// Replace any existing description segment with the resolved tooltip.
    /// </summary>
    Replace = 0,

    /// <summary>
    /// Append the resolved tooltip after any existing non-empty description.
    /// </summary>
    Append = 1,

    /// <summary>
    /// Only inject the resolved tooltip when the existing description segment is empty.
    /// </summary>
    PreserveExisting = 2,
}

/// <summary>
/// Runtime configuration for the Export Tooltips plugin.
/// </summary>
public sealed class TooltipOptions
{
    public const string SettingSourcePriority = "export_tooltips/general/source_priority";
    public const string SettingMergeMode = "export_tooltips/general/merge_mode";
    public const string SettingIncludeXmlRemarks = "export_tooltips/general/include_xml_remarks";
    public const string SettingDebugLogging = "export_tooltips/general/debug_logging";

    public TooltipSourcePriority SourcePriority { get; set; } = TooltipSourcePriority.AttributeThenXml;
    public TooltipMergeMode MergeMode { get; set; } = TooltipMergeMode.Replace;
    public bool IncludeXmlRemarks { get; set; } = true;
    public bool EnableDebugLogging { get; set; } = false;
}
#endif
