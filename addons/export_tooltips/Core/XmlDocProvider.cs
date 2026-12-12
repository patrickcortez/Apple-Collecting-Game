#nullable enable
#if TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml.Linq;

namespace ExportTooltips.Core;

/// <summary>
/// Loads and caches C# compiler-generated XML documentation files (<c>&lt;AssemblyName&gt;.xml</c>)
/// and converts <c>&lt;summary&gt;</c> / <c>&lt;remarks&gt;</c> tags into Godot Inspector-friendly text.
/// </summary>
public sealed class XmlDocProvider
{
    private readonly record struct XmlMemberDoc(string? Summary, string? Remarks);

    private sealed class CachedXmlDocument
    {
        public DateTime LastWriteTimeUtc { get; init; }
        public Dictionary<string, XmlMemberDoc> Members { get; init; } = new(StringComparer.Ordinal);
        public bool IsInMemory { get; init; }
    }

    private readonly Dictionary<string, CachedXmlDocument> _cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Clears all cached XML documentation entries.
    /// </summary>
    public void Clear()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Registers an XML documentation string directly for an assembly (primarily useful for testing
    /// or custom documentation loaders).
    /// </summary>
    public void RegisterXmlForAssembly(Assembly assembly, string xmlContent)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(xmlContent);

        string key = GetAssemblyCacheKey(assembly);
        Dictionary<string, XmlMemberDoc> members = ParseXmlContent(xmlContent);
        _cache[key] = new CachedXmlDocument
        {
            LastWriteTimeUtc = DateTime.MaxValue,
            Members = members,
            IsInMemory = true,
        };
    }

    /// <summary>
    /// Looks up the formatted XML documentation tooltip for the given field or property.
    /// Returns <see langword="null"/> if no documentation exists or no XML file is available.
    /// </summary>
    public string? GetTooltip(MemberInfo member, bool includeRemarks = true)
    {
        ArgumentNullException.ThrowIfNull(member);

        Type? declaringType = member.DeclaringType;
        if (declaringType == null)
        {
            return null;
        }

        string? memberId = BuildMemberId(member);
        if (memberId == null)
        {
            return null;
        }

        CachedXmlDocument? doc = GetOrLoadDocument(declaringType.Assembly);
        if (doc == null || !doc.Members.TryGetValue(memberId, out XmlMemberDoc entry))
        {
            return null;
        }

        bool hasSummary = !string.IsNullOrWhiteSpace(entry.Summary);
        bool hasRemarks = includeRemarks && !string.IsNullOrWhiteSpace(entry.Remarks);

        if (hasSummary && hasRemarks)
        {
            return $"{entry.Summary}\n\n{entry.Remarks}";
        }

        if (hasSummary)
        {
            return entry.Summary;
        }

        if (hasRemarks)
        {
            return entry.Remarks;
        }

        return null;
    }

    /// <summary>
    /// Builds the standard C# XML documentation member ID (e.g. <c>P:Namespace.Type.Prop</c> or <c>F:Namespace.Type._field</c>).
    /// </summary>
    public static string? BuildMemberId(MemberInfo member)
    {
        string? prefix = member switch
        {
            PropertyInfo => "P",
            FieldInfo => "F",
            _ => null,
        };

        if (prefix == null || member.DeclaringType == null)
        {
            return null;
        }

        string typeName = FormatTypeName(member.DeclaringType);
        return $"{prefix}:{typeName}.{member.Name}";
    }

    /// <summary>
    /// Formats a CLR <see cref="Type"/> into its XML documentation type identifier
    /// (nested types use <c>.</c> instead of <c>+</c>, and generic definitions retain backtick arity).
    /// </summary>
    public static string FormatTypeName(Type type)
    {
        Type targetType = type.IsGenericType ? type.GetGenericTypeDefinition() : type;

        if (!targetType.IsNested)
        {
            return string.IsNullOrEmpty(targetType.Namespace)
                ? targetType.Name
                : $"{targetType.Namespace}.{targetType.Name}";
        }

        var parts = new Stack<string>();
        Type? current = targetType;
        string? rootNamespace = null;

        while (current != null)
        {
            parts.Push(current.Name);
            if (!current.IsNested)
            {
                rootNamespace = current.Namespace;
            }
            current = current.DeclaringType;
        }

        string joined = string.Join('.', parts);
        return string.IsNullOrEmpty(rootNamespace) ? joined : $"{rootNamespace}.{joined}";
    }

    /// <summary>
    /// Parses a C# XML documentation string into member ID → formatted summary/remarks entries.
    /// </summary>
    private static Dictionary<string, XmlMemberDoc> ParseXmlContent(string xmlContent)
    {
        var result = new Dictionary<string, XmlMemberDoc>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return result;
        }

        try
        {
            XDocument document = XDocument.Parse(xmlContent, LoadOptions.PreserveWhitespace);
            XElement? membersElement = document.Root?.Element("members");
            if (membersElement == null)
            {
                return result;
            }

            foreach (XElement memberElement in membersElement.Elements("member"))
            {
                string? name = memberElement.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                // Only cache property and field documentation entries.
                if (!name.StartsWith("P:", StringComparison.Ordinal) &&
                    !name.StartsWith("F:", StringComparison.Ordinal))
                {
                    continue;
                }

                string? summary = FormatElement(memberElement.Element("summary"));
                string? remarks = FormatElement(memberElement.Element("remarks"));

                if (!string.IsNullOrWhiteSpace(summary) || !string.IsNullOrWhiteSpace(remarks))
                {
                    result[name] = new XmlMemberDoc(summary, remarks);
                }
            }
        }
        catch (Exception)
        {
            // Gracefully ignore malformed XML documentation files so the editor never breaks.
        }

        return result;
    }

    private CachedXmlDocument? GetOrLoadDocument(Assembly assembly)
    {
        string key = GetAssemblyCacheKey(assembly);
        if (_cache.TryGetValue(key, out CachedXmlDocument? cached) && cached.IsInMemory)
        {
            return cached;
        }

        string? xmlPath = ResolveXmlFilePath(assembly);
        if (string.IsNullOrEmpty(xmlPath) || !File.Exists(xmlPath))
        {
            // Cache an empty document sentinel keyed by assembly to avoid repeated disk probes
            // until the assembly reloads or Clear() is called.
            if (cached != null)
            {
                return cached;
            }

            var empty = new CachedXmlDocument { LastWriteTimeUtc = DateTime.MinValue };
            _cache[key] = empty;
            return empty;
        }

        DateTime writeTime = File.GetLastWriteTimeUtc(xmlPath);
        if (cached != null && cached.LastWriteTimeUtc == writeTime)
        {
            return cached;
        }

        try
        {
            string xmlContent = File.ReadAllText(xmlPath, Encoding.UTF8);
            var loaded = new CachedXmlDocument
            {
                LastWriteTimeUtc = writeTime,
                Members = ParseXmlContent(xmlContent),
            };
            _cache[key] = loaded;
            return loaded;
        }
        catch (IOException)
        {
            return cached;
        }
        catch (UnauthorizedAccessException)
        {
            return cached;
        }
    }

    private static string GetAssemblyCacheKey(Assembly assembly)
    {
        return !string.IsNullOrEmpty(assembly.Location)
            ? assembly.Location
            : assembly.FullName ?? assembly.GetName().Name ?? string.Empty;
    }

    private static string? ResolveXmlFilePath(Assembly assembly)
    {
        if (string.IsNullOrEmpty(assembly.Location))
        {
            return null;
        }

        return Path.ChangeExtension(assembly.Location, ".xml");
    }

    private static string? FormatElement(XElement? element)
    {
        if (element == null)
        {
            return null;
        }

        var builder = new StringBuilder();
        AppendNodes(element.Nodes(), builder);
        string normalized = NormalizeWhitespace(builder.ToString());
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static void AppendNodes(IEnumerable<XNode> nodes, StringBuilder builder)
    {
        foreach (XNode node in nodes)
        {
            switch (node)
            {
                case XText textNode:
                    builder.Append(textNode.Value);
                    break;

                case XElement child:
                    AppendElement(child, builder);
                    break;
            }
        }
    }

    private static void AppendElement(XElement element, StringBuilder builder)
    {
        string tag = element.Name.LocalName.ToLowerInvariant();
        switch (tag)
        {
            case "para":
                builder.Append("\n\n");
                AppendNodes(element.Nodes(), builder);
                builder.Append("\n\n");
                break;

            case "br":
                builder.Append('\n');
                break;

            case "c":
                builder.Append("[code]");
                AppendNodes(element.Nodes(), builder);
                builder.Append("[/code]");
                break;

            case "code":
                builder.Append("\n[code]");
                AppendNodes(element.Nodes(), builder);
                builder.Append("[/code]\n");
                break;

            case "b":
            case "strong":
                builder.Append("[b]");
                AppendNodes(element.Nodes(), builder);
                builder.Append("[/b]");
                break;

            case "i":
            case "em":
                builder.Append("[i]");
                AppendNodes(element.Nodes(), builder);
                builder.Append("[/i]");
                break;

            case "see":
            case "seealso":
            {
                string inner = element.Value.Trim();
                if (!string.IsNullOrEmpty(inner))
                {
                    builder.Append("[code]").Append(inner).Append("[/code]");
                }
                else
                {
                    string? cref = element.Attribute("cref")?.Value;
                    string? langword = element.Attribute("langword")?.Value;
                    string? href = element.Attribute("href")?.Value;

                    if (!string.IsNullOrWhiteSpace(cref))
                    {
                        builder.Append("[code]").Append(FormatCref(cref)).Append("[/code]");
                    }
                    else if (!string.IsNullOrWhiteSpace(langword))
                    {
                        builder.Append("[code]").Append(langword).Append("[/code]");
                    }
                    else if (!string.IsNullOrWhiteSpace(href))
                    {
                        builder.Append(href);
                    }
                }
                break;
            }

            case "paramref":
            case "typeparamref":
            {
                string? name = element.Attribute("name")?.Value;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    builder.Append("[code]").Append(name).Append("[/code]");
                }
                break;
            }

            case "list":
                builder.Append('\n');
                foreach (XElement item in element.Elements("item"))
                {
                    builder.Append("- ");
                    XElement? term = item.Element("term");
                    XElement? desc = item.Element("description");
                    if (term != null)
                    {
                        builder.Append("[b]");
                        AppendNodes(term.Nodes(), builder);
                        builder.Append("[/b]");
                        if (desc != null)
                        {
                            builder.Append(": ");
                        }
                    }

                    if (desc != null)
                    {
                        AppendNodes(desc.Nodes(), builder);
                    }
                    else if (term == null)
                    {
                        AppendNodes(item.Nodes(), builder);
                    }

                    builder.Append('\n');
                }
                break;

            default:
                AppendNodes(element.Nodes(), builder);
                break;
        }
    }

    internal static string FormatCref(string cref)
    {
        string trimmed = cref.Trim();
        bool isMethod = trimmed.StartsWith("M:", StringComparison.Ordinal);

        if (trimmed.Length > 2 && trimmed[1] == ':')
        {
            trimmed = trimmed[2..];
        }

        int parenIndex = trimmed.IndexOf('(');
        if (parenIndex >= 0)
        {
            trimmed = trimmed[..parenIndex];
        }

        int lastDot = trimmed.LastIndexOf('.');
        string shortName = lastDot >= 0 && lastDot < trimmed.Length - 1
            ? trimmed[(lastDot + 1)..]
            : trimmed;

        int tickIndex = shortName.IndexOf('`');
        if (tickIndex > 0)
        {
            shortName = shortName[..tickIndex];
        }

        return isMethod ? $"{shortName}()" : shortName;
    }

    internal static string NormalizeWhitespace(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        string unified = raw.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] lines = unified.Split('\n');

        var resultLines = new List<string>(lines.Length);
        int consecutiveBlankLines = 0;

        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                if (resultLines.Count > 0 && consecutiveBlankLines == 0)
                {
                    resultLines.Add(string.Empty);
                    consecutiveBlankLines++;
                }
            }
            else
            {
                resultLines.Add(trimmed);
                consecutiveBlankLines = 0;
            }
        }

        while (resultLines.Count > 0 && resultLines[^1].Length == 0)
        {
            resultLines.RemoveAt(resultLines.Count - 1);
        }

        return string.Join('\n', resultLines);
    }
}
#endif
