#nullable enable
#if TOOLS
using System;

namespace ExportTooltips.Core;

/// <summary>
/// Merges resolved C# tooltips into Godot's <c>EditorProperty.TooltipText</c> format while preserving
/// the structured <c>property|Class|Prop|Description</c> (or <c>property::Class::Prop::Description</c>)
/// header used by Godot's <c>EditorHelpBit</c> tooltip card.
/// </summary>
public static class TooltipTextFormatter
{
    private const string PipePrefix = "property|";
    private const string ColonPrefix = "property::";

    /// <summary>
    /// Produces the final tooltip string to assign to <c>EditorProperty.TooltipText</c>.
    /// </summary>
    public static string MergeTooltip(string? existingTooltip, string resolvedTooltip, TooltipMergeMode mergeMode)
    {
        if (string.IsNullOrWhiteSpace(resolvedTooltip))
        {
            return existingTooltip ?? string.Empty;
        }

        string existing = existingTooltip ?? string.Empty;
        string cleanResolved = resolvedTooltip.Trim();

        if (existing.StartsWith(PipePrefix, StringComparison.Ordinal))
        {
            return MergeStructured(existing, cleanResolved, "|", mergeMode);
        }

        if (existing.StartsWith(ColonPrefix, StringComparison.Ordinal))
        {
            return MergeStructured(existing, cleanResolved, "::", mergeMode);
        }

        return MergeDescription(existing, cleanResolved, mergeMode);
    }

    private static string MergeStructured(
        string existing,
        string resolvedTooltip,
        string delimiter,
        TooltipMergeMode mergeMode)
    {
        string[] parts = existing.Split(delimiter, 4, StringSplitOptions.None);
        if (parts.Length < 3)
        {
            return MergeDescription(existing, resolvedTooltip, mergeMode);
        }

        string header = $"{parts[0]}{delimiter}{parts[1]}{delimiter}{parts[2]}{delimiter}";
        string existingDescription = parts.Length == 4 ? parts[3] : string.Empty;
        string mergedDescription = MergeDescription(existingDescription, resolvedTooltip, mergeMode);
        return header + mergedDescription;
    }

    private static string MergeDescription(string existingDescription, string resolvedTooltip, TooltipMergeMode mergeMode)
    {
        string trimmedExisting = existingDescription.Trim();

        return mergeMode switch
        {
            TooltipMergeMode.Replace => resolvedTooltip,
            TooltipMergeMode.PreserveExisting =>
                string.IsNullOrEmpty(trimmedExisting) ? resolvedTooltip : existingDescription,
            TooltipMergeMode.Append =>
                string.IsNullOrEmpty(trimmedExisting)
                    ? resolvedTooltip
                    : trimmedExisting.Contains(resolvedTooltip, StringComparison.Ordinal)
                        ? existingDescription
                        : $"{trimmedExisting}\n\n{resolvedTooltip}",
            _ => resolvedTooltip,
        };
    }
}
#endif
