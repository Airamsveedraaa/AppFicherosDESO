using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services.Engines
{
    /// <summary>
    /// FAT tal y como se trabaja en la asignatura: todo en bloques, BOOT + copias de la FAT
    /// y el directorio raíz como un bloque más de la zona de datos.
    /// </summary>
    public static class FatEngine
    {
        public static FsResult Run(Exercise ex)
        {
            var r = new FsResult { Kind = FsKind.FAT };
            var d = DiskInfo.Resolve(ex.Disk);
            r.Disk = d;
            r.Calcs.Add(d.Steps);
            r.Errors.AddRange(d.Errors);
            EngineCommon.ValidateTree(ex.Root, r);
            if (!r.Ok) return r;

            var p = ex.Fat;
            long total = d.TotalBlocks;

            // --- Tipo de FAT y tamaño ---
            var calc = new CalcSection("Tabla FAT");
            int bitsNeeded = Fmt.BitsFor(total);
            string type = p.FatType;
            if (type == "Auto")
            {
                type = total <= 4096 ? "FAT12" : total <= 65536 ? "FAT16" : "FAT32";
                calc.Add($"Hay {Fmt.N(total)} bloques → hacen falta ⌈log2 {Fmt.N(total)}⌉ = {bitsNeeded} bits por apuntador → {type}");
                calc.Add("(FAT12 direcciona hasta 2^12 = 4.096 bloques, FAT16 hasta 2^16 = 65.536 y FAT32 hasta 2^32)");
            }
            else
            {
                calc.Add($"Tipo indicado: {type}");
                int cap = type == "FAT12" ? 12 : type == "FAT16" ? 16 : 32;
                if (bitsNeeded > cap) r.Warnings.Add($"{type} no puede direccionar {Fmt.N(total)} bloques (necesita {bitsNeeded} bits).");
            }
            int bits = type == "FAT12" ? 12 : type == "FAT16" ? 16 : 32;
            double fatBytes = total * bits / 8.0;
            long fatBlocks = (long)Math.Ceiling(fatBytes / d.BlockSize - 1e-9);
            calc.Add($"Tamaño de la FAT = {Fmt.N(total)} entradas × {bits} bits = {Fmt.N((long)Math.Ceiling(fatBytes))} bytes ({Fmt.Bytes(fatBytes)})");
            calc.Add($"En bloques: ⌈{Fmt.N((long)Math.Ceiling(fatBytes))} / {Fmt.N(d.BlockSize)}⌉ = {fatBlocks} bloques por copia");
            if (p.Copies > 1)
                calc.Add($"{p.Copies} copias → {fatBlocks * p.Copies} bloques ({Fmt.Bytes(fatBlocks * p.Copies * d.BlockSize)})");

            long boot = p.BootSize.ToBlocks(d.SectorSize, d.BlockSize);
            if (p.BootSize.IsSet && p.BootSize.Unit != QUnit.Bloques)
                calc.Add($"BOOT = ⌈{Fmt.Bytes(p.BootSize.ToBytes(d.SectorSize, d.BlockSize))} / {Fmt.Bytes(d.BlockSize)}⌉ = {boot} bloque(s)");

            long firstData = boot + fatBlocks * p.Copies;
            if (firstData >= total) { r.Errors.Add("El BOOT y la FAT no caben en el disco."); return r; }

            // --- Distribución del disco ---
            var L = new DiskLayout { TotalBlocks = total };
            L.AddRegion("BOOT", 0, boot);
            for (int c = 0; c < p.Copies; c++)
                L.AddRegion(c == 0 ? (p.Copies > 1 ? "FAT (1ª copia)" : "FAT") : $"FAT ({c + 1}ª copia)", boot + c * fatBlocks, fatBlocks);
            r.Layout = L;

            var layoutCalc = new CalcSection("Estructura del disco");
            layoutCalc.Add(boot > 0 ? $"BOOT: bloques 0..{boot - 1}" : "Sin BOOT");
            for (int c = 0; c < p.Copies; c++)
                layoutCalc.Add($"FAT copia {c + 1}: bloques {boot + c * fatBlocks}..{boot + (c + 1) * fatBlocks - 1}");
            layoutCalc.Add($"Zona de datos (incluye el directorio /): bloques {firstData}..{total - 1}");

            // --- Asignación de bloques ---
            var alloc = new BlockAllocator(L, firstData);
            var nodeBlocks = new Dictionary<FsNode, List<long>>();
            var order = ex.Ordered().ToList();
            var fixeds = new Dictionary<FsNode, FixedBlocks>();
            var sizes = new CalcSection("Bloques que ocupa cada elemento");

            foreach (var n in order)
            {
                if (n.Kind == NodeKind.HardLink) continue;
                var fb = FixedBlocks.Parse(n.Blocks, out var err);
                if (err != null) { r.Errors.Add($"{n.Path}: {err}"); continue; }
                if (fb != null)
                {
                    fixeds[n] = fb;
                    alloc.Reserve(fb.Expand(Math.Max(d.NodeBlocks(n), fb.Explicit.Count), !n.IsDirectory));
                }
            }
            if (!r.Ok) return r;

            try
            {
                foreach (var n in order)
                {
                    if (n.Kind == NodeKind.HardLink) continue;
                    long count = d.NodeBlocks(n);
                    if (fixeds.TryGetValue(n, out var fb) && fb.Explicit.Count > 0 && n.Size <= 0 && n.Kind == NodeKind.File)
                        count = fb.Explicit.Count;
                    sizes.Add(d.NodeSizeExplanation(n));
                    var list = fixeds.TryGetValue(n, out fb) ? fb.Expand(count, !n.IsDirectory) : new List<long>();
                    while (list.Count < count) list.Add(alloc.Next());
                    foreach (var b in list)
                    {
                        if (b < firstData || b >= total) r.Errors.Add($"{n.Path}: el bloque {b} está fuera de la zona de datos ({firstData}..{total - 1}).");
                    }
                    nodeBlocks[n] = list;
                }
            }
            catch (InvalidOperationException e) { r.Errors.Add(e.Message); }
            if (!r.Ok) return r;

            // Conflictos
            var owners = new Dictionary<long, FsNode>();
            foreach (var (n, list) in nodeBlocks)
                foreach (var b in list)
                {
                    if (owners.TryGetValue(b, out var other)) r.Errors.Add($"El bloque {b} lo usan a la vez {other.Path} y {n.Path}.");
                    else owners[b] = n;
                }
            if (!r.Ok) return r;

            List<long> BlocksOf(FsNode n) => nodeBlocks.TryGetValue(EngineCommon.Real(ex.Root, n) ?? n, out var l) ? l : new List<long>();
            string FirstBlock(FsNode n) { var l = BlocksOf(n); return l.Count > 0 ? l[0].ToString() : "-"; }

            // --- Contenido de los bloques ---
            foreach (var (n, list) in nodeBlocks)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    long b = list[i];
                    switch (n.Kind)
                    {
                        case NodeKind.Directory:
                        {
                            var bc = L.Put(b, BlockKind.Directory, n.IsRoot ? "/" : n.Path, n.Path);
                            if (i == 0)
                            {
                                if (p.DotEntries)
                                {
                                    bc.Rows.Add(new[] { ".", "DIR", FirstBlock(n) });
                                    bc.Rows.Add(new[] { "..", "DIR", FirstBlock(n.Parent ?? n) });
                                }
                                foreach (var c in n.Children)
                                    bc.Rows.Add(new[] { c.Name, EngineCommon.NodeTypeShort(c, ex.Root), FirstBlock(c) });
                            }
                            break;
                        }
                        case NodeKind.SoftLink:
                        {
                            var t = EngineCommon.FindTarget(ex.Root, n);
                            L.Put(b, BlockKind.Link, t?.Path ?? n.LinkTarget, n.Path).Note = $"enlace {n.Name}";
                            break;
                        }
                        default:
                        {
                            var bc = L.Put(b, BlockKind.Data, EngineCommon.SharedNames(ex.Root, n), n.Path);
                            if (d.RecordSize > 0 && d.RecordSize <= d.BlockSize)
                            {
                                long rpb = (long)d.RecordsPerBlock;
                                long totalRec = n.SizeUnit == SizeUnit.Registros ? (long)n.Size : (long)Math.Ceiling(d.NodeBytes(n) / d.RecordSize);
                                long a = i * rpb + 1, z = Math.Min((i + 1) * rpb, totalRec);
                                if (a <= z) bc.Note = a == z ? $"RL {a}" : $"RL {a}-{z}";
                            }
                            break;
                        }
                    }
                }
            }

            // --- Tabla FAT ---
            var fat = new Dictionary<long, string>();
            foreach (var (n, list) in nodeBlocks)
                for (int i = 0; i < list.Count; i++)
                    fat[list[i]] = i == list.Count - 1 ? "EOF" : list[i + 1].ToString();
            r.FatCells = BuildFatCells(total, firstData, fat);
            r.Cells = EngineCommon.BuildCells(L);

            // --- Cálculos ---
            r.Calcs.Add(calc);
            r.Calcs.Add(layoutCalc);
            r.Calcs.Add(sizes);

            var chains = new CalcSection("Cadenas en la FAT");
            foreach (var (n, list) in nodeBlocks.OrderBy(k => k.Value.FirstOrDefault()))
                chains.Add($"{(n.IsRoot ? "/" : EngineCommon.SharedNames(ex.Root, n))}: {string.Join(" → ", EngineCommon.ShortList(list, 6, 2))} → EOF");
            r.Calcs.Add(chains);

            var max = new CalcSection("Tamaño máximo de un fichero");
            long maxBlocks = total - boot - fatBlocks * p.Copies - 1;
            max.Add($"Bloques totales − BOOT − FAT − directorio / = {Fmt.N(total)} − {boot} − {fatBlocks * p.Copies} − 1 = {Fmt.N(maxBlocks)} bloques");
            max.Add($"= {Fmt.N(maxBlocks)} × {Fmt.Bytes(d.BlockSize)} = {Fmt.Bytes(maxBlocks * d.BlockSize)}");
            r.Calcs.Add(max);

            r.Calcs.Add(FreeSpace(d, total, L.UsedCount(), bits));

            r.Access = (path, mode, n) => Access(ex, d, nodeBlocks, fat, boot, fatBlocks, bits, path, mode, n);
            return r;
        }

        public static CalcSection FreeSpace(DiskInfo d, long total, long used, int pointerBits)
        {
            var s = new CalcSection("Gestión del espacio libre");
            long bitmapBytes = (long)Math.Ceiling(total / 8.0);
            long bitmapBlocks = (long)Math.Ceiling(bitmapBytes / (double)d.BlockSize);
            s.Add($"Mapa de bits: 1 bit por bloque → {Fmt.N(total)} bits = {Fmt.Bytes(bitmapBytes)} → {bitmapBlocks} bloque(s)");
            long free = total - used;
            long ptrBytes = Math.Max(1, pointerBits / 8);
            long perBlock = d.BlockSize / ptrBytes - 1;
            if (perBlock > 0)
            {
                long listBlocks = (long)Math.Ceiling(free / (double)perBlock);
                s.Add($"Lista enlazada: en cada bloque caben {d.BlockSize / ptrBytes} apuntadores de {pointerBits} bits; uno enlaza con el siguiente → {perBlock} útiles");
                s.Add($"Bloques libres ahora: {Fmt.N(total)} − {Fmt.N(used)} = {Fmt.N(free)} → ⌈{Fmt.N(free)} / {perBlock}⌉ = {Fmt.N(listBlocks)} bloques ({Fmt.Bytes(listBlocks * d.BlockSize)})");
            }
            return s;
        }

        private static List<FatCell> BuildFatCells(long total, long firstData, Dictionary<long, string> fat)
        {
            var cells = new List<FatCell>();
            void Add(long i, string v, bool res = false, bool free = false)
                => cells.Add(new FatCell { Index = i.ToString(), Value = v, Reserved = res, Free = free });
            void Dots() => cells.Add(new FatCell { Ellipsis = true, Value = "…", Index = "…" });

            // Reservados
            if (firstData <= 4) for (long i = 0; i < firstData; i++) Add(i, "X", true);
            else { Add(0, "X", true); Add(1, "X", true); Dots(); Add(firstData - 1, "X", true); }

            long pos = firstData;
            var keys = fat.Keys.Where(k => k >= firstData).OrderBy(k => k).ToList();
            int ki = 0;
            while (pos < total)
            {
                long next = ki < keys.Count ? keys[ki] : total;
                if (next > pos)
                {
                    long end = next - 1, len = end - pos + 1;
                    if (len <= 2) for (long b = pos; b <= end; b++) Add(b, "", free: true);
                    else { Add(pos, "", free: true); Dots(); Add(end, "", free: true); }
                    pos = next;
                    continue;
                }
                // tramo de entradas encadenadas consecutivas (i → i+1)
                long s = pos;
                long e = pos;
                while (fat.TryGetValue(e, out var v) && v == (e + 1).ToString() && fat.ContainsKey(e + 1)) e++;
                if (e - s + 1 > 5)
                {
                    Add(s, fat[s]); Add(s + 1, fat[s + 1]); Dots(); Add(e - 1, fat[e - 1]); Add(e, fat[e]);
                }
                else
                {
                    for (long b = s; b <= e; b++) Add(b, fat[b]);
                }
                pos = e + 1;
                while (ki < keys.Count && keys[ki] < pos) ki++;
            }
            return cells;
        }

        private static List<AccessStep> Access(Exercise ex, DiskInfo d, Dictionary<FsNode, List<long>> nodeBlocks,
            Dictionary<long, string> fat, long boot, long fatBlocks, int bits, string path, AccessMode mode, long n)
        {
            var steps = new List<AccessStep>();
            var errors = new List<string>();
            var loadedFatBlocks = new HashSet<long>();
            bool fatInMemory = ex.Fat.FatInMemory;
            bool fatLoadedOnce = false;

            void Disk(string t) => steps.Add(new AccessStep { Number = steps.Count(s => s.IsDiskAccess) + 1, Text = t });
            void Note(string t) => steps.Add(new AccessStep { Text = t, IsDiskAccess = false });
            List<long> BlocksOf(FsNode x) => nodeBlocks.TryGetValue(EngineCommon.Real(ex.Root, x) ?? x, out var l) ? l : new List<long>();

            void ReadFatFor(long block)
            {
                if (fatInMemory) return;
                long entriesPerBlock = d.BlockSize * 8 / bits;
                long fb = boot + block / entriesPerBlock;
                if (loadedFatBlocks.Add(fb))
                    Disk($"Bloque de la FAT con la entrada {block} (B{fb})");
                fatLoadedOnce = true;
            }

            if (fatInMemory) Note("La FAT está cargada en memoria: seguir la cadena no cuesta accesos.");

            var target = EngineCommon.WalkPath(ex.Root, path,
                onRoot: () => Disk($"Bloque del directorio / (B{FirstOr(BlocksOf(ex.Root))})"),
                onLookup: _ => { },
                onDirData: dir => Disk($"Bloque del directorio {dir.Path} (B{FirstOr(BlocksOf(dir))})"),
                onLinkData: link => Disk($"Bloque del enlace simbólico {link.Path} (B{FirstOr(BlocksOf(link))}) → contiene la ruta {EngineCommon.FindTarget(ex.Root, link)?.Path}"),
                errors);

            if (target == null)
            {
                foreach (var e in errors) Note("⚠ " + e);
                return steps;
            }

            var blocks = BlocksOf(target);
            if (target.IsDirectory && mode != AccessMode.Completo)
            {
                Disk($"Bloque del directorio {target.Path} (B{FirstOr(blocks)})");
                return steps;
            }

            var logical = EngineCommon.LogicalBlocks(d, blocks.Count, mode, n, out var expl);
            Note(expl);
            // Recorrer la cadena desde el primer bloque
            long last = logical.Count == 0 ? -1 : logical.Max();
            var wanted = logical.ToHashSet();
            for (long k = 0; k <= last && k < blocks.Count; k++)
            {
                if (k > 0) ReadFatFor(blocks[(int)k - 1]);
                if (wanted.Contains(k))
                    Disk($"{Ordinal(k + 1)} bloque de {target.Name} (B{blocks[(int)k]})");
            }
            if (!fatInMemory && !fatLoadedOnce && logical.Count > 0 && logical.Max() > 0)
                Note("(No ha hecho falta leer la FAT.)");
            return steps;
        }

        private static string FirstOr(List<long> l) => l.Count > 0 ? l[0].ToString() : "?";

        public static string Ordinal(long k) => $"{k}º";
    }
}
