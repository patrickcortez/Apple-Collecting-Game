#nullable enable
#if TOOLS
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ExportTooltips.Core;

/// <summary>
/// Resolves and caches Inspector tooltip text for C# script types by inspecting both
/// <see cref="ExportTooltipAttribute"/> and <see cref="XmlDocProvider"/> across the inheritance hierarchy.
/// </summary>
public sealed class TooltipResolver
{
    private const BindingFlags MemberFlags =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private readonly XmlDocProvider _xmlDocProvider;
    private readonly TooltipOptions _options;
    private readonly Dictionary<Type, Dictionary<string, string>> _typeCache = new();

    public TooltipResolver(XmlDocProvider xmlDocProvider, TooltipOptions options)
    {
        _xmlDocProvider = xmlDocProvider ?? throw new ArgumentNullException(nameof(xmlDocProvider));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Clears cached per-type tooltip dictionaries. Call when options change or before assembly reload.
    /// </summary>
    public void ClearCache()
    {
        _typeCache.Clear();
    }

    /// <summary>
    /// Resolves the tooltip text for a member named <paramref name="propertyName"/> on <paramref name="targetType"/>.
    /// Returns <see langword="null"/> if no tooltip is defined.
    /// </summary>
    public string? ResolveTooltip(Type targetType, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        if (string.IsNullOrEmpty(propertyName))
        {
            return null;
        }

        if (IsGodotEngineType(targetType))
        {
            return null;
        }

        Dictionary<string, string> memberMap = GetOrBuildTypeMap(targetType);
        return memberMap.TryGetValue(propertyName, out string? tooltip) ? tooltip : null;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="type"/> belongs to the core Godot engine assemblies
    /// rather than user C# script assemblies.
    /// </summary>
    public static bool IsGodotEngineType(Type type)
    {
        if (type == typeof(object))
        {
            return true;
        }

        string? assemblyName = type.Assembly.GetName().Name;
        return string.Equals(assemblyName, "GodotSharp", StringComparison.Ordinal) ||
               string.Equals(assemblyName, "GodotSharpEditor", StringComparison.Ordinal) ||
               string.Equals(type.FullName, "Godot.GodotObject", StringComparison.Ordinal);
    }

    private Dictionary<string, string> GetOrBuildTypeMap(Type targetType)
    {
        if (_typeCache.TryGetValue(targetType, out Dictionary<string, string>? cached))
        {
            return cached;
        }

        var map = new Dictionary<string, string>(StringComparer.Ordinal);

        // Walk derived -> base up to (but excluding) GodotSharp base classes.
        // Keeping the first resolved tooltip per member name allows derived classes
        // to override base tooltips while inheriting tooltips when not overridden.
        for (Type? current = targetType; current != null && !IsGodotEngineType(current); current = current.BaseType)
        {
            foreach (PropertyInfo property in current.GetProperties(MemberFlags))
            {
                if (property.GetIndexParameters().Length > 0 || map.ContainsKey(property.Name))
                {
                    continue;
                }

                string? tooltip = ResolveMemberTooltip(property);
                if (!string.IsNullOrWhiteSpace(tooltip))
                {
                    map[property.Name] = tooltip;
                }
            }

            foreach (FieldInfo field in current.GetFields(MemberFlags))
            {
                if (field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false) ||
                    map.ContainsKey(field.Name))
                {
                    continue;
                }

                string? tooltip = ResolveMemberTooltip(field);
                if (!string.IsNullOrWhiteSpace(tooltip))
                {
                    map[field.Name] = tooltip;
                }
            }
        }

        _typeCache[targetType] = map;
        return map;
    }

    private string? ResolveMemberTooltip(MemberInfo member)
    {
        return _options.SourcePriority switch
        {
            TooltipSourcePriority.AttributeThenXml =>
                GetAttributeTooltip(member) ?? GetXmlTooltip(member),
            TooltipSourcePriority.XmlThenAttribute =>
                GetXmlTooltip(member) ?? GetAttributeTooltip(member),
            TooltipSourcePriority.AttributeOnly =>
                GetAttributeTooltip(member),
            TooltipSourcePriority.XmlOnly =>
                GetXmlTooltip(member),
            _ =>
                GetAttributeTooltip(member) ?? GetXmlTooltip(member),
        };
    }

    private static string? GetAttributeTooltip(MemberInfo member)
    {
        ExportTooltipAttribute? attribute = member.GetCustomAttribute<ExportTooltipAttribute>(inherit: false);
        if (attribute == null || string.IsNullOrWhiteSpace(attribute.Text))
        {
            return null;
        }

        return attribute.Text.Trim();
    }

    private string? GetXmlTooltip(MemberInfo member)
    {
        string? xmlTooltip = _xmlDocProvider.GetTooltip(member, _options.IncludeXmlRemarks);
        return string.IsNullOrWhiteSpace(xmlTooltip) ? null : xmlTooltip;
    }
}
#endif
