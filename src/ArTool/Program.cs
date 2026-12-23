using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

class Ar
{
    public byte[] D; public int Pos;
    public Ar(byte[] d) { D = d; }
    public uint U32() { var v = BitConverter.ToUInt32(D, Pos); Pos += 4; return v; }
    public int I32() { var v = BitConverter.ToInt32(D, Pos); Pos += 4; return v; }
    public ulong U64() { var v = BitConverter.ToUInt64(D, Pos); Pos += 8; return v; }
    public string FString()
    {
        int len = I32();
        if (len == 0) return "";
        if (len > 0) { var s = Encoding.UTF8.GetString(D, Pos, len - 1); Pos += len; return s; }
        var c = -len; var t = Encoding.Unicode.GetString(D, Pos, (c - 1) * 2); Pos += c * 2; return t;
    }
    public (int idx, int num) FNameRaw()
    {
        uint idx = U32(); int num = 0;
        if ((idx & 0x80000000u) != 0) { idx -= 0x80000000u; num = I32(); }
        return ((int)idx, num);
    }
}

class Asset
{
    public (int idx, int num) pkgPath, clsPkg, clsName, pkgName, assetName;
    public int tagBegin, tagCount, flags;
    public bool numberlessKeys;
    public byte[] Raw = Array.Empty<byte>();
    public byte[] AfterTag = Array.Empty<byte>();
    public int ChunkCount;
}

class Registry
{
    public int Version, FilterEditorOnly;
    public byte[] Guid = new byte[16];
    public List<string> Names = new();
    public List<ulong> Hashes = new();
    public List<byte[]> NameRaw = new();
    public List<bool> NameWide = new();
    public ulong HashVer;

    public int[] Nums = new int[11];
    public byte[] TextsRaw = Array.Empty<byte>();
    public byte[] NumNamesRaw = Array.Empty<byte>();
    public byte[] NamePairsRaw = Array.Empty<byte>();
    public byte[] NumExpPathsRaw = Array.Empty<byte>();
    public byte[] ExpPathsRaw = Array.Empty<byte>();
    public byte[] WideOffsetsRaw = Array.Empty<byte>();
    public byte[] AnsiRaw = Array.Empty<byte>();
    public byte[] WideRaw = Array.Empty<byte>();
    public byte[] NumPairsRaw = Array.Empty<byte>();
    public byte[] PairsRaw = Array.Empty<byte>();
    public List<uint> AnsiOffsets = new();
    public List<(uint key, uint val)> NumberlessPairs = new();
    public List<Asset> Assets = new();
    public byte[] Tail = Array.Empty<byte>();
    public int AddedPairs;
    public int ExtraField;

    public static Registry Parse(string path)
    {
        var r = new Registry();
        var ar = new Ar(File.ReadAllBytes(path));
        r.Guid = ar.D[0..16];
        ar.Pos = 16;
        r.Version = ar.I32(); r.FilterEditorOnly = ar.I32();
        int num = ar.I32(); ar.I32(); r.HashVer = ar.U64();
        for (int i = 0; i < num; i++) r.Hashes.Add(ar.U64());
        var lens = new int[num]; var wide = new bool[num];
        for (int i = 0; i < num; i++)
        {
            byte b0 = ar.D[ar.Pos], b1 = ar.D[ar.Pos + 1]; ar.Pos += 2;
            lens[i] = ((b0 & 0x7F) << 8) | b1; wide[i] = (b0 & 0x80) != 0;
        }
        for (int i = 0; i < num; i++)
        {
            int n = wide[i] ? lens[i] * 2 : lens[i];
            r.NameRaw.Add(ar.D[ar.Pos..(ar.Pos + n)]);
            r.NameWide.Add(wide[i]);
            r.Names.Add(wide[i] ? Encoding.Unicode.GetString(ar.D, ar.Pos, n) : Encoding.UTF8.GetString(ar.D, ar.Pos, n));
            ar.Pos += n;
        }

        uint magic = ar.U32();
        if (magic != 0x12345679u) throw new Exception($"store magic 0x{magic:X}");
        for (int i = 0; i < 11; i++) r.Nums[i] = ar.I32();
        r.ExtraField = ar.I32();

        int s = ar.Pos; for (int i = 0; i < r.Nums[4]; i++) ar.FString(); r.TextsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; ar.Pos += r.Nums[0] * 4; r.NumNamesRaw = ar.D[s..ar.Pos];
        s = ar.Pos; for (int i = 0; i < r.Nums[1]; i++) ar.FNameRaw(); r.NamePairsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; ar.Pos += r.Nums[2] * 16; r.NumExpPathsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; for (int i = 0; i < r.Nums[3]; i++) { ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); } r.ExpPathsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; for (int i = 0; i < r.Nums[5]; i++) r.AnsiOffsets.Add(ar.U32());
        s = ar.Pos; ar.Pos += r.Nums[6] * 4; r.WideOffsetsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; ar.Pos += r.Nums[7]; r.AnsiRaw = ar.D[s..ar.Pos];
        s = ar.Pos; ar.Pos += r.Nums[8] * 2; r.WideRaw = ar.D[s..ar.Pos];
        s = ar.Pos; for (int i = 0; i < r.Nums[9]; i++) { var k = ar.U32(); var v = ar.U32(); r.NumberlessPairs.Add((k, v)); } r.NumPairsRaw = ar.D[s..ar.Pos];
        s = ar.Pos; for (int i = 0; i < r.Nums[10]; i++) { ar.FNameRaw(); ar.U32(); } r.PairsRaw = ar.D[s..ar.Pos];
        if (ar.U32() != 0x87654321u) throw new Exception("bad end magic");

        int count = ar.I32();
        for (int i = 0; i < count; i++)
        {
            int st = ar.Pos;
            var a = new Asset();
            a.pkgPath = ar.FNameRaw(); a.clsPkg = ar.FNameRaw(); a.clsName = ar.FNameRaw();
            a.pkgName = ar.FNameRaw(); a.assetName = ar.FNameRaw();
            ulong tagSize = ar.U64();
            int at = ar.Pos;
            a.numberlessKeys = (tagSize >> 63) != 0;
            a.tagCount = (int)((tagSize >> 32) & 0x7FFF);
            a.tagBegin = (int)(uint)tagSize;
            int bundles = ar.I32();
            for (int b = 0; b < bundles; b++)
            {
                ar.FNameRaw(); int n = ar.I32();
                for (int j = 0; j < n; j++) { ar.FNameRaw(); ar.FNameRaw(); ar.FString(); }
            }
            int chunks = ar.I32(); a.ChunkCount = chunks; ar.Pos += chunks * 4;
            a.flags = (int)ar.U32();
            a.Raw = ar.D[st..ar.Pos];
            a.AfterTag = ar.D[at..ar.Pos];
            r.Assets.Add(a);
        }
        r.Tail = ar.D[ar.Pos..];
        return r;
    }

    public string GetAnsi(int idx)
    {
        int off = (int)AnsiOffsets[idx], e = off;
        while (AnsiRaw[e] != 0) e++;
        return Encoding.UTF8.GetString(AnsiRaw, off, e - off);
    }

    public string Value(uint v)
    {
        int type = (int)(v & 7), idx = (int)v >> 3;
        return type switch
        {
            0 => GetAnsi(idx),
            2 => Names[(int)BitConverter.ToUInt32(NumNamesRaw, idx * 4)],
            3 => NamePairText(idx),
            4 => ExportPath(idx),
            5 => ExportPathFull(idx),
            6 => ReadText(idx),
            _ => $"<type{type}:{idx}>"
        };
    }

    public string NamePairText(int ordinal)
    {
        int num; int ni = ReadNamePair(ordinal, out num);
        return num != 0 ? $"{Names[ni]}_{num}" : Names[ni];
    }

    public string ExportPathFull(int idx)
    {
        var ar = new Ar(ExpPathsRaw) { Pos = 0 };
        for (int i = 0; i < idx; i++) { ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); }
        var (cp, _cpn) = ar.FNameRaw(); var (co, _con) = ar.FNameRaw(); var (ob, _obn) = ar.FNameRaw(); var (pk, _pkn) = ar.FNameRaw();
        return $"/{Names[cp]}.{Names[co]}'{Names[ob]}' ({Names[pk]})";
    }

    public string ExportPath(int idx)
    {
        int o = idx * 16;
        int cp = BitConverter.ToInt32(NumExpPathsRaw, o), co = BitConverter.ToInt32(NumExpPathsRaw, o + 4);
        int ob = BitConverter.ToInt32(NumExpPathsRaw, o + 8), pk = BitConverter.ToInt32(NumExpPathsRaw, o + 12);
        return $"/{Names[cp]}.{Names[co]}'{Names[ob]}' ({Names[pk]})";
    }

    public string ReadText(int idx)
    {
        var ar = new Ar(TextsRaw) { Pos = 0 };
        for (int i = 0; i < idx; i++) ar.FString();
        return ar.FString();
    }

    public List<(string k, string v)> GetTags(Asset a)
    {
        var res = new List<(string, string)>();
        for (int i = 0; i < a.tagCount; i++)
        {
            if (a.numberlessKeys)
            {
                int o = (a.tagBegin + i) * 8;
                uint k = BitConverter.ToUInt32(NumPairsRaw, o);
                uint v = BitConverter.ToUInt32(NumPairsRaw, o + 4);
                res.Add((Names[(int)k], Value(v)));
            }
            else
            {
                int o = (a.tagBegin + i) * 8;
                res.Add((Names[BitConverter.ToInt32(PairsRaw, o)], Value(BitConverter.ToUInt32(PairsRaw, o + 4))));
            }
        }
        return res;
    }

    public int IndexOfName(string s) => Names.FindIndex(x => x == s);
    public int AddName(string s)
    {
        var bytes = Encoding.UTF8.GetBytes(s);
        Names.Add(s);
        Hashes.Add(CityHash.NameHash(s));   // CityHash64(小写)，与官方 30,559 条名字 100% 一致
        NameRaw.Add(bytes); NameWide.Add(false);
        return Names.Count - 1;
    }

    public int AddNumName(int nameIdx)
    {
        NumNamesRaw = NumNamesRaw.Concat(BitConverter.GetBytes(nameIdx)).ToArray();
        Nums[0]++;
        return Nums[0] - 1;
    }

    public int AddNamePair(int nameIdx, int num)
    {
        var ms = new MemoryStream(); var bw = new BinaryWriter(ms);
        bw.Write(num != 0 ? ((uint)nameIdx | 0x80000000u) : (uint)nameIdx);
        if (num != 0) bw.Write(num);
        bw.Flush();
        NamePairsRaw = NamePairsRaw.Concat(ms.ToArray()).ToArray();
        Nums[1]++;
        return Nums[1] - 1;
    }

    public int ReadNamePair(int ordinal, out int num)
    {
        int p = 0;
        for (int i = 0; i < ordinal; i++)
        {
            int raw = BitConverter.ToInt32(NamePairsRaw, p); p += 4;
            if (raw < 0) p += 4;
        }
        int v = BitConverter.ToInt32(NamePairsRaw, p);
        num = 0;
        if (v < 0) num = BitConverter.ToInt32(NamePairsRaw, p + 4);
        return v & 0x7FFFFFFF;
    }

    public int AddNumExpPath(int clsPkg, int clsName, int objName, int pkgName)
    {
        var ms = new MemoryStream(); var bw = new BinaryWriter(ms);
        bw.Write(clsPkg); bw.Write(clsName); bw.Write(objName); bw.Write(pkgName);
        bw.Flush();
        NumExpPathsRaw = NumExpPathsRaw.Concat(ms.ToArray()).ToArray();
        Nums[2]++;
        return Nums[2] - 1;
    }

    public int AddExpPath(int clsPkg, int clsName, int objName, int pkgName)
    {
        var ms = new MemoryStream(); var bw = new BinaryWriter(ms);
        Registry.WFName(bw, clsPkg, 0); Registry.WFName(bw, clsName, 0);
        Registry.WFName(bw, objName, 0); Registry.WFName(bw, pkgName, 0);
        bw.Flush();
        ExpPathsRaw = ExpPathsRaw.Concat(ms.ToArray()).ToArray();
        Nums[3]++;
        return Nums[3] - 1;
    }

    public void ReadExpPath(int ordinal, out int a, out int b, out int c, out int d)
    {
        var ar = new Ar(ExpPathsRaw) { Pos = 0 };
        for (int i = 0; i < ordinal; i++) { ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); ar.FNameRaw(); }
        var (a2, _an) = ar.FNameRaw(); var (b2, _bn) = ar.FNameRaw(); var (c2, _cn) = ar.FNameRaw(); var (d2, _dn) = ar.FNameRaw();
        a = a2; b = b2; c = c2; d = d2;
    }
    public int AddAnsi(string s)
    {
        var bytes = Encoding.UTF8.GetBytes(s);
        int off = AnsiRaw.Length;
        AnsiRaw = AnsiRaw.Concat(bytes).Concat(new byte[] { 0 }).ToArray();
        AnsiOffsets.Add((uint)off);
        return AnsiOffsets.Count - 1;
    }

    public static void WFName(BinaryWriter w, int idx, int num)
    {
        w.Write(num != 0 ? ((uint)idx | 0x80000000u) : (uint)idx);
        if (num != 0) w.Write(num);
    }

    public void Save(string path)
    {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write(Guid); w.Write(Version); w.Write(FilterEditorOnly);

        int numStr = NameRaw.Sum(b => b.Length);
        w.Write(Names.Count); w.Write(numStr); w.Write(HashVer);
        foreach (var h in Hashes) w.Write(h);
        for (int i = 0; i < Names.Count; i++)
        {
            int len = NameWide[i] ? NameRaw[i].Length / 2 : NameRaw[i].Length;
            w.Write((byte)(((len >> 8) & 0x7F) | (NameWide[i] ? 0x80 : 0)));
            w.Write((byte)(len & 0xFF));
        }
        foreach (var b in NameRaw) w.Write(b);

        w.Write(0x12345679u);
        int[] nums = { Nums[0], Nums[1], Nums[2], Nums[3], Nums[4],
                       AnsiOffsets.Count, Nums[6], AnsiRaw.Length, Nums[8],
                       Nums[9] + AddedPairs, Nums[10] };
        foreach (var n in nums) w.Write(n);
        w.Write(ExtraField);

        w.Write(TextsRaw);
        w.Write(NumNamesRaw);
        w.Write(NamePairsRaw);
        w.Write(NumExpPathsRaw);
        w.Write(ExpPathsRaw);
        foreach (var x in AnsiOffsets) w.Write(x);
        w.Write(WideOffsetsRaw);
        w.Write(AnsiRaw);
        w.Write(WideRaw);
        w.Write(NumPairsRaw);
        w.Write(PairsRaw);
        w.Write(0x87654321u);

        w.Write(Assets.Count);
        foreach (var a in Assets) w.Write(a.Raw);
        w.Write(Tail);
        w.Flush();
        File.WriteAllBytes(path, ms.ToArray());
    }
}

class Program
{
    static void Main(string[] args)
    {
        var opt = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i++)
            if (args[i].StartsWith("--") && i + 1 < args.Length && !args[i + 1].StartsWith("--")) { opt[args[i]] = args[i + 1]; i++; }

        if (opt.TryGetValue("--resave", out var res))
        {
            var r0 = Registry.Parse(res);
            r0.Save(opt["--out"]);
            var a = File.ReadAllBytes(res); var b = File.ReadAllBytes(opt["--out"]);
            Console.WriteLine($"resave {b.Length:N0} vs {a.Length:N0}  identical={a.SequenceEqual(b)}");
            return;
        }

        if (opt.TryGetValue("--find", out var findTag))
        {
            var r = Registry.Parse(opt["--base"]);
            var kv = findTag.Split('=', 2);
            int shown = 0;
            foreach (var a in r.Assets)
            {
                var tags = r.GetTags(a);
                var hit = tags.Any(x => x.k == kv[0] && (kv.Length < 2 || x.v == kv[1]));
                if (!hit) continue;
                string nm = r.Names[a.assetName.idx];
                string set = tags.FirstOrDefault(x => x.k == "cardSet").v ?? "";
                Console.WriteLine($"{nm,-46} set={set,-16} " + string.Join(",", tags.Where(x => x.k == "faction" || x.k == "rarity").Select(x => x.v)));
                if (++shown >= 60) break;
            }
            Console.WriteLine($"[find] {findTag} -> {shown}");
            return;
        }
        if (opt.TryGetValue("--drop", out var dropCard))
        {
            var r = Registry.Parse(opt["--base"]);
            var before = r.Assets.Count;
            r.Assets.RemoveAll(x => r.Names[x.assetName.idx] == dropCard);
            Console.WriteLine($"[drop] {dropCard}: {before} -> {r.Assets.Count}");
            r.Save(opt["--out"]);
            Console.WriteLine($"[out] {opt["--out"]}");
            return;
        }
        if (opt.TryGetValue("--dump", out var dump))
        {
            var r = Registry.Parse(dump);
            Console.WriteLine($"names={r.Names.Count} assets={r.Assets.Count}");
            if (opt.TryGetValue("--card", out var card))
            {
                var a = r.Assets.FirstOrDefault(x => r.Names[x.assetName.idx] == card);
                if (a == null) { Console.WriteLine("card not found"); return; }
                Console.WriteLine($"  class={r.Names[a.clsPkg.idx]}|{r.Names[a.clsName.idx]}  path={r.Names[a.pkgPath.idx]}  pkg={r.Names[a.pkgName.idx]}");
                foreach (var (k, v) in r.GetTags(a)) Console.WriteLine($"  {k,-24} = {v}");
            }
            return;
        }

        if (!opt.TryGetValue("--base", out var basePath)) { Console.WriteLine("usage: --resave <bin> --out <bin> | --base <bin> --template <card> --name <n> --folder </Game/..> --out <bin>"); return; }
        var reg = Registry.Parse(basePath);
        Console.WriteLine($"[base] names={reg.Names.Count} assets={reg.Assets.Count}");
        string tplName = opt["--template"], newName = opt["--name"], folder = opt["--folder"], outPath = opt["--out"];
        string newPkg = folder.TrimEnd('/') + "/" + newName;
        var tpl = reg.Assets.FirstOrDefault(x => reg.Names[x.assetName.idx] == tplName);
        if (tpl == null) { Console.WriteLine("template not found"); return; }
        string oldPkg = reg.Names[tpl.pkgName.idx], oldFolder = reg.Names[tpl.pkgPath.idx];

        var newTags = new List<(string k, string v)>();
        foreach (var (k, v) in reg.GetTags(tpl))
        {
            string nv = v;
            if (k == "name" || k == "PrimaryAssetName" || k == "BlueprintPath") nv = newName;
            else if (k == "title" && opt.TryGetValue("--title", out var t2))
                nv = $"NSLOCTEXT(\"{Ns(v)}\", \"{newName}_title\", \"{t2}\")";
            else { var tmp = v.Replace(oldPkg, "\u0001PKG\u0001").Replace(oldFolder, "\u0001DIR\u0001").Replace(tplName, newName); nv = tmp.Replace("\u0001PKG\u0001", newPkg).Replace("\u0001DIR\u0001", folder); }
            newTags.Add((k, nv));
        }

        int fp = reg.IndexOfName(folder); if (fp < 0) fp = reg.AddName(folder);
        int pn = reg.IndexOfName(newPkg); if (pn < 0) pn = reg.AddName(newPkg);
        int an = reg.IndexOfName(newName); if (an < 0) an = reg.AddName(newName);
        Console.WriteLine($"[name] pkg={pn} asset={an}  新增名字={reg.Names.Count - 30559}  (哈希已按 CityHash64 小写写入)");
        int cp = reg.IndexOfName("/Script/Engine"); if (cp < 0) cp = reg.AddName("/Script/Engine");
        int cn = reg.IndexOfName("Blueprint"); if (cn < 0) cn = reg.AddName("Blueprint");

        int oldAn = tpl.assetName.idx, oldPn = tpl.pkgName.idx;
        int begin = reg.Nums[9];
        var extraPairs = new MemoryStream(); var pw = new BinaryWriter(extraPairs);
        int genClass = NameIdxOrAdd(reg, "BlueprintGeneratedClass");
        int newClassObj = NameIdxOrAdd(reg, newName + "_C");
        for (int i = 0; i < tpl.tagCount; i++)
        {
            int off = (tpl.tagBegin + i) * 8;
            int keyIdx = BitConverter.ToInt32(reg.NumPairsRaw, off);
            uint v = BitConverter.ToUInt32(reg.NumPairsRaw, off + 4);
            int type = (int)(v & 7), idx = (int)(v >> 3);
            string keyName = reg.Names[keyIdx];
            uint outVal;
            switch (keyName)
            {
                case "name":
                case "PrimaryAssetName":
                    // 统一写成"无编号名字"类型，指向新卡名
                    outVal = ((uint)reg.AddNumName(an) << 3) | 2;
                    break;
                case "BlueprintPath":
                    outVal = ((uint)reg.AddAnsi(newName) << 3) | 0;
                    break;
                case "GeneratedClass":
                    // Engine.BlueprintGeneratedClass'<新ID>_C' (<新包名>)
                    outVal = ((uint)reg.AddNumExpPath(cp, genClass, newClassObj, pn) << 3) | 4;
                    break;
                case "faction": outVal=(uint)reg.AddAnsi(opt["--faction"])<<3; break; case "image": outVal=(uint)reg.AddAnsi(opt["--image"])<<3; break; case "title":
                    if (opt.TryGetValue("--title", out var tt0))
                    {
                        string oldS = type == 0 ? reg.GetAnsi(idx) : (type == 6 ? reg.ReadText(idx) : "");
                        string s = $"NSLOCTEXT(\"{Ns(oldS)}\", \"{newName}_title\", \"{tt0}\")";
                        outVal = ((uint)reg.AddAnsi(tt0) << 3) | 0;
                    }
                    else outVal = v;
                    break;
                default:
                    // 其余标签（类型/阵营/稀有度/特效/美术引用等）原样沿用模板
                    outVal = v;
                    break;
            }
            pw.Write((uint)keyIdx); pw.Write(outVal);
        }
        pw.Flush();
        reg.AddedPairs = tpl.tagCount;
        reg.NumPairsRaw = reg.NumPairsRaw.Concat(extraPairs.ToArray()).ToArray();

        var rec = new MemoryStream(); var bw = new BinaryWriter(rec);
        Registry.WFName(bw, fp, 0); Registry.WFName(bw, cp, 0); Registry.WFName(bw, cn, 0); Registry.WFName(bw, pn, 0); Registry.WFName(bw, an, 0);
        bw.Write(((ulong)1 << 63) | ((ulong)(uint)tpl.tagCount << 32) | (uint)begin);
        bw.Write(tpl.AfterTag);   // 沿用模板的 bundle / chunk / packageFlags
        bw.Flush();
        reg.Assets.Add(new Asset { pkgPath = (fp, 0), clsPkg = (cp, 0), clsName = (cn, 0), pkgName = (pn, 0), assetName = (an, 0), tagBegin = begin, tagCount = tpl.tagCount, numberlessKeys = true, flags = 0, Raw = rec.ToArray() });

        reg.Save(outPath);
        Console.WriteLine($"[out] {outPath} {new FileInfo(outPath).Length:N0} B  tags={tpl.tagCount}");
    }

    static int NameIdxOrAdd(Registry r, string s)
    {
        int i = r.IndexOfName(s);
        return i >= 0 ? i : r.AddName(s);
    }

    static (string, int) SplitNum(string s)    {
        int i = s.Length - 1;
        while (i >= 0 && char.IsDigit(s[i])) i--;
        if (i == s.Length - 1) return (s, 0);
        if (i >= 0 && s[i] == '_' && i + 1 < s.Length && int.TryParse(s[(i + 1)..], out int n)) return (s[..i], n);
        return (s, 0);
    }

    static string Ns(string s)
    {
        int i = s.IndexOf('"'); if (i < 0) return "card_britain";
        int j = s.IndexOf('"', i + 1); return j > i ? s.Substring(i + 1, j - i - 1) : "card_britain";
    }
}

// UE5 FName 哈希：CityHash64(小写 UTF-8)，已用官方 30,559 条名字验证 100% 一致
static class CityHash
{
    const ulong k0 = 0xc3a5c85c97cb3127UL, k1 = 0xb492b66fbe98f273UL, k2 = 0x9ae16a3b2f90404fUL, kMul = 0x9ddfea08eb382d69UL;
    static ulong F64(byte[] s, int i) => BitConverter.ToUInt64(s, i);
    static uint F32(byte[] s, int i) => BitConverter.ToUInt32(s, i);
    static ulong Rot(ulong v, int sh) => sh == 0 ? v : ((v >> sh) | (v << (64 - sh)));
    static ulong SM(ulong v) => v ^ (v >> 47);
    static ulong H128(ulong lo, ulong hi)
    {
        ulong a = (lo ^ hi) * kMul; a ^= (a >> 47);
        ulong b = (hi ^ a) * kMul; b ^= (b >> 47); b *= kMul; return b;
    }
    static ulong H16(ulong u, ulong v) => H128(u, v);
    static ulong H16(ulong u, ulong v, ulong mul)
    {
        ulong a = (u ^ v) * mul; a ^= (a >> 47);
        ulong b = (v ^ a) * mul; b ^= (b >> 47); b *= mul; return b;
    }
    static ulong H0to16(byte[] s, int o, int len)
    {
        if (len >= 8) { ulong mul = k2 + (ulong)len * 2; ulong a = F64(s, o) + k2; ulong b = F64(s, o + len - 8); ulong c = Rot(b, 37) * mul + a; ulong d = (Rot(a, 25) + b) * mul; return H16(c, d, mul); }
        if (len >= 4) { ulong mul = k2 + (ulong)len * 2; ulong a = F32(s, o); return H16((ulong)len + (a << 3), F32(s, o + len - 4), mul); }
        if (len > 0) { byte a = s[o]; byte b = s[o + (len >> 1)]; byte c = s[o + len - 1]; uint y = (uint)a + ((uint)b << 8); uint z = (uint)len + ((uint)c << 2); return SM((ulong)y * k2 ^ ((ulong)z * k0)) * k2; }
        return k2;
    }
    static ulong H17to32(byte[] s, int o, int len)
    {
        ulong mul = k2 + (ulong)len * 2; ulong a = F64(s, o) * k1; ulong b = F64(s, o + 8); ulong c = F64(s, o + len - 8) * mul; ulong d = F64(s, o + len - 16) * k2;
        return H16(Rot(a + b, 43) + Rot(c, 30) + d, a + Rot(b + k2, 18) + c, mul);
    }
    static void Weak(byte[] s, int o, ulong a, ulong b, out ulong r1, out ulong r2)
    {
        ulong w = F64(s, o), x = F64(s, o + 8), y = F64(s, o + 16), z = F64(s, o + 24);
        a += w; b = Rot(b + a + z, 21); ulong c = a; a += x; a += y; b += Rot(a, 44); r1 = a + z; r2 = b + c;
    }
    static ulong Bswap(ulong v) => BitConverter.ToUInt64(BitConverter.GetBytes(v).Reverse().ToArray(), 0);
    static ulong H33to64(byte[] s, int o, int len)
    {
        ulong mul = k2 + (ulong)len * 2; ulong a = F64(s, o) * k2; ulong b = F64(s, o + 8); ulong c = F64(s, o + len - 24); ulong d = F64(s, o + len - 32);
        ulong e = F64(s, o + 16) * k2; ulong f = F64(s, o + 24) * 9; ulong g = F64(s, o + len - 8); ulong h = F64(s, o + len - 16) * mul;
        ulong u = Rot(a + g, 43) + (Rot(b, 30) + c) * 9; ulong v = ((a + g) ^ d) + f + 1; ulong w = Bswap((u + v) * mul) + h; ulong x = Rot(e + f, 42) + c;
        ulong y = (Bswap((v + w) * mul) + g) * mul; ulong z = e + f + c; a = Bswap((x + z) * mul + y) + b; b = SM((z + a) * mul + d + h) * mul; return b + x;
    }
    public static ulong Hash64(byte[] s, int o, int len)
    {
        if (len <= 16) return H0to16(s, o, len);
        if (len <= 32) return H17to32(s, o, len);
        if (len <= 64) return H33to64(s, o, len);
        ulong x = F64(s, o + len - 40), y = F64(s, o + len - 16) + F64(s, o + len - 56), z = H16(F64(s, o + len - 48) + (ulong)len, F64(s, o + len - 24));
        ulong v1, v2, w1, w2; Weak(s, o + len - 64, (ulong)len, z, out v1, out v2); Weak(s, o + len - 32, y + k1, x, out w1, out w2);
        x = x * k1 + F64(s, o);
        int rem = (len - 1) & ~63; int p = o;
        do
        {
            x = Rot(x + y + v1 + F64(s, p + 8), 37) * k1; y = Rot(y + v2 + F64(s, p + 48), 42) * k1; x ^= w2; y += v1 + F64(s, p + 40);
            z = Rot(z + w1, 33) * k1; Weak(s, p, v2 * k1, x + w1, out v1, out v2); Weak(s, p + 32, z + w2, y + F64(s, p + 16), out w1, out w2);
            ulong t = z; z = x; x = t; p += 64; rem -= 64;
        } while (rem != 0);
        return H16(H16(v1, w1) + SM(y) * k1 + z, H16(v2, w2) + x);
    }
    public static ulong NameHash(string name)
    {
        var b = Encoding.UTF8.GetBytes(name.ToLowerInvariant());
        return Hash64(b, 0, b.Length);
    }
}
