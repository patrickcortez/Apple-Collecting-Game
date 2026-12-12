#nullable enable
#if TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ExportTooltips.Core;
using Godot;

namespace ExportTooltips.Inspector;

/// <summary>
/// Resolves the true user C# <see cref="Type"/> for any inspected <see cref="GodotObject"/>,
/// supporting both <c>[Tool]</c> scripts (whose CLR type is directly instantiated in the editor)
/// and regular non-<c>[Tool]</c> C# scripts (which Godot represents in the editor as engine
/// placeholder instances carrying a <see cref="CSharpScript"/> resource).
/// </summary>
public sealed class ScriptTypeResolver
{
    private readonly Dictionary<string, Type> _scriptPathToType = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Type?> _classNameToType = new(StringComparer.Ordinal);
    private bool _indexBuilt;

    /// <summary>
    /// Clears the cached <see cref="ScriptPathAttribute"/> index (call on plugin exit or assembly reload).
    /// </summary>
    public void Clear()
    {
        _scriptPathToType.Clear();
        _classNameToType.Clear();
        _indexBuilt = false;
    }

    /// <summary>
    /// Resolves the user C# script <see cref="Type"/> backing <paramref name="obj"/>, or returns
    /// <see langword="null"/> if <paramref name="obj"/> is a pure engine type without a C# script.
    /// </summary>
    public Type? ResolveType(GodotObject? obj)
    {
        if (obj == null || !GodotObject.IsInstanceValid(obj))
        {
            return null;
        }

        // Case 1: [Tool] C# script — Godot instantiated the actual C# CLR type.
        Type runtimeType = obj.GetType();
        if (!TooltipResolver.IsGodotEngineType(runtimeType))
        {
            return runtimeType;
        }

        // Case 2: Non-[Tool] C# script — Godot holds a placeholder engine Node/Resource with a CSharpScript attached.
        Variant scriptVariant = obj.GetScript();
        if (scriptVariant.VariantType != Variant.Type.Object || scriptVariant.Obj is not CSharpScript csScript)
        {
            return null;
        }

        string rawPath = csScript.ResourcePath;
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return null;
        }

        EnsureIndexBuilt();

        string normalizedPath = NormalizeResourcePath(rawPath);
        if (_scriptPathToType.TryGetValue(normalizedPath, out Type? matchedByPath))
        {
            return matchedByPath;
        }

        // Fallback: match by script filename when unambiguous (e.g., if path normalization differs).
        string fileNameNoExt = Path.GetFileNameWithoutExtension(normalizedPath);
        if (!string.IsNullOrEmpty(fileNameNoExt) &&
            _classNameToType.TryGetValue(fileNameNoExt, out Type? matchedByName) &&
            matchedByName != null)
        {
            return matchedByName;
        }

        return null;
    }

    private void EnsureIndexBuilt()
    {
        if (_indexBuilt)
        {
            return;
        }

        _indexBuilt = true;

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (ShouldSkipAssembly(assembly))
            {
                continue;
            }

            foreach (Type? type in GetTypesSafe(assembly))
            {
                if (type == null || type.IsInterface || type.IsGenericTypeDefinition)
                {
                    continue;
                }

                ScriptPathAttribute? scriptPathAttr = type.GetCustomAttribute<ScriptPathAttribute>(inherit: false);
                if (scriptPathAttr != null && !string.IsNullOrWhiteSpace(scriptPathAttr.Path))
                {
                    string normalized = NormalizeResourcePath(scriptPathAttr.Path);
                    _scriptPathToType[normalized] = type;
                }

                if (typeof(GodotObject).IsAssignableFrom(type) && !TooltipResolver.IsGodotEngineType(type))
                {
                    if (_classNameToType.ContainsKey(type.Name))
                    {
                        // Mark ambiguous class names as null so fallback never guesses wrong.
                        _classNameToType[type.Name] = null;
                    }
                    else
                    {
                        _classNameToType[type.Name] = type;
                    }
                }
            }
        }
    }

    private static string NormalizeResourcePath(string path)
    {
        string trimmed = path.Trim();

        if (trimmed.StartsWith("uid://", StringComparison.OrdinalIgnoreCase))
        {
            long uid = ResourceUid.TextToId(trimmed);
            if (uid != ResourceUid.InvalidId && ResourceUid.HasId(uid))
            {
                trimmed = ResourceUid.GetIdPath(uid);
            }
        }

        return trimmed.Replace('\\', '/');
    }

    private static bool ShouldSkipAssembly(Assembly assembly)
    {
        if (assembly.IsDynamic)
        {
            return true;
        }

        string? name = assembly.GetName().Name;
        if (string.IsNullOrEmpty(name))
        {
            return true;
        }

        return name.Equals("GodotSharp", StringComparison.Ordinal) ||
               name.Equals("GodotSharpEditor", StringComparison.Ordinal) ||
               name.Equals("mscorlib", StringComparison.Ordinal) ||
               name.Equals("netstandard", StringComparison.Ordinal) ||
               name.StartsWith("System", StringComparison.Ordinal) ||
               name.StartsWith("Microsoft", StringComparison.Ordinal);
    }

    private static IEnumerable<Type?> GetTypesSafe(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types;
        }
        catch (Exception)
        {
            return Array.Empty<Type>();
        }
    }
}
#endif
