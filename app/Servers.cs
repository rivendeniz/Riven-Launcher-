using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;

namespace Riven;

// Minecraft servers.dat is a plain NBT compound stored per game directory.
public static class ServerList
{
    public const string LunexName = "Lunex Vanilla";
    public const string LunexAddress = "lunexvanilla.com";
    const int MaxDatBytes = 2 * 1024 * 1024;

    sealed class Tag(byte type, string name, object value)
    {
        public byte Type = type;
        public string Name = name;
        public object Value = value;
    }
    sealed class TagList(byte elementType, List<object> items)
    {
        public byte ElementType = elementType;
        public List<object> Items = items;
    }

    static string FilePath(JsonObject inst) => Path.Combine(App.InstanceDir(inst), "servers.dat");
    static Tag EmptyRoot() => new(10, "", new List<Tag> { new(9, "servers", new TagList(10, new())) });

    public static JsonObject Get(JsonObject inst)
    {
        var items = new JsonArray();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = GetRows(ReadRoot(FilePath(inst)));
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var name = GetString(row, "name"); var address = GetString(row, "ip");
            if (string.IsNullOrWhiteSpace(address) || !seen.Add(address)) continue;
            items.Add(new JsonObject { ["source_index"] = i, ["name"] = string.IsNullOrWhiteSpace(name) ? address : name, ["address"] = address,
                ["icon"] = IconOf(row), ["lunex"] = address.Equals(LunexAddress, StringComparison.OrdinalIgnoreCase) });
        }
        return new JsonObject { ["items"] = items, ["lunex_saved"] = items.Any(x => (bool?)x?["lunex"] == true), ["lunex_address"] = LunexAddress, ["lunex_name"] = LunexName };
    }
    public static int Count(JsonObject inst)
    {
        try
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var n = 0;
            foreach (var row in GetRows(ReadRoot(FilePath(inst)))) { var a = GetString(row, "ip"); if (!string.IsNullOrWhiteSpace(a) && seen.Add(a)) n++; }
            return n;
        }
        catch { return 0; }
    }

    public static JsonObject Add(JsonObject inst, string name, string address)
    {
        name = (name ?? "").Trim(); address = (address ?? "").Trim();
        if (name.Length is < 1 or > 64 || name.Any(char.IsControl)) throw new ApiError("Sunucu adı 1-64 karakter olmalı.");
        if (!IsValidAddress(address)) throw new ApiError("Sunucu adresini denetle (ör. play.example.com veya play.example.com:25565).");
        var path = FilePath(inst); var root = ReadRoot(path); var list = GetList(root);
        if (!list.Items.Select(RowOf).Where(r => r != null).Any(t => GetString(t, "ip").Equals(address, StringComparison.OrdinalIgnoreCase)))
        {
            list.Items.Add(new Tag(10, "", new List<Tag> { new(8, "name", name), new(8, "ip", address), new(1, "acceptTextures", (sbyte)1) }));
            WriteRoot(path, root);
        }
        return Get(inst);
    }

    public static JsonObject AddLunex(JsonObject inst) => Add(inst, LunexName, LunexAddress);

    public static JsonObject Delete(JsonObject inst, int index)
    {
        var path = FilePath(inst); var root = ReadRoot(path); var list = GetList(root);
        if (index < 0 || index >= list.Items.Count) throw new ApiError("Sunucu bulunamadı.", 404);
        list.Items.RemoveAt(index); WriteRoot(path, root); return Get(inst);
    }

    public static bool IsValidAddress(string address)
    {
        if (address.Length is < 1 or > 255 || address.Any(char.IsWhiteSpace)) return false;
        var m = System.Text.RegularExpressions.Regex.Match(address, @"^(?:\[([0-9A-Fa-f:.]+)\]|([A-Za-z0-9._-]+))(?::(\d{1,5}))?$");
        if (!m.Success) return false;
        return !m.Groups[3].Success || (int.TryParse(m.Groups[3].Value, out var port) && port is >= 1 and <= 65535);
    }
    static string GetString(List<Tag> tags, string name) => tags.FirstOrDefault(t => t.Name == name && t.Type == 8)?.Value as string ?? "";
    /* oyun ikonu "data:image/png;base64,..." ya da çıplak base64 olarak saklar */
    static string IconOf(List<Tag> row)
    {
        var ic = GetString(row, "icon").Trim();
        if (ic.Length == 0 || ic.Length > 150_000) return null;
        if (ic.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return ic;
        return ic.Length > 64 ? "data:image/png;base64," + ic : null;
    }
    static List<Tag> RowOf(object o) => o switch { Tag t when t.Type == 10 => (List<Tag>)t.Value, List<Tag> l => l, _ => null };
    static List<List<Tag>> GetRows(Tag root) => GetList(root).Items.Select(RowOf).Where(r => r != null).ToList();
    static TagList GetList(Tag root)
    {
        var tags = (List<Tag>)root.Value; var servers = tags.FirstOrDefault(t => t.Name == "servers");
        if (servers == null) { servers = new Tag(9, "servers", new TagList(10, new())); tags.Add(servers); }
        if (servers.Type != 9 || ((TagList)servers.Value).ElementType != 10) throw new ApiError("Minecraft sunucu listesi okunamadı.");
        return (TagList)servers.Value;
    }

    static Tag ReadRoot(string path)
    {
        if (!File.Exists(path)) return EmptyRoot();
        try
        {
            using var fs = File.OpenRead(path);
            if (fs.Length > MaxDatBytes) throw new ApiError("Minecraft sunucu listesi beklenenden büyük.");
            using var ms = new MemoryStream();
            // Accept gzip too, since older launcher builds wrote servers.dat that way.
            if (fs.Length >= 2 && fs.ReadByte() == 0x1f && fs.ReadByte() == 0x8b)
            {
                fs.Position = 0;
                using var gz = new GZipStream(fs, CompressionMode.Decompress);
                var buffer = new byte[8192]; int n;
                while ((n = gz.Read(buffer)) > 0) { if (ms.Length + n > MaxDatBytes) throw new ApiError("Minecraft sunucu listesi beklenenden büyük."); ms.Write(buffer, 0, n); }
            }
            else
            {
                fs.Position = 0;
                fs.CopyTo(ms);
            }
            ms.Position = 0; using var r = new BinaryReader(ms, Encoding.UTF8, true); var type = r.ReadByte(); if (type != 10) throw new ApiError("Minecraft sunucu listesi bozuk.");
            var root = new Tag(type, ReadString(r), ReadPayload(r, type, 0));
            if (ms.Position != ms.Length) throw new ApiError("Minecraft sunucu listesi geçersiz veri içeriyor.");
            GetList(root); return root;
        }
        catch (ApiError) { throw; }
        catch (Exception e) { throw new ApiError("Minecraft sunucu listesi okunamadı: " + e.Message); }
    }

    static object ReadPayload(BinaryReader r, byte type, int depth)
    {
        if (depth > 64) throw new ApiError("Minecraft NBT içeriği fazla derin.");
        switch (type)
        {
            case 1: return r.ReadSByte();
            case 2: return BinaryPrimitives.ReadInt16BigEndian(ReadExact(r, 2));
            case 3: return BinaryPrimitives.ReadInt32BigEndian(ReadExact(r, 4));
            case 4: return BinaryPrimitives.ReadInt64BigEndian(ReadExact(r, 8));
            case 5: return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32BigEndian(ReadExact(r, 4)));
            case 6: return BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64BigEndian(ReadExact(r, 8)));
            case 7: { int len = ReadLength(r); return ReadExact(r, len); }
            case 8: return ReadString(r);
            case 9:
            {
                byte elem = r.ReadByte(); int count = ReadLength(r); if (elem > 12) throw new ApiError("Minecraft NBT listesi geçersiz.");
                var values = new List<object>(count); for (int i = 0; i < count; i++) values.Add(ReadPayload(r, elem, depth + 1)); return new TagList(elem, values);
            }
            case 10:
            {
                var children = new List<Tag>(); byte id;
                while ((id = r.ReadByte()) != 0) { if (id > 12) throw new ApiError("Minecraft NBT etiketi geçersiz."); var name = ReadString(r); children.Add(new Tag(id, name, ReadPayload(r, id, depth + 1))); if (children.Count > 100_000) throw new ApiError("Minecraft NBT etiketi limiti aşıldı."); }
                return children;
            }
            case 11: { int len = ReadLength(r); var a = new int[len]; for (int i = 0; i < len; i++) a[i] = BinaryPrimitives.ReadInt32BigEndian(ReadExact(r, 4)); return a; }
            case 12: { int len = ReadLength(r); var a = new long[len]; for (int i = 0; i < len; i++) a[i] = BinaryPrimitives.ReadInt64BigEndian(ReadExact(r, 8)); return a; }
            default: throw new ApiError("Minecraft NBT tipi desteklenmiyor.");
        }
    }
    static void WriteRoot(string path, Tag root)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var tmp = path + ".tmp";
        try
        {
            using (var fs = File.Create(tmp)) using (var w = new BinaryWriter(fs, Encoding.UTF8, true))
            { w.Write((byte)10); WriteString(w, root.Name); WritePayload(w, 10, root.Value); }
            File.Move(tmp, path, true);
        }
        catch { try { File.Delete(tmp); } catch { } throw; }
    }
    static void WritePayload(BinaryWriter w, byte type, object value)
    {
        switch (type)
        {
            case 1: w.Write(unchecked((byte)(sbyte)value)); break;
            case 2: WriteBE(w, (short)value); break;
            case 3: WriteBE(w, (int)value); break;
            case 4: WriteBE(w, (long)value); break;
            case 5: WriteBE(w, BitConverter.SingleToInt32Bits((float)value)); break;
            case 6: WriteBE(w, BitConverter.DoubleToInt64Bits((double)value)); break;
            case 7: { var a = (byte[])value; WriteBE(w, a.Length); w.Write(a); break; }
            case 8: WriteString(w, (string)value); break;
            case 9: { var a = (TagList)value; w.Write(a.ElementType); WriteBE(w, a.Items.Count); foreach (var x in a.Items) WritePayload(w, a.ElementType, x); break; }
            case 10: foreach (var t in (List<Tag>)value) { w.Write(t.Type); WriteString(w, t.Name); WritePayload(w, t.Type, t.Value); } w.Write((byte)0); break;
            case 11: { var a = (int[])value; WriteBE(w, a.Length); foreach (var x in a) WriteBE(w, x); break; }
            case 12: { var a = (long[])value; WriteBE(w, a.Length); foreach (var x in a) WriteBE(w, x); break; }
        }
    }
    static int ReadLength(BinaryReader r)
    { int n = BinaryPrimitives.ReadInt32BigEndian(ReadExact(r, 4)); if (n < 0 || n > 1_000_000) throw new ApiError("Minecraft NBT uzunluğu geçersiz."); return n; }
    static byte[] ReadExact(BinaryReader r, int n) { var a = r.ReadBytes(n); if (a.Length != n) throw new EndOfStreamException(); return a; }
    static string ReadString(BinaryReader r) { int n = BinaryPrimitives.ReadUInt16BigEndian(ReadExact(r, 2)); return Encoding.UTF8.GetString(ReadExact(r, n)); }
    static void WriteString(BinaryWriter w, string s) { var a = Encoding.UTF8.GetBytes(s ?? ""); if (a.Length > ushort.MaxValue) throw new ApiError("Minecraft NBT metni çok uzun."); WriteBE(w, (ushort)a.Length); w.Write(a); }
    static void WriteBE(BinaryWriter w, short n) { Span<byte> b = stackalloc byte[2]; BinaryPrimitives.WriteInt16BigEndian(b, n); w.Write(b); }
    static void WriteBE(BinaryWriter w, ushort n) { Span<byte> b = stackalloc byte[2]; BinaryPrimitives.WriteUInt16BigEndian(b, n); w.Write(b); }
    static void WriteBE(BinaryWriter w, int n) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(b, n); w.Write(b); }
    static void WriteBE(BinaryWriter w, long n) { Span<byte> b = stackalloc byte[8]; BinaryPrimitives.WriteInt64BigEndian(b, n); w.Write(b); }
}
