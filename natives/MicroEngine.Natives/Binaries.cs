using System.Buffers.Binary;
using System.Text;

namespace MicroEngine.Natives;

/// <summary>
/// The symbols a native binary offers to its callers, read from the file itself with no platform tool, the same on
/// every machine: a Windows DLL's export table, an ELF shared object's dynamic symbols, a Mach-O image's external
/// symbols (the slice of a universal file that matches the runtime), and a static archive's symbol index.
/// </summary>
internal static class Binaries
{
    internal enum Kind { Pe, Elf, MachO, Archive }

    /// <summary>The binary's defined, visible symbols, and whether they are its interface (a shared library) or only
    /// its global symbols (a static archive, where the library's internal functions are global too).</summary>
    internal sealed record Symbols(Kind Kind, HashSet<string> Names)
    {
        public bool IsInterface => Kind != Kind.Archive;
    }

    public static Symbols Read(string file, string rid)
    {
        var bytes = File.ReadAllBytes(file);
        if (bytes.Length >= 8 && Encoding.ASCII.GetString(bytes, 0, 8) == "!<arch>\n") return new(Kind.Archive, Archive(bytes, file));
        if (bytes.Length >= 2 && bytes[0] == 'M' && bytes[1] == 'Z') return new(Kind.Pe, Pe(bytes, file));
        if (bytes.Length >= 4 && bytes[0] == 0x7F && bytes[1] == 'E' && bytes[2] == 'L' && bytes[3] == 'F') return new(Kind.Elf, Elf(bytes, file));
        if (bytes.Length >= 4)
        {
            var be = BinaryPrimitives.ReadUInt32BigEndian(bytes);
            if (be is 0xCAFEBABE or 0xCAFEBABF) return new(Kind.MachO, Fat(bytes, file, rid, wide: be == 0xCAFEBABF));
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes) is 0xFEEDFACF or 0xFEEDFACE) return new(Kind.MachO, MachO(bytes, 0, file));
        }
        throw new NativesException($"{file}: not a binary the driver reads (PE, ELF, Mach-O or a static archive).");
    }

    /// <summary>The PE export table: every exported name.</summary>
    static HashSet<string> Pe(byte[] b, string file)
    {
        var pe = I32(b, 0x3C);
        if (Encoding.ASCII.GetString(b, pe, 4) != "PE\0\0") throw new NativesException($"{file}: no PE signature.");
        var coff = pe + 4;
        var sections = U16(b, coff + 2);
        var optional = coff + 20;
        var magic = U16(b, optional);
        var directories = optional + (magic == 0x20B ? 112 : 96);
        var exportRva = I32(b, directories);
        var table = optional + U16(b, coff + 16);
        int Offset(int rva)
        {
            for (var i = 0; i < sections; i++)
            {
                var s = table + i * 40;
                var va = I32(b, s + 12);
                var size = Math.Max(I32(b, s + 8), I32(b, s + 16));
                if (rva >= va && rva < va + size) return rva - va + I32(b, s + 20);
            }
            throw new NativesException($"{file}: RVA 0x{rva:x} is in no section.");
        }
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (exportRva == 0) return names;
        var directory = Offset(exportRva);
        var count = I32(b, directory + 24);
        var array = Offset(I32(b, directory + 32));
        for (var i = 0; i < count; i++) names.Add(CString(b, Offset(I32(b, array + i * 4))));
        return names;
    }

    /// <summary>An ELF shared object's dynamic symbols that are defined, global or weak, and visible.</summary>
    static HashSet<string> Elf(byte[] b, string file)
    {
        var wide = b[4] == 2;
        if (b[5] != 1) throw new NativesException($"{file}: big-endian ELF is not read.");
        long shoff = wide ? I64(b, 0x28) : I32(b, 0x20);
        int shentsize = U16(b, wide ? 0x3A : 0x2E), shnum = U16(b, wide ? 0x3C : 0x30);
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < shnum; i++)
        {
            var sh = (int)(shoff + i * shentsize);
            if (I32(b, sh + 4) != 11) continue; // SHT_DYNSYM
            var link = I32(b, sh + (wide ? 0x28 : 0x18));
            long offset = wide ? I64(b, sh + 0x18) : I32(b, sh + 0x10), size = wide ? I64(b, sh + 0x20) : I32(b, sh + 0x14);
            long entsize = wide ? I64(b, sh + 0x38) : I32(b, sh + 0x24);
            var strSh = (int)(shoff + link * shentsize);
            long strings = wide ? I64(b, strSh + 0x18) : I32(b, strSh + 0x10);
            for (var s = offset + entsize; s < offset + size; s += entsize)
            {
                var at = (int)s;
                int name = I32(b, at), info = b[at + (wide ? 4 : 12)], other = b[at + (wide ? 5 : 13)], shndx = U16(b, at + (wide ? 6 : 14));
                int bind = info >> 4, type = info & 0xF, visibility = other & 3;
                // Undefined (0) and absolute (0xFFF1: version definitions such as LIB_1.0) symbols are not functions of the library.
                if (shndx is 0 or 0xFFF1 || bind is not (1 or 2 or 10) || visibility is 1 or 2 || type is 3 or 4) continue;
                names.Add(CString(b, (int)(strings + name)));
            }
        }
        return names;
    }

    /// <summary>The slice of a universal Mach-O file that the runtime runs.</summary>
    static HashSet<string> Fat(byte[] b, string file, string rid, bool wide)
    {
        var cpu = rid.EndsWith("-arm64", StringComparison.Ordinal) ? 0x0100000C : rid.EndsWith("-x64", StringComparison.Ordinal) ? 0x01000007 : 0;
        var count = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(4));
        for (var i = 0; i < count; i++)
        {
            var at = 8 + i * (wide ? 32 : 20);
            if (BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(at)) != cpu) continue;
            var offset = wide ? (int)BinaryPrimitives.ReadInt64BigEndian(b.AsSpan(at + 8)) : BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(at + 8));
            return MachO(b, offset, file);
        }
        throw new NativesException($"{file}: a universal binary with no slice for {rid}.");
    }

    /// <summary>A Mach-O image's external symbols defined in a section, without the C prefix '_'.</summary>
    static HashSet<string> MachO(byte[] b, int start, string file)
    {
        var wide = U32(b, start) == 0xFEEDFACF;
        var commands = I32(b, start + 16);
        var at = start + (wide ? 32 : 28);
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < commands; i++)
        {
            int cmd = I32(b, at), size = I32(b, at + 4);
            if (cmd == 2) // LC_SYMTAB
            {
                int symoff = I32(b, at + 8), nsyms = I32(b, at + 12), stroff = I32(b, at + 16);
                var entry = wide ? 16 : 12;
                for (var s = 0; s < nsyms; s++)
                {
                    var n = start + symoff + s * entry;
                    int strx = I32(b, n), type = b[n + 4];
                    if ((type & 0xE0) != 0 || (type & 0x01) == 0 || (type & 0x0E) != 0x0E) continue;
                    var name = CString(b, start + stroff + strx);
                    names.Add(name.StartsWith('_') ? name[1..] : name);
                }
            }
            at += size;
        }
        if (names.Count == 0) throw new NativesException($"{file}: a Mach-O image with no external symbols.");
        return names;
    }

    /// <summary>A static archive's symbol index: the GNU or 64-bit table that ar and llvm-ar write, or the BSD table
    /// (__.SYMDEF, __.SYMDEF_64, sorted or not) that Apple's libtool and ranlib write, whose Mach-O names lose their C
    /// prefix '_' as in <see cref="MachO"/>.</summary>
    static HashSet<string> Archive(byte[] b, string file)
    {
        var at = 8;
        while (at + 60 <= b.Length)
        {
            var name = Encoding.ASCII.GetString(b, at, 16).TrimEnd();
            var size = int.Parse(Encoding.ASCII.GetString(b, at + 48, 10).Trim());
            var data = at + 60;
            if (name.StartsWith("#1/", StringComparison.Ordinal))
            {
                // BSD long name: its length follows "#1/", the name follows the header, and the size counts both.
                var length = int.Parse(name[3..]);
                var real = CString(b, data);
                if (real.Length > length) real = real[..length];
                if (real.StartsWith("__.SYMDEF", StringComparison.Ordinal))
                    return Symdef(b, data + length, real.StartsWith("__.SYMDEF_64", StringComparison.Ordinal));
            }
            else if (name.StartsWith("__.SYMDEF", StringComparison.Ordinal))
                return Symdef(b, data, name.StartsWith("__.SYMDEF_64", StringComparison.Ordinal));
            if (name is "/" or "/SYM64/")
            {
                var wide = name == "/SYM64/";
                var count = wide ? (int)BinaryPrimitives.ReadInt64BigEndian(b.AsSpan(data)) : BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(data));
                var p = data + (wide ? 8 : 4) + count * (wide ? 8 : 4);
                var names = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < count; i++)
                {
                    var symbol = CString(b, p);
                    names.Add(symbol);
                    p += Encoding.UTF8.GetByteCount(symbol) + 1;
                }
                return names;
            }
            at = data + size + (size & 1);
        }
        throw new NativesException($"{file}: a static archive with no symbol index (run ranlib).");
    }

    /// <summary>The BSD table (little-endian, as on every Apple target): the byte size of its entries (string offset,
    /// member offset), the entries, the byte size of the strings, the strings.</summary>
    static HashSet<string> Symdef(byte[] b, int at, bool wide)
    {
        var word = wide ? 8 : 4;
        long Read(int p) => wide ? I64(b, p) : U32(b, p);
        var entries = (int)Read(at);
        var strings = at + word + entries + word;
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var e = at + word; e < at + word + entries; e += 2 * word)
        {
            var symbol = CString(b, strings + (int)Read(e));
            names.Add(symbol.StartsWith('_') ? symbol[1..] : symbol);
        }
        return names;
    }

    static int U16(byte[] b, int at) => BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(at));
    static int I32(byte[] b, int at) => BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
    static uint U32(byte[] b, int at) => BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at));
    static long I64(byte[] b, int at) => BinaryPrimitives.ReadInt64LittleEndian(b.AsSpan(at));

    static string CString(byte[] b, int at)
    {
        var end = Array.IndexOf(b, (byte)0, at);
        return Encoding.UTF8.GetString(b, at, (end < 0 ? b.Length : end) - at);
    }
}
