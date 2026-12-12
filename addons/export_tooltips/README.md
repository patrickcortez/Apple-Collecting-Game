# Export Tooltips (Godot 4 C#)

Non-destructive Godot 4 (.NET) editor plugin that displays developer-authored tooltips on `[Export]` fields and properties in the Godot Inspector, supporting both `[ExportTooltip("...")]` attributes and C# XML documentation comments (`/// <summary>`).

## Features

- **`[ExportTooltip("...")]` attribute**: Works immediately with zero `.csproj` changes and compiles safely in release/exported builds (no `#if TOOLS` needed in game scripts).
- **C# XML documentation comments**: Automatically reads `<summary>` and `<remarks>` from `<AssemblyName>.xml` when `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is enabled, converting `<c>`, `<see>`, `<para>`, and `<list>` tags to Godot BBCode.
- **Non-destructive Inspector patching**: Preserves every built-in and custom `EditorProperty` control (ranges, enums, colors, arrays, `[ExportGroup]`, `[ExportSubgroup]`) and renders inside Godot's native `EditorHelpBit` tooltip card.
- **Full C# coverage**: Supports public and private `[Export]` fields and properties, inherited base-class members, and nested `Resource` sub-inspectors.
- **Live Project Settings & hot-reload safe**: Configurable priority/merge settings under **Project Settings → Export Tooltips**, with clean cache and tooltip restoration on disable or C# rebuild.

## Installation

1. Copy `addons/export_tooltips/` into your Godot 4 C# project's `addons/` folder.
2. *(Optional, for `/// <summary>` support)* Enable XML documentation generation in your `.csproj`:

```xml
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <NoWarn>$(NoWarn);1591</NoWarn>
</PropertyGroup>
```

3. Build the C# project in Godot (**MSBuild** / **Build** button).
4. Enable **Export Tooltips** under **Project → Project Settings → Plugins**.

## Usage

```csharp
using ExportTooltips;
using Godot;

public partial class Player : CharacterBody3D
{
    [Export(PropertyHint.Range, "1,30,0.5")]
    [ExportTooltip("Horizontal run speed in [b]meters per second[/b].")]
    public float MoveSpeed { get; set; } = 8.0f;

    /// <summary>
    /// Gravity multiplier applied while falling.
    /// </summary>
    /// <remarks>
    /// Values above <c>1.0</c> create snappier jump arcs.
    /// </remarks>
    [Export]
    private float _fallGravityScale = 1.5f;
}
```

## Project Settings

Configure behavior live under **Project → Project Settings → Export Tooltips → General**:

| Setting | Default | Description |
| :--- | :--- | :--- |
| `export_tooltips/general/source_priority` | `Attribute Then XML` | Choose between `Attribute Then XML`, `XML Then Attribute`, `Attribute Only`, or `XML Only`. |
| `export_tooltips/general/merge_mode` | `Replace` | Choose `Replace`, `Append`, or `Preserve Existing` when an existing property description is present. |
| `export_tooltips/general/include_xml_remarks` | `true` | Append `<remarks>` below `<summary>` when reading XML documentation comments. |
| `export_tooltips/general/debug_logging` | `false` | Print patched property counts to the Godot Output panel. |

## Verification

- **Unit tests** (requires .NET 8 SDK):
  ```bash
  dotnet test tests/ExportTooltips.Tests/ExportTooltips.Tests.csproj
  ```
- **Godot Editor showcase**: Open `project.godot` in Godot 4.3+ (.NET), build the C# solution, open `examples/tooltip_showcase.tscn`, select `TooltipShowcaseNode`, and hover over properties on both the node and its expanded `StatsConfig` resource.

## Troubleshooting

- **Plugin doesn't appear or fails to enable**: Ensure you built the C# project at least once in Godot before toggling the plugin on.
- **XML `/// <summary>` tooltips don't show**: Verify `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is in your `.csproj`, rebuild the project, and verify that `<AssemblyName>.xml` exists alongside the compiled `.dll` in `.godot/mono/temp/bin/Debug/`.
- **XML comment ignored by C# compiler**: Place `/// <summary>` *above* all `[Export]` / `[ExportGroup]` attributes on the member.
