using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services.Engines
{
    /// <summary>
    /// NTFS: BOOT | MFT | datos. Cada fichero tiene una entrada en la MFT; si los datos no caben
    /// en la entrada (residentes) se guardan como extensiones (1er bloque, nº de bloques).
    /// </summary>
    public static class NtfsEngine
    {
        private class NFile
        {
            public FsNode Node = null!;
            public int Entry;
            public bool Resident;
            public List<(long Start, long Count)> Extents = new();
            public List<long> Blocks = new();
        }

        public static FsResult Run(Exercise ex)
        {
            var r = new FsResult { Kind = FsKind.NTFS };
            var d = DiskInfo.Resolve(ex.Disk);
            r.Disk = d;
            r.Calcs.Add(d.Steps);
            r.Errors.AddRange(d.Errors);
            EngineCommon.ValidateTree(ex.Root, r);
            if (!r.Ok) return r;

            var p = ex.Ntfs;
            long total = d.TotalBlocks, bs = d.BlockSize;

            // --- Entrada de la MFT ---
            var entry = new CalcSection("Entradas de la MFT");
            double fixedPart = p.HeaderBytes + p.StdInfoBytes + p.FileNameBytes + p.SecurityBytes;
            double entrySize, dataBytes;
            if (p.EntrySize.IsSet)
            {
                entrySize = p.EntrySize.ToBytes(d.SectorSize, bs);
                dataBytes = p.DataBytes > 0 ? p.DataBytes : entrySize - fixedPart;
                entry.Add($"Tamaño de entrada = {Fmt.Bytes(entrySize)}");
                if (p.DataBytes <= 0)
                    entry.Add($"Espacio para datos = {Fmt.N(entrySize)} − ({Fmt.N(p.HeaderBytes)} cabecera + {Fmt.N(p.StdInfoBytes)} inf. estándar + {Fmt.N(p.FileNameBytes)} nombre + {Fmt.N(p.SecurityBytes)} desc. seguridad) = {Fmt.N(dataBytes)} bytes");
            }
            else
            {
                dataBytes = p.DataBytes;
                entrySize = fixedPart + dataBytes;
                entry.Add($"Tamaño de entrada = {Fmt.N(p.HeaderBytes)} cabecera + {Fmt.N(p.StdInfoBytes)} inf. estándar + {Fmt.N(p.FileNameBytes)} nombre + {Fmt.N(p.SecurityBytes)} desc. seguridad + {Fmt.N(dataBytes)} datos = {Fmt.N(entrySize)} bytes ({Fmt.Bytes(entrySize)})");
            }
            if (entrySize <= 0 || dataBytes < 0) { r.Errors.Add("Revisa los campos de la entrada de la MFT: el espacio para datos sale negativo o la entrada mide 0."); return r; }

            double mftBytes;
            if (p.MftSize.IsSet)
            {
                mftBytes = p.MftSize.ToBytes(d.SectorSize, bs);
                entry.Add($"Tamaño de la MFT = {Fmt.Bytes(mftBytes)}");
            }
            else
            {
                mftBytes = d.CapacityBytes * p.MftPercent / 100.0;
                entry.Add($"Tamaño de la MFT = {p.MftPercent:0.##}% de {Fmt.Bytes(d.CapacityBytes)} = {Fmt.Bytes(mftBytes)}");
            }
            long entries = (long)Math.Floor(mftBytes / entrySize);
            entry.Add($"Nº de entradas = {Fmt.Bytes(mftBytes)} / {Fmt.Bytes(entrySize)} = {Fmt.N(entries)}");
            long free = entries - p.ReservedEntries;
            entry.Add($"Las {p.ReservedEntries} primeras están reservadas → {Fmt.N(free)} ficheros como máximo");

            long mftBlocks = (long)Math.Ceiling(mftBytes / bs - 1e-9);
            long boot = p.BootSize.ToBlocks(d.SectorSize, bs);
            long firstData = boot + mftBlocks;
            if (firstData >= total) { r.Errors.Add("El BOOT y la MFT no caben en el disco."); return r; }

            // --- Extensiones ---
            var ext = new CalcSection("Extensiones");
            long maxExtBlocks = p.MaxExtensionSize.ToBlocks(d.SectorSize, bs);
            int extBits;
            if (p.ExtensionBits > 0)
            {
                extBits = p.ExtensionBits;
                ext.Add($"Una extensión ocupa {extBits} bits ({extBits / 8.0:0.##} bytes), según el enunciado");
            }
            else
            {
                int startBits = Fmt.BitsFor(total);
                int countBits = Fmt.BitsFor(Math.Max(2, maxExtBlocks));
                extBits = startBits + countBits;
                ext.Add($"1er bloque: hay {Fmt.N(total)} bloques → ⌈log2⌉ = {startBits} bits");
                ext.Add($"Nº de bloques: extensión máx. {Fmt.Bytes(p.MaxExtensionSize.ToBytes(d.SectorSize, bs))} = {Fmt.N(maxExtBlocks)} bloques → {countBits} bits");
                ext.Add($"Cada extensión = {startBits} + {countBits} = {extBits} bits");
            }
            if (maxExtBlocks <= 0) maxExtBlocks = long.MaxValue;
            long extPerEntry = (long)Math.Floor(dataBytes * 8 / extBits);
            ext.Add($"Extensiones por entrada = {Fmt.N(dataBytes)} bytes × 8 / {extBits} bits = {Fmt.N(extPerEntry)}");
            if (maxExtBlocks != long.MaxValue)
            {
                double maxFile = (double)extPerEntry * maxExtBlocks * bs;
                ext.Add($"Tamaño máximo de un fichero con una sola entrada = {Fmt.N(extPerEntry)} × {Fmt.Bytes(maxExtBlocks * bs)} = {Fmt.Bytes(maxFile)}");
                double dataZone = (total - firstData) * (double)bs;
                if (maxFile > dataZone)
                    ext.Add($"…pero la zona de datos solo tiene {Fmt.Bytes(dataZone)}, así que el límite real es ese.");
            }
            ext.Add($"Ficheros residentes: hasta {Fmt.Bytes(dataBytes)} caben dentro de la propia entrada.");

            var dirIdx = new CalcSection("Directorios (índices)");
            int idxBits = Fmt.BitsFor(entries);
            dirIdx.Add($"Para apuntar a una de las {Fmt.N(entries)} entradas hacen falta ⌈log2⌉ = {idxBits} bits por índice");
            dirIdx.Add($"Un directorio con una sola entrada puede tener {Fmt.N(dataBytes)} × 8 / {idxBits} = {Fmt.N(Math.Floor(dataBytes * 8 / idxBits))} ficheros");

            // --- Disco ---
            var L = new DiskLayout { TotalBlocks = total };
            L.AddRegion("BOOT", 0, boot);
            L.AddRegion("MFT", boot, mftBlocks);
            r.Layout = L;
            var layoutCalc = new CalcSection("Estructura del disco");
            if (boot > 0) layoutCalc.Add($"BOOT: bloques 0..{boot - 1}");
            layoutCalc.Add($"MFT: {Fmt.Bytes(mftBytes)} / {Fmt.Bytes(bs)} = {Fmt.N(mftBlocks)} bloques → {boot}..{firstData - 1}");
            layoutCalc.Add($"Datos: bloques {firstData}..{total - 1} ({Fmt.Bytes((total - firstData) * (double)bs)})");

            // --- Entradas de ficheros ---
            var order = ex.Ordered().ToList();
            var files = new Dictionary<FsNode, NFile>();
            int nextEntry = p.ReservedEntries;
            foreach (var n in order)
            {
                if (n.Kind == NodeKind.HardLink) continue;
                int e = n.IsRoot ? p.RootEntry : nextEntry++;
                files[n] = new NFile { Node = n, Entry = e };
            }
            if (nextEntry > entries) r.Errors.Add($"No hay entradas suficientes en la MFT ({entries}).");

            var alloc = new BlockAllocator(L, firstData);
            var fixeds = new Dictionary<FsNode, FixedBlocks>();
            foreach (var n in files.Keys)
            {
                var fb = FixedBlocks.Parse(n.Blocks, out var err);
                if (err != null) { r.Errors.Add($"{n.Path}: {err}"); continue; }
                if (fb != null) { fixeds[n] = fb; alloc.Reserve(fb.Expand(Math.Max(d.NodeBlocks(n), fb.Explicit.Count), !n.IsDirectory)); }
            }
            if (!r.Ok) return r;

            var sizes = new CalcSection("Ficheros: residentes o con extensiones");
            try
            {
                foreach (var n in order)
                {
                    if (!files.TryGetValue(n, out var f)) continue;
                    if (n.Kind == NodeKind.Directory)
                    {
                        long need = (long)Math.Ceiling(n.Children.Count * idxBits / 8.0);
                        f.Resident = need <= dataBytes;
                        sizes.Add($"{(n.IsRoot ? "/" : n.Name)}: directorio con {n.Children.Count} índice(s) → {(f.Resident ? "caben en la entrada" : "no caben: necesitaría extensiones")}");
                        continue;
                    }
                    if (n.Kind == NodeKind.SoftLink)
                    {
                        f.Resident = true;
                        sizes.Add($"{n.Name}: enlace simbólico → la ruta se guarda en la propia entrada");
                        continue;
                    }
                    double bytes = d.NodeBytes(n);
                    bool hasFixed = fixeds.TryGetValue(n, out var fb);
                    if (!hasFixed && bytes <= dataBytes)
                    {
                        f.Resident = true;
                        sizes.Add($"{n.Name}: {Fmt.Bytes(bytes)} ≤ {Fmt.Bytes(dataBytes)} → residente (dentro de la MFT)");
                        continue;
                    }
                    long count = d.NodeBlocks(n);
                    if (hasFixed && fb!.Explicit.Count > 0 && n.Size <= 0) count = fb.Explicit.Count;
                    var list = hasFixed ? fb!.Expand(count, !n.IsDirectory) : new List<long>();
                    while (list.Count < count) list.Add(alloc.Next());
                    f.Blocks = list;
                    // Agrupar en extensiones contiguas, partiendo por el tamaño máximo
                    long s = -1, c = 0;
                    foreach (var b in list)
                    {
                        if (s >= 0 && b == s + c && c < maxExtBlocks) { c++; continue; }
                        if (s >= 0) f.Extents.Add((s, c));
                        s = b; c = 1;
                    }
                    if (s >= 0) f.Extents.Add((s, c));
                    sizes.Add($"{d.NodeSizeExplanation(n)} → {f.Extents.Count} extensión(es): {string.Join(", ", f.Extents.Select(x => $"({x.Start}, {x.Count})"))}");
                    if (f.Extents.Count > extPerEntry) r.Warnings.Add($"{n.Path} necesita {f.Extents.Count} extensiones y solo caben {extPerEntry} en una entrada.");
                }
            }
            catch (InvalidOperationException e) { r.Errors.Add(e.Message); }
            if (!r.Ok) return r;

            var owner = new Dictionary<long, FsNode>();
            foreach (var f in files.Values)
                foreach (var b in f.Blocks)
                {
                    if (b < firstData || b >= total) r.Errors.Add($"{f.Node.Path}: el bloque {b} está fuera de la zona de datos ({firstData}..{total - 1}).");
                    if (owner.TryGetValue(b, out var o)) r.Errors.Add($"El bloque {b} lo usan a la vez {o.Path} y {f.Node.Path}.");
                    else owner[b] = f.Node;
                }
            if (!r.Ok) return r;

            foreach (var f in files.Values)
                foreach (var b in f.Blocks)
                    L.Put(b, BlockKind.Data, EngineCommon.SharedNames(ex.Root, f.Node), f.Node.Path);
            r.Cells = EngineCommon.BuildCells(L);

            // --- Filas de la MFT ---
            NFile? FileOf(FsNode n) { var real = EngineCommon.Real(ex.Root, n); return real != null && files.TryGetValue(real, out var f) ? f : null; }
            var rows = new List<MftRow>();
            var byEntry = files.Values.ToDictionary(f => f.Entry);
            MftRow Row(NFile f)
            {
                var row = new MftRow
                {
                    Entry = f.Entry.ToString(),
                    Header = f.Entry.ToString(),
                    FileName = f.Node.IsRoot ? "/" : EngineCommon.SharedNames(ex.Root, f.Node),
                };
                if (f.Node.IsDirectory)
                    row.Data = f.Node.Children.Select(c => FileOf(c)?.Entry.ToString() ?? "?").ToList();
                else if (f.Node.Kind == NodeKind.SoftLink)
                    row.Data = new List<string> { "→ " + (EngineCommon.FindTarget(ex.Root, f.Node)?.Path ?? f.Node.LinkTarget) };
                else if (f.Resident)
                    row.Data = new List<string> { $"datos residentes ({Fmt.Bytes(d.NodeBytes(f.Node))})" };
                else
                    foreach (var x in f.Extents) { row.Data.Add(x.Start.ToString()); row.Data.Add(x.Count.ToString()); }
                return row;
            }

            for (int e = 0; e < p.ReservedEntries; e++)
            {
                if (byEntry.TryGetValue(e, out var f)) { rows.Add(Row(f)); continue; }
                if (e == 0 || e == p.ReservedEntries - 1 || (e == 1 && p.ReservedEntries <= 3))
                    rows.Add(new MftRow { Entry = e.ToString(), System = true, FileName = e == 0 ? "$Mft" : "(sistema)" });
                else if (rows.Count == 0 || !rows[^1].Ellipsis)
                    rows.Add(new MftRow { Entry = "…", Ellipsis = true, System = true });
            }
            foreach (var f in files.Values.Where(f => f.Entry >= p.ReservedEntries).OrderBy(f => f.Entry))
                rows.Add(Row(f));
            if (nextEntry < entries)
            {
                rows.Add(new MftRow { Entry = "…", Ellipsis = true });
                rows.Add(new MftRow { Entry = (entries - 1).ToString() });
            }
            r.Mft = rows;

            r.Calcs.Add(entry);
            r.Calcs.Add(layoutCalc);
            r.Calcs.Add(ext);
            r.Calcs.Add(dirIdx);
            r.Calcs.Add(sizes);

            long EntryBlock(int e) => boot + (long)Math.Floor(e * entrySize / bs);
            r.Access = (path, mode, n) =>
            {
                var steps = new List<AccessStep>();
                var errors = new List<string>();
                void Disk(string t) => steps.Add(new AccessStep { Number = steps.Count(s => s.IsDiskAccess) + 1, Text = t });
                void Note(string t) => steps.Add(new AccessStep { Text = t, IsDiskAccess = false });
                var target = EngineCommon.WalkPath(ex.Root, path,
                    onRoot: () => { var f = files[ex.Root]; Disk($"Entrada {f.Entry} de la MFT: directorio / (B{EntryBlock(f.Entry)})"); },
                    onLookup: c => { var f = FileOf(c); if (f != null) Disk($"Entrada {f.Entry} de la MFT: {c.Name} (B{EntryBlock(f.Entry)})"); },
                    onDirData: _ => { },
                    onLinkData: l => Note($"La entrada de {l.Name} contiene la ruta {EngineCommon.FindTarget(ex.Root, l)?.Path}: se vuelve a empezar desde /"),
                    errors);
                if (target == null) { foreach (var e in errors) Note("⚠ " + e); return steps; }
                var tf = FileOf(target);
                if (tf == null) return steps;
                if (tf.Resident || target.IsDirectory) { Note("Los datos están dentro de la entrada de la MFT: no hacen falta más accesos."); return steps; }
                var logical = EngineCommon.LogicalBlocks(d, tf.Blocks.Count, mode, n, out var expl);
                Note(expl);
                foreach (var k in logical) Disk($"{k + 1}º bloque de {target.Name} (B{tf.Blocks[(int)k]})");
                return steps;
            };
            return r;
        }
    }
}
