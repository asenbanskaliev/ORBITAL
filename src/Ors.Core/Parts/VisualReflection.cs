namespace Ors.Core.Parts;

/// <summary>Local axes of an optional passive cosmetic mark. Not a mechanical transform.</summary>
[Flags]
public enum VisualReflection
{
    None = 0,
    Horizontal = 1,
    Vertical = 2,
}
