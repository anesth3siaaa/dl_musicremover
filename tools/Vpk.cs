using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Minimal Valve VPK (v1/v2) reader + single-archive writer.
public class VpkEntry
{
    public string Path;
    public uint Crc;
    public byte[] Preload;
    public ushort ArchiveIndex;
    public uint Offset;
    public uint Length;
}

public static class Vpk
{
    static string ReadCString(BinaryReader r)
    {
        var sb = new List<byte>();
        byte b;
        while ((b = r.ReadByte()) != 0) sb.Add(b);
        return Encoding.UTF8.GetString(sb.ToArray());
    }

    public static List<VpkEntry> List(string dirPath, out uint headerSize, out uint treeSize)
    {
        var list = new List<VpkEntry>();
        using (var fs = File.OpenRead(dirPath))
        using (var r = new BinaryReader(fs))
        {
            uint sig = r.ReadUInt32();
            if (sig != 0x55aa1234) throw new Exception("Not a VPK: " + dirPath);
            uint ver = r.ReadUInt32();
            treeSize = r.ReadUInt32();
            headerSize = 12;
            if (ver == 2) { r.ReadUInt32(); r.ReadUInt32(); r.ReadUInt32(); r.ReadUInt32(); headerSize = 28; }
            while (true)
            {
                string ext = ReadCString(r);
                if (ext.Length == 0) break;
                while (true)
                {
                    string dir = ReadCString(r);
                    if (dir.Length == 0) break;
                    while (true)
                    {
                        string name = ReadCString(r);
                        if (name.Length == 0) break;
                        var e = new VpkEntry();
                        e.Crc = r.ReadUInt32();
                        ushort pre = r.ReadUInt16();
                        e.ArchiveIndex = r.ReadUInt16();
                        e.Offset = r.ReadUInt32();
                        e.Length = r.ReadUInt32();
                        r.ReadUInt16(); // 0xffff
                        e.Preload = r.ReadBytes(pre);
                        string d = dir == " " ? "" : dir + "/";
                        string n = name == " " ? "" : name;
                        e.Path = d + n + (ext == " " ? "" : "." + ext);
                        list.Add(e);
                    }
                }
            }
        }
        return list;
    }

    public static byte[] Read(string dirPath, VpkEntry e, uint headerSize, uint treeSize)
    {
        var ms = new MemoryStream();
        ms.Write(e.Preload, 0, e.Preload.Length);
        if (e.Length > 0)
        {
            string file; long off;
            if (e.ArchiveIndex == 0x7fff) { file = dirPath; off = headerSize + treeSize + e.Offset; }
            else { file = dirPath.Replace("_dir.vpk", "_" + e.ArchiveIndex.ToString("000") + ".vpk"); off = e.Offset; }
            using (var fs = File.OpenRead(file))
            {
                fs.Seek(off, SeekOrigin.Begin);
                var buf = new byte[e.Length];
                int got = 0;
                while (got < buf.Length) { int n = fs.Read(buf, got, buf.Length - got); if (n <= 0) break; got += n; }
                ms.Write(buf, 0, got);
            }
        }
        return ms.ToArray();
    }

    static uint[] crcTable;
    public static uint Crc32(byte[] data)
    {
        if (crcTable == null)
        {
            crcTable = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                crcTable[i] = c;
            }
        }
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data) crc = crcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFFFFFF;
    }

    // Writes a single-file VPK v2 (all data embedded in the _dir.vpk).
    public static void Write(string outPath, Dictionary<string, byte[]> files)
    {
        // group: ext -> dir -> list of (name, data)
        var tree = new SortedDictionary<string, SortedDictionary<string, List<KeyValuePair<string, byte[]>>>>(StringComparer.Ordinal);
        foreach (var kv in files)
        {
            string p = kv.Key.Replace('\\', '/').ToLowerInvariant();
            int slash = p.LastIndexOf('/');
            string dir = slash >= 0 ? p.Substring(0, slash) : " ";
            string file = slash >= 0 ? p.Substring(slash + 1) : p;
            int dot = file.LastIndexOf('.');
            string ext = dot >= 0 ? file.Substring(dot + 1) : " ";
            string name = dot >= 0 ? file.Substring(0, dot) : file;
            if (!tree.ContainsKey(ext)) tree[ext] = new SortedDictionary<string, List<KeyValuePair<string, byte[]>>>(StringComparer.Ordinal);
            if (!tree[ext].ContainsKey(dir)) tree[ext][dir] = new List<KeyValuePair<string, byte[]>>();
            tree[ext][dir].Add(new KeyValuePair<string, byte[]>(name, kv.Value));
        }

        var treeMs = new MemoryStream();
        var tw = new BinaryWriter(treeMs);
        var dataMs = new MemoryStream();
        Action<string> cstr = s => { var b = Encoding.UTF8.GetBytes(s); tw.Write(b); tw.Write((byte)0); };
        foreach (var ext in tree)
        {
            cstr(ext.Key);
            foreach (var dir in ext.Value)
            {
                cstr(dir.Key);
                foreach (var f in dir.Value)
                {
                    cstr(f.Key);
                    tw.Write(Crc32(f.Value));
                    tw.Write((ushort)0);          // preload
                    tw.Write((ushort)0x7fff);     // in _dir file
                    tw.Write((uint)dataMs.Position);
                    tw.Write((uint)f.Value.Length);
                    tw.Write((ushort)0xffff);
                    dataMs.Write(f.Value, 0, f.Value.Length);
                }
                tw.Write((byte)0);
            }
            tw.Write((byte)0);
        }
        tw.Write((byte)0);
        tw.Flush();

        using (var fs = File.Create(outPath))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((uint)0x55aa1234);
            w.Write((uint)2);
            w.Write((uint)treeMs.Length);
            w.Write((uint)dataMs.Length);
            w.Write((uint)0); w.Write((uint)0); w.Write((uint)0);
            treeMs.WriteTo(fs);
            dataMs.WriteTo(fs);
        }
    }
}
