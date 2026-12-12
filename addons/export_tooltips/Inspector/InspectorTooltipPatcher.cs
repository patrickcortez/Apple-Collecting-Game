#nullable enable
#if TOOLS
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ExportTooltips.Core;
using Godot;

namespace ExportTooltips.Inspector;

/// <summary>
/// Traverses Godot's <see cref="EditorInspector"/> control tree and non-destructively injects
/// resolved C# tooltips onto <see cref="EditorProperty"/> nodes (including non-<c>[Tool]</c> scripts
/// and nested Resource sub-inspectors), with an <c>EditorHelpBit</c> fallback for Godot 4.3+ tooltips
/// that still render <c>"No description available."</c> from empty C# <c>DocData</c>.
/// </summary>
public sealed class InspectorTooltipPatcher
{
    private static readonly StringName OriginalTooltipMetaKey = new("_export_tooltips_original");
    private static readonly StringName ResolvedTooltipMetaKey = new("_export_tooltips_resolved");
    private static readonly Regex BbcodeTagRegex = new(@"\[/?[a-zA-Z0-9_=\-#""' ]+\]", RegexOptions.Compiled);

    private readonly TooltipResolver _resolver;
    private readonly ScriptTypeResolver _scriptTypeResolver;
    private readonly TooltipOptions _options;

    public InspectorTooltipPatcher(
        TooltipResolver resolver,
        ScriptTypeResolver scriptTypeResolver,
        TooltipOptions options)
    {
        _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        _scriptTypeResolver = scriptTypeResolver ?? throw new ArgumentNullException(nameof(scriptTypeResolver));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Walks the given <paramref name="inspector"/> tree iteratively and updates tooltips for all
    /// matching C# <see cref="EditorProperty"/> controls. Returns the number of properties updated.
    /// </summary>
    public int PatchInspector(EditorInspector? inspector)
    {
        if (inspector == null || !GodotObject.IsInstanceValid(inspector))
        {
            return 0;
        }

        int patchedCount = 0;
        var stack = new Stack<Node>();
        stack.Push(inspector);

        while (stack.Count > 0)
        {
            Node current = stack.Pop();
            if (!GodotObject.IsInstanceValid(current))
            {
                continue;
            }

            if (current is EditorProperty editorProperty && TryPatchProperty(editorProperty))
            {
                patchedCount++;
            }

            // Always descend into children — EditorPropertyResource / array editors host nested
            // EditorInspector sub-trees inside EditorProperty controls.
            int childCount = current.GetChildCount();
            for (int i = 0; i < childCount; i++)
            {
                stack.Push(current.GetChild(i));
            }
        }

        return patchedCount;
    }

    /// <summary>
    /// Locates the <see cref="EditorProperty"/> currently under the mouse cursor, using both
    /// viewport hover tracking and a global-rect hit-test fallback (which continues working even
    /// if a tooltip popup overlaps the cursor).
    /// </summary>
    public EditorProperty? FindHoveredEditorProperty(EditorInspector? inspector)
    {
        // 1. Fast path: ask the Inspector's viewport (supports undocked/floating inspectors) then main editor viewport.
        Control? hovered = inspector != null && GodotObject.IsInstanceValid(inspector)
            ? inspector.GetViewport()?.GuiGetHoveredControl()
            : null;

        hovered ??= EditorInterface.Singleton?.GetBaseControl()?.GetViewport()?.GuiGetHoveredControl();

        for (Node? current = hovered; current != null && GodotObject.IsInstanceValid(current); current = current.GetParent())
        {
            if (current is EditorProperty editorProperty)
            {
                return editorProperty;
            }
        }

        // 2. Fallback: hit-test visible EditorProperty nodes under the Inspector by global mouse rect.
        // Pick the deepest matching EditorProperty so nested Resource sub-inspector rows win over their parent row.
        if (inspector == null || !GodotObject.IsInstanceValid(inspector))
        {
            return null;
        }

        EditorProperty? deepestMatch = null;
        int deepestDepth = -1;
        var stack = new Stack<(Node Node, int Depth)>();
        stack.Push((inspector, 0));

        while (stack.Count > 0)
        {
            (Node current, int depth) = stack.Pop();
            if (!GodotObject.IsInstanceValid(current))
            {
                continue;
            }

            if (current is EditorProperty ep && ep.IsVisibleInTree())
            {
                Vector2 mousePos = ep.GetGlobalMousePosition();
                if (ep.GetGlobalRect().HasPoint(mousePos) && depth >= deepestDepth)
                {
                    deepestMatch = ep;
                    deepestDepth = depth;
                }
            }

            int childCount = current.GetChildCount();
            for (int i = 0; i < childCount; i++)
            {
                stack.Push((current.GetChild(i), depth + 1));
            }
        }

        return deepestMatch;
    }

    /// <summary>
    /// Fallback for Godot 4.3+ where <c>EditorHelpBit::parse_symbol("property|...")</c> queries
    /// engine <c>DocData</c> (which has no C# descriptions) and renders <c>"No description available."</c>
    /// even after <c>EditorProperty.TooltipText</c> is patched. Replaces that placeholder text inside
    /// the spawned <c>EditorHelpBit</c> popup using the hovered <see cref="EditorProperty"/>'s resolved tooltip.
    /// </summary>
    public bool TryPatchHelpBit(Node? helpBitNode, EditorInspector? inspector, EditorProperty? capturedProperty = null)
    {
        if (helpBitNode == null || !GodotObject.IsInstanceValid(helpBitNode))
        {
            return false;
        }

        EditorProperty? hoveredProperty = capturedProperty != null && GodotObject.IsInstanceValid(capturedProperty)
            ? capturedProperty
            : FindHoveredEditorProperty(inspector);

        if (hoveredProperty == null || !GodotObject.IsInstanceValid(hoveredProperty))
        {
            return false;
        }

        // Ensure the hovered property has been resolved and patched even if it was just constructed.
        if (!hoveredProperty.HasMeta(ResolvedTooltipMetaKey))
        {
            TryPatchProperty(hoveredProperty);
        }

        if (!hoveredProperty.HasMeta(ResolvedTooltipMetaKey))
        {
            return false;
        }

        string resolvedTooltip = hoveredProperty.GetMeta(ResolvedTooltipMetaKey).AsString();
        if (string.IsNullOrWhiteSpace(resolvedTooltip))
        {
            return false;
        }

        string plainPreview = StripBbcode(resolvedTooltip).Trim();
        List<RichTextLabel> labels = FindRichTextLabels(helpBitNode);
        if (labels.Count == 0)
        {
            return false;
        }

        // If Godot already rendered our tooltip natively via the TooltipText description segment, do nothing.
        foreach (RichTextLabel label in labels)
        {
            string parsed = label.GetParsedText();
            if (!string.IsNullOrEmpty(plainPreview) &&
                parsed.Contains(plainPreview, StringComparison.Ordinal))
            {
                return false;
            }
        }

        bool patched = false;
        foreach (RichTextLabel label in labels)
        {
            string parsed = label.GetParsedText();
            int missingIdx = parsed.IndexOf("No description available", StringComparison.OrdinalIgnoreCase);
            if (missingIdx < 0)
            {
                continue;
            }

            string prefix = parsed[..missingIdx].TrimEnd();
            label.Clear();
            label.BbcodeEnabled = true;

            if (!string.IsNullOrEmpty(prefix))
            {
                label.AppendText(prefix);
                label.AppendText("\n\n");
            }

            label.AppendText(resolvedTooltip);
            patched = true;
            break;
        }

        // If Godot 4.3+ rendered a separate title + content RichTextLabel where the content label had
        // other fallback/base text and MergeMode is Replace/Append, patch the content label directly.
        if (!patched && labels.Count >= 2 && _options.MergeMode != TooltipMergeMode.PreserveExisting)
        {
            RichTextLabel contentLabel = labels[labels.Count - 1];
            string existingParsed = contentLabel.GetParsedText().Trim();
            contentLabel.Clear();
            contentLabel.BbcodeEnabled = true;

            if (_options.MergeMode == TooltipMergeMode.Append && !string.IsNullOrEmpty(existingParsed))
            {
                contentLabel.AppendText(existingParsed);
                contentLabel.AppendText("\n\n");
            }

            contentLabel.AppendText(resolvedTooltip);
            patched = true;
        }

        if (patched)
        {
            for (Node? ancestor = helpBitNode; ancestor != null && GodotObject.IsInstanceValid(ancestor); ancestor = ancestor.GetParent())
            {
                if (ancestor is Control control)
                {
                    control.ResetSize();
                }
                else if (ancestor is Window window)
                {
                    window.ResetSize();
                    break;
                }
            }
        }

        return patched;
    }

    /// <summary>
    /// Restores the original Godot-generated <c>TooltipText</c> on all patched <see cref="EditorProperty"/>
    /// controls under <paramref name="inspector"/> (used when disabling or unloading the plugin).
    /// </summary>
    public void RestoreInspector(EditorInspector? inspector)
    {
        if (inspector == null || !GodotObject.IsInstanceValid(inspector))
        {
            return;
        }

        var stack = new Stack<Node>();
        stack.Push(inspector);

        while (stack.Count > 0)
        {
            Node current = stack.Pop();
            if (!GodotObject.IsInstanceValid(current))
            {
                continue;
            }

            if (current is EditorProperty editorProperty)
            {
                if (editorProperty.HasMeta(OriginalTooltipMetaKey))
                {
                    string original = editorProperty.GetMeta(OriginalTooltipMetaKey).AsString();
                    editorProperty.TooltipText = original;
                    editorProperty.RemoveMeta(OriginalTooltipMetaKey);
                }

                if (editorProperty.HasMeta(ResolvedTooltipMetaKey))
                {
                    editorProperty.RemoveMeta(ResolvedTooltipMetaKey);
                }
            }

            int childCount = current.GetChildCount();
            for (int i = 0; i < childCount; i++)
            {
                stack.Push(current.GetChild(i));
            }
        }
    }

    private bool TryPatchProperty(EditorProperty editorProperty)
    {
        GodotObject? editedObject = editorProperty.GetEditedObject();
        Type? targetType = _scriptTypeResolver.ResolveType(editedObject);
        if (targetType == null)
        {
            return false;
        }

        string propertyName = editorProperty.GetEditedProperty().ToString();
        if (string.IsNullOrEmpty(propertyName))
        {
            return false;
        }

        string? resolvedTooltip = _resolver.ResolveTooltip(targetType, propertyName);
        if (string.IsNullOrWhiteSpace(resolvedTooltip))
        {
            if (editorProperty.HasMeta(OriginalTooltipMetaKey))
            {
                string original = editorProperty.GetMeta(OriginalTooltipMetaKey).AsString();
                if (!string.Equals(editorProperty.TooltipText, original, StringComparison.Ordinal))
                {
                    editorProperty.TooltipText = original;
                }
                editorProperty.RemoveMeta(OriginalTooltipMetaKey);
            }

            if (editorProperty.HasMeta(ResolvedTooltipMetaKey))
            {
                editorProperty.RemoveMeta(ResolvedTooltipMetaKey);
            }

            return false;
        }

        string originalTooltip;
        if (editorProperty.HasMeta(OriginalTooltipMetaKey))
        {
            originalTooltip = editorProperty.GetMeta(OriginalTooltipMetaKey).AsString();
        }
        else
        {
            originalTooltip = editorProperty.TooltipText ?? string.Empty;
            editorProperty.SetMeta(OriginalTooltipMetaKey, originalTooltip);
        }

        editorProperty.SetMeta(ResolvedTooltipMetaKey, resolvedTooltip);

        string mergedTooltip = TooltipTextFormatter.MergeTooltip(
            originalTooltip,
            resolvedTooltip,
            _options.MergeMode);

        if (string.Equals(editorProperty.TooltipText, mergedTooltip, StringComparison.Ordinal))
        {
            return false;
        }

        editorProperty.TooltipText = mergedTooltip;
        return true;
    }

    private static List<RichTextLabel> FindRichTextLabels(Node root)
    {
        var results = new List<RichTextLabel>();
        var stack = new Stack<Node>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            Node current = stack.Pop();
            if (!GodotObject.IsInstanceValid(current))
            {
                continue;
            }

            if (current is RichTextLabel label)
            {
                results.Add(label);
            }

            int childCount = current.GetChildCount();
            for (int i = childCount - 1; i >= 0; i--)
            {
                stack.Push(current.GetChild(i));
            }
        }

        return results;
    }

    private static string StripBbcode(string input)
    {
        return BbcodeTagRegex.Replace(input, string.Empty);
    }
}
#endif
