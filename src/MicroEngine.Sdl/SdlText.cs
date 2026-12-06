using System.Runtime.InteropServices;
using System.Text;
using static MicroEngine.Native.SDL3.SDL;

namespace MicroEngine.Sdl;

/// <summary>
/// Text between the engine and SDL's C strings, with .NET's own forms (ADR 0083): SDL's bindings take and return
/// UTF-8 pointers, and these are the conversions this assembly repeats.
/// </summary>
internal static unsafe class SdlText
{
    /// <summary><paramref name="text"/> as a NUL-terminated UTF-8 string; null (a null pointer under <c>fixed</c>) for null.</summary>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(text))]
    public static byte[]? Utf8(string? text) => text is null ? null : Encoding.UTF8.GetBytes(text + "\0");

    /// <summary>A C string SDL owns, copied (null for a null pointer). Strings SDL hands over are freed by the caller.</summary>
    public static string? Of(byte* text) => Marshal.PtrToStringUTF8((nint)text);

    /// <summary>The message of SDL's last error on this thread.</summary>
    public static string Error() => Of(SDL_GetError()) ?? "";

    /// <summary>Sets SDL hint <paramref name="name"/> (one of the generated <c>SDL_HINT_*</c> names) to <paramref name="value"/>.</summary>
    public static bool SetHint(ReadOnlySpan<byte> name, string value)
    {
        fixed (byte* n = name)
        fixed (byte* v = Utf8(value)) return SDL_SetHint(n, v);
    }

    /// <summary>Clears hint <paramref name="name"/> back to its default.</summary>
    public static bool ResetHint(ReadOnlySpan<byte> name)
    {
        fixed (byte* n = name) return SDL_ResetHint(n);
    }
}
