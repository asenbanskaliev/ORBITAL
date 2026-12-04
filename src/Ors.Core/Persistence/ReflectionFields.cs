namespace Ors.Core.Persistence;

using Ors.Core.Parts;

internal static class ReflectionFields
{
    // Starting with one stock passive fixture. No UI can assign flags. Models
    // outside this explicitly guarded cohort are not allowed to carry even
    // future-looking values that the current build cannot faithfully preserve.
    private static bool Supports(string partId) => partId == "strut_1x4";

    internal static bool TryEncode(PartInstance part, out int? value)
    {
        int encoded = (int)part.Reflection;
        value = encoded == 0 ? null : encoded;
        return encoded == 0 || (encoded is >= 1 and <= 3 && Supports(part.Definition.Id));
    }

    internal static bool TryDecode(int? field, int version, int optIn, string partId, out VisualReflection reflection)
    {
        reflection = VisualReflection.None;
        if (field is null) return true;
        if (version != optIn || field is < 1 or > 3 || !Supports(partId)) return false;
        reflection = (VisualReflection)field.Value;
        return true;
    }
}
