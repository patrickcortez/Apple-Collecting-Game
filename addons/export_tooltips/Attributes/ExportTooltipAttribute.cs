#nullable enable
using System;

namespace ExportTooltips;

/// <summary>
/// Attaches an Inspector tooltip description to a Godot <c>[Export]</c> field or property.
/// Supports plain text and Godot BBCode (for example, <c>[b]</c>, <c>[i]</c>, <c>[code]</c>).
/// </summary>
/// <remarks>
/// This attribute intentionally compiles outside <c>#if TOOLS</c> so game scripts can annotate
/// exported members cleanly in both editor and release builds without conditional compilation directives.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
public sealed class ExportTooltipAttribute : Attribute
{
    /// <summary>
    /// Gets the tooltip description displayed in the Godot Inspector.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="ExportTooltipAttribute"/> with the specified tooltip text.
    /// </summary>
    /// <param name="text">The tooltip text to display when hovering over the property in the Inspector.</param>
    public ExportTooltipAttribute(string text)
    {
        Text = text ?? string.Empty;
    }
}
