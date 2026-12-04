namespace Ors.Core.Parts;

/// <summary>Reserved local axes for a future passive cosmetic mark. Not a mechanical transform.</summary>
[Flags]
internal enum VisualReflection
{
    None = 0,
    Horizontal = 1,
    Vertical = 2,
}
