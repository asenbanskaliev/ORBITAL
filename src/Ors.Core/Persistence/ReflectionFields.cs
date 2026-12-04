namespace Ors.Core.Persistence;

using Ors.Core.Parts;

internal static class ReflectionFields
{
    internal static bool TryEncode(PartInstance part, out int? value)
    {
        int encoded = (int)part.Reflection;
        value = encoded == 0 ? null : encoded;
        return encoded == 0 || (encoded is >= 1 and <= 3 && part.SupportsVisualReflection);
    }

    internal static bool TryDecode(int? field, int version, int optIn, string partId, out VisualReflection reflection)
    {
        reflection = VisualReflection.None;
        if (field is null) return true;
        if (version != optIn || field is < 1 or > 3 || !PartInstance.SupportsVisualReflectionOf(partId)) return false;
        reflection = (VisualReflection)field.Value;
        return true;
    }
}
