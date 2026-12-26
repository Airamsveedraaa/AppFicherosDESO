using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services.Engines
{
    /// <summary>
    /// Sistema tipo Unix: BOOT | Superbloque | mapas de bits | tabla de i-nodos | datos.
    /// Cada fichero tiene un i-nodo con apuntadores directos e indirectos.
    /// </summary>
    public static class UnixEngine
    {
        private class UFile
        {
            public FsNode Node = null!;
            public int Inode;
            public List<long> Data = new();
            public long? Simple, Double, Triple;
            public List<long> DoubleL1 = new();
            public List<long> TripleL2 = new();
            public Dictionary<long, List<long>> TripleL1 = new(); // bloque L2 → sus bloques L1
            public Dictionary<long, List<long>> PtrContents = new();
            public int PointerBlocks => PtrContents.Count;
        }

        public static FsResult Run(Exercise ex)
        {
            var r = new FsResult { Kind = FsKind.Unix };
            var d = DiskInfo.Resolve(ex.Disk);
            r.Disk = d;
            r.Calcs.Add(d.Steps);
            r.Errors.AddRange(d.Errors);
            EngineCommon.ValidateTree(ex.Root, r);
            if (!r.Ok) return r;

            var p = ex.Unix;
            long total = d.TotalBlocks;
            long bs = d.BlockSize;
            int ptrBytes = Math.Max(1, p.PointerBits / 8);
            long P = bs * 8 / p.PointerBits;

            // --- i-nodo ---
            var inodeCalc = new CalcSection("I-nodos");
            int nPtr = p.DirectPointers + (p.HasSimple ? 1 : 0) + (p.HasDouble ? 1 : 0) + (p.HasTriple ? 1 : 0);
            double inodeSize;
            if (p.InodeSize.IsSet)
            {
                inodeSize = p.InodeSize.ToBytes(d.SectorSize, bs);
                inodeCalc.Add($"Tamaño del i-nodo = {Fmt.Bytes(inodeSize)}");
            }
            else
            {
                inodeSize = p.InodeInfoBytes + nPtr * p.PointerBits / 8.0;
                inodeCalc.Add($"Tamaño del i-nodo = info ({Fmt.N(p.InodeInfoBytes)} B) + {nPtr} apuntadores × {p.PointerBits} bits = {Fmt.N(inodeSize)} bytes");
            }
            if (inodeSize <= 0) { r.Errors.Add("El tamaño del i-nodo es 0: indica su tamaño o los bytes de información."); return r; }

            long numInodes = p.NumInodes;
            if (numInodes <= 0 && p.InodeTableSize.IsSet)
            {
                numInodes = (long)(p.InodeTableSize.ToBytes(d.SectorSize, bs) / inodeSize);
                inodeCalc.Add($"Nº de i-nodos = {Fmt.Bytes(p.InodeTableSize.ToBytes(d.SectorSize, bs))} / {Fmt.N(inodeSize)} B = {Fmt.N(numInodes)}");
            }
            else inodeCalc.Add($"Nº de i-nodos = {Fmt.N(numInodes)}");
            if (numInodes <= 0) { r.Errors.Add("Indica el nº de i-nodos o el tamaño de la tabla de i-nodos."); return r; }

            long tableBlocks = p.InodeTableSize.IsSet
                ? p.InodeTableSize.ToBlocks(d.SectorSize, bs)
                : (long)Math.Ceiling(numInodes * inodeSize / bs - 1e-9);
            inodeCalc.Add($"Tabla de i-nodos = ⌈{Fmt.N(numInodes)} × {Fmt.N(inodeSize)} B / {Fmt.N(bs)} B⌉ = {Fmt.N(tableBlocks)} bloques");
            double inodesPerBlock = bs / inodeSize;
            inodeCalc.Add($"I-nodos por bloque = {Fmt.N(bs)} / {Fmt.N(inodeSize)} = {inodesPerBlock:0.##}");

            // --- Estructura ---
            long boot = p.BootSize.ToBlocks(d.SectorSize, bs);
            long sb = p.SuperblockSize.ToBlocks(d.SectorSize, bs);
            long inodeBitmap = 0, blockBitmap = 0;
            var layoutCalc = new CalcSection("Estructura del disco");
            if (p.BootSize.IsSet && p.BootSize.Unit != QUnit.Bloques)
                layoutCalc.Add($"BOOT = ⌈{Fmt.Bytes(p.BootSize.ToBytes(d.SectorSize, bs))} / {Fmt.Bytes(bs)}⌉ = {boot} bloque(s)");
            if (p.SuperblockSize.IsSet && p.SuperblockSize.Unit != QUnit.Bloques)
                layoutCalc.Add($"Superbloque = ⌈{Fmt.Bytes(p.SuperblockSize.ToBytes(d.SectorSize, bs))} / {Fmt.Bytes(bs)}⌉ = {sb} bloque(s)");
            if (!p.NoBitmaps)
            {
                if (!p.SuperblockHasInodeBitmap)
                {
                    inodeBitmap = (long)Math.Ceiling(Math.Ceiling(numInodes / 8.0) / bs);
                    layoutCalc.Add($"Mapa de bits de i-nodos = {Fmt.N(numInodes)} bits = {Fmt.Bytes(Math.Ceiling(numInodes / 8.0))} → {inodeBitmap} bloque(s)");
                }
                if (!p.SuperblockHasBlockBitmap)
                {
                    blockBitmap = (long)Math.Ceiling(Math.Ceiling(total / 8.0) / bs);
                    layoutCalc.Add($"Mapa de bits de bloques = {Fmt.N(total)} bits = {Fmt.Bytes(Math.Ceiling(total / 8.0))} → {blockBitmap} bloque(s)");
                }
            }

            var L = new DiskLayout { TotalBlocks = total };
            long pos = 0;
            L.AddRegion("BOOT", pos, boot); pos += boot;
            string sbLabel = "Superbloque";
            if (!p.NoBitmaps && (p.SuperblockHasBlockBitmap || p.SuperblockHasInodeBitmap)) sbLabel += " (+ mapas de bits)";
            L.AddRegion(sbLabel, pos, sb); pos += sb;
            L.AddRegion("Mapa bits i-nodos", pos, inodeBitmap); pos += inodeBitmap;
            L.AddRegion("Mapa bits bloques", pos, blockBitmap); pos += blockBitmap;
            long tableStart = pos;
            L.AddRegion("Tabla de i-nodos", pos, tableBlocks); pos += tableBlocks;
            long firstData = pos;
            if (p.FirstDataBlock > 0)
            {
                if (p.FirstDataBlock < pos) r.Warnings.Add($"El primer bloque de datos indicado ({p.FirstDataBlock}) cae dentro de las zonas de sistema (acaban en {pos - 1}).");
                firstData = p.FirstDataBlock;
            }
            if (firstData >= total) { r.Errors.Add("Las zonas de sistema no caben en el disco."); return r; }
            r.Layout = L;

            if (boot > 0) layoutCalc.Add($"BOOT: bloques 0..{boot - 1}");
            foreach (var reg in L.Regions.Where(x => x.Label != "BOOT"))
                layoutCalc.Add($"{reg.Label}: bloques {reg.Start}..{reg.End}");
            layoutCalc.Add($"Datos: bloques {firstData}..{total - 1}");

            long InodeBlock(int ino) => tableStart + (long)Math.Floor((ino - p.FirstInode) * inodeSize / bs);

            // --- Asignación de i-nodos (en el orden del recorrido) ---
            var order = ex.Ordered().ToList();
            var files = new Dictionary<FsNode, UFile>();
            int nextIno = p.FirstInode;
            foreach (var n in order)
            {
                if (n.Kind == NodeKind.HardLink) continue;
                files[n] = new UFile { Node = n, Inode = nextIno++ };
            }
            if (files.Count > numInodes)
                r.Errors.Add($"Hay {files.Count} ficheros/directorios pero solo {numInodes} i-nodos.");

            // --- Bloques ---
            var alloc = new BlockAllocator(L, firstData);
            var fixeds = new Dictionary<FsNode, FixedBlocks>();
            foreach (var n in files.Keys)
            {
                var fb = FixedBlocks.Parse(n.Blocks, out var err);
                if (err != null) { r.Errors.Add($"{n.Path}: {err}"); continue; }
                if (fb != null)
                {
                    fixeds[n] = fb;
                    alloc.Reserve(fb.Expand(Math.Max(d.NodeBlocks(n), fb.Explicit.Count), !n.IsDirectory));
                }
            }
            if (!r.Ok) return r;

            var sizes = new CalcSection("Bloques que ocupa cada elemento");
            try
            {
                foreach (var n in order)
                {
                    if (!files.TryGetValue(n, out var f)) continue;
                    long count = d.NodeBlocks(n);
                    if (fixeds.TryGetValue(n, out var fb0) && fb0.Explicit.Count > 0 && n.Size <= 0 && n.Kind == NodeKind.File)
                        count = fb0.Explicit.Count;
                    var fixedList = fixeds.TryGetValue(n, out var fb) ? fb.Expand(count, !n.IsDirectory) : null;
                    AllocateFile(f, count, fixedList, alloc, p, P, r);
                    string line = d.NodeSizeExplanation(n);
                    if (f.PointerBlocks > 0) line += $" + {f.PointerBlocks} bloque(s) de apuntadores";
                    sizes.Add(line);
                }
            }
            catch (InvalidOperationException e) { r.Errors.Add(e.Message); }
            if (!r.Ok) return r;

            // Conflictos y rango
            var owner = new Dictionary<long, FsNode>();
            foreach (var f in files.Values)
                foreach (var b in f.Data.Concat(f.PtrContents.Keys))
                {
                    if (b < firstData || b >= total) r.Errors.Add($"{f.Node.Path}: el bloque {b} está fuera de la zona de datos ({firstData}..{total - 1}).");
                    if (owner.TryGetValue(b, out var o)) r.Errors.Add($"El bloque {b} lo usan a la vez {o.Path} y {f.Node.Path}.");
                    else owner[b] = f.Node;
                }
            if (!r.Ok) return r;

            UFile? FileOf(FsNode n) { var real = EngineCommon.Real(ex.Root, n); return real != null && files.TryGetValue(real, out var f) ? f : null; }
            string Ino(FsNode n) => FileOf(n)?.Inode.ToString() ?? "?";

            // --- Contenido de bloques ---
            foreach (var f in files.Values)
            {
                var n = f.Node;
                for (int i = 0; i < f.Data.Count; i++)
                {
                    long b = f.Data[i];
                    switch (n.Kind)
                    {
                        case NodeKind.Directory:
                        {
                            var bc = L.Put(b, BlockKind.Directory, n.IsRoot ? "/" : n.Path, n.Path);
                            if (i == 0)
                            {
                                if (p.DotEntries)
                                {
                                    bc.Rows.Add(new[] { Ino(n), "." });
                                    bc.Rows.Add(new[] { Ino(n.Parent ?? n), ".." });
                                }
                                foreach (var c in n.Children) bc.Rows.Add(new[] { Ino(c), c.Name });
                            }
                            break;
                        }
                        case NodeKind.SoftLink:
                            L.Put(b, BlockKind.Link, EngineCommon.FindTarget(ex.Root, n)?.Path ?? n.LinkTarget, n.Path).Note = $"enlace {n.Name}";
                            break;
                        default:
                        {
                            var bc = L.Put(b, BlockKind.Data, EngineCommon.SharedNames(ex.Root, n), n.Path);
                            if (d.RecordSize > 0 && d.RecordSize <= bs)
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
                foreach (var (pb, list) in f.PtrContents)
                {
                    var bc = L.Put(pb, BlockKind.Pointer, $"Apunt. {PtrKind(f, pb)} de {n.Name}", n.Path + "#ptr");
                    bc.Lines = EngineCommon.ShortList(list, 5, 1);
                }
            }
            r.Cells = EngineCommon.BuildCells(L);

            // --- Tabla de i-nodos ---
            var byIno = files.Values.ToDictionary(f => f.Inode);
            var cols = new List<InodeColumn>();
            long lastIno = p.FirstInode + numInodes - 1;
            int usedMax = files.Count == 0 ? p.FirstInode : files.Values.Max(f => f.Inode);
            long showUntil = numInodes <= usedMax - p.FirstInode + 5 ? lastIno : Math.Min(lastIno, usedMax + 2);
            for (long ino = p.FirstInode; ino <= showUntil; ino++)
                cols.Add(MakeColumn((int)ino, byIno.TryGetValue((int)ino, out var f) ? f : null, ex, p, d));
            if (showUntil < lastIno)
            {
                cols.Add(new InodeColumn { Number = -1, Names = "…" });
                cols.Add(MakeColumn((int)lastIno, null, ex, p, d));
            }
            r.Inodes = cols;

            // --- Cálculos ---
            r.Calcs.Add(inodeCalc);
            r.Calcs.Add(layoutCalc);
            r.Calcs.Add(sizes);

            var ptr = new CalcSection("Apuntadores y tamaño máximo de un fichero");
            ptr.Add($"Apuntadores por bloque = {Fmt.N(bs)} bytes / {ptrBytes} bytes ({p.PointerBits} bits) = {Fmt.N(P)}");
            var terms = new List<string> { $"{p.DirectPointers}" };
            double maxData = p.DirectPointers;
            double meta = 0;
            if (p.HasSimple) { terms.Add($"{P}"); maxData += P; meta += 1; }
            if (p.HasDouble) { terms.Add($"{P}²"); maxData += (double)P * P; meta += 1 + P; }
            if (p.HasTriple) { terms.Add($"{P}³"); maxData += (double)P * P * P; meta += 1 + P + (double)P * P; }
            ptr.Add($"Bloques de datos direccionables = {string.Join(" + ", terms)} = {Fmt.N(maxData)} bloques");
            ptr.Add($"Tamaño máximo (solo datos) = {Fmt.N(maxData)} × {Fmt.Bytes(bs)} = {Fmt.Bytes(maxData * bs)}");
            if (meta > 0)
                ptr.Add($"Contando también los bloques de apuntadores: {Fmt.N(maxData)} + {Fmt.N(meta)} = {Fmt.N(maxData + meta)} bloques en disco");
            double addressable = Math.Pow(2, p.PointerBits);
            long dataZone = total - firstData;
            ptr.Add($"Límite por el tamaño del apuntador: 2^{p.PointerBits} = {Fmt.N(addressable)} bloques");
            ptr.Add($"Límite por el disco: zona de datos = {Fmt.N(dataZone)} bloques (menos lo que ocupe el directorio /)");
            double real = Math.Min(maxData, Math.Min(addressable, dataZone - 1));
            ptr.Add($"→ El tamaño máximo real es el menor: {Fmt.N(real)} bloques = {Fmt.Bytes(real * bs)}");
            r.Calcs.Add(ptr);

            var maxFiles = new CalcSection("Nº máximo de ficheros");
            maxFiles.Add($"Un i-nodo por fichero o directorio → como mucho {Fmt.N(numInodes)} (contando el directorio /).");
            r.Calcs.Add(maxFiles);

            // Mapas de bits
            var bm = new CalcSection("Mapas de bits");
            var usedInodes = files.Values.Select(f => (long)f.Inode).ToList();
            bm.Add($"I-nodos ocupados (bit a 1): {EngineCommon.Ranges(usedInodes)}; el resto a 0.");
            var usedBlocks = new List<long>();
            foreach (var reg in L.Regions) for (long b = reg.Start; b <= reg.End && usedBlocks.Count < 5_000_000; b++) usedBlocks.Add(b);
            usedBlocks.AddRange(L.Blocks.Keys);
            bm.Add($"Bloques ocupados (bit a 1): {EngineCommon.Ranges(usedBlocks)}; el resto a 0.");
            if (numInodes <= 64)
                bm.Add("Mapa de i-nodos: " + string.Concat(Enumerable.Range(p.FirstInode, (int)numInodes).Select(i => byIno.ContainsKey(i) ? '1' : '0')));
            if (total <= 128)
            {
                var set = usedBlocks.ToHashSet();
                bm.Add("Mapa de bloques: " + string.Concat(Enumerable.Range(0, (int)total).Select(i => set.Contains(i) ? '1' : '0')));
            }
            r.Calcs.Add(bm);
            r.Calcs.Add(FatEngine.FreeSpace(d, total, L.UsedCount(), p.PointerBits));

            r.Access = (path, mode, n) => Access(ex, d, files, InodeBlock, P, path, mode, n);
            return r;
        }

        private static string PtrKind(UFile f, long b)
        {
            if (f.Simple == b) return "ind. simple";
            if (f.Double == b) return "ind. doble";
            if (f.Triple == b) return "ind. triple";
            if (f.DoubleL1.Contains(b)) return "2º nivel doble";
            if (f.TripleL2.Contains(b)) return "2º nivel triple";
            return "3er nivel triple";
        }

        private static void AllocateFile(UFile f, long count, List<long>? fixedList, BlockAllocator alloc, UnixParameters p, long P, FsResult r)
        {
            long Aux() => p.AuxPlacement == AuxPlacement.DesdeElFinal ? alloc.NextFromEnd() : alloc.Next();
            // Los bloques con la ruta de un enlace simbólico se tratan como bloques auxiliares
            bool isRoute = f.Node.Kind == NodeKind.SoftLink;
            long DataBlock(long k) => fixedList != null && k < fixedList.Count ? fixedList[(int)k] : (isRoute ? Aux() : alloc.Next());
            void Ptr(long block, long value)
            {
                if (!f.PtrContents.TryGetValue(block, out var l)) f.PtrContents[block] = l = new List<long>();
                l.Add(value);
            }

            long D = p.DirectPointers;
            long maxBlocks = D + (p.HasSimple ? P : 0) + (p.HasDouble ? P * P : 0) + (p.HasTriple ? P * P * P : 0);
            if (count > maxBlocks)
            {
                r.Errors.Add($"{f.Node.Path} necesita {count} bloques pero un i-nodo solo direcciona {maxBlocks}.");
                return;
            }

            for (long k = 0; k < count; k++)
            {
                if (k < D) { f.Data.Add(DataBlock(k)); continue; }
                long k2 = k - D;
                if (p.HasSimple)
                {
                    if (k2 < P)
                    {
                        f.Simple ??= Aux();
                        if (!f.PtrContents.ContainsKey(f.Simple.Value)) f.PtrContents[f.Simple.Value] = new List<long>();
                        var b = DataBlock(k); f.Data.Add(b); Ptr(f.Simple.Value, b);
                        continue;
                    }
                    k2 -= P;
                }
                if (p.HasDouble)
                {
                    if (k2 < P * P)
                    {
                        if (f.Double == null) { f.Double = Aux(); f.PtrContents[f.Double.Value] = new List<long>(); }
                        int i1 = (int)(k2 / P);
                        if (f.DoubleL1.Count <= i1) { var l1 = Aux(); f.DoubleL1.Add(l1); f.PtrContents[l1] = new List<long>(); Ptr(f.Double.Value, l1); }
                        var b = DataBlock(k); f.Data.Add(b); Ptr(f.DoubleL1[i1], b);
                        continue;
                    }
                    k2 -= P * P;
                }
                if (p.HasTriple)
                {
                    if (f.Triple == null) { f.Triple = Aux(); f.PtrContents[f.Triple.Value] = new List<long>(); }
                    int i2 = (int)(k2 / (P * P));
                    if (f.TripleL2.Count <= i2) { var l2 = Aux(); f.TripleL2.Add(l2); f.PtrContents[l2] = new List<long>(); f.TripleL1[l2] = new List<long>(); Ptr(f.Triple.Value, l2); }
                    var L2 = f.TripleL2[i2];
                    int i1 = (int)((k2 / P) % P);
                    if (f.TripleL1[L2].Count <= i1) { var l1 = Aux(); f.TripleL1[L2].Add(l1); f.PtrContents[l1] = new List<long>(); Ptr(L2, l1); }
                    var b = DataBlock(k); f.Data.Add(b); Ptr(f.TripleL1[L2][i1], b);
                }
            }
        }

        private static InodeColumn MakeColumn(int ino, UFile? f, Exercise ex, UnixParameters p, DiskInfo d)
        {
            var col = new InodeColumn { Number = ino, Used = f != null };
            for (int i = 0; i < p.DirectPointers; i++)
                col.Slots.Add(new InodeSlot { Label = $"{i}", Value = f != null && i < f.Data.Count ? f.Data[i].ToString() : "" });
            if (p.HasSimple) col.Slots.Add(new InodeSlot { Label = "IS", Value = f?.Simple?.ToString() ?? "" });
            if (p.HasDouble) col.Slots.Add(new InodeSlot { Label = "ID", Value = f?.Double?.ToString() ?? "" });
            if (p.HasTriple) col.Slots.Add(new InodeSlot { Label = "IT", Value = f?.Triple?.ToString() ?? "" });
            if (f != null)
            {
                col.Names = f.Node.IsRoot ? "/" : EngineCommon.SharedNames(ex.Root, f.Node);
                col.Type = f.Node.Kind switch { NodeKind.Directory => "DIR", NodeKind.SoftLink => "LINK", _ => "DAT" };
                col.Links = 1 + ex.Root.BreadthFirst().Count(n => n.Kind == NodeKind.HardLink && EngineCommon.Real(ex.Root, n) == f.Node);
                col.SizeText = f.Node.Kind == NodeKind.File && f.Node.Size > 0 ? Fmt.Bytes(d.NodeBytes(f.Node)) : $"{f.Data.Count} bloq.";
            }
            return col;
        }

        private static List<AccessStep> Access(Exercise ex, DiskInfo d, Dictionary<FsNode, UFile> files,
            Func<int, long> inodeBlock, long P, string path, AccessMode mode, long n)
        {
            var steps = new List<AccessStep>();
            var errors = new List<string>();
            var p = ex.Unix;
            void Disk(string t) => steps.Add(new AccessStep { Number = steps.Count(s => s.IsDiskAccess) + 1, Text = t });
            void Note(string t) => steps.Add(new AccessStep { Text = t, IsDiskAccess = false });
            UFile? FileOf(FsNode x) { var real = EngineCommon.Real(ex.Root, x); return real != null && files.TryGetValue(real, out var f) ? f : null; }
            string First(FsNode x) { var f = FileOf(x); return f != null && f.Data.Count > 0 ? f.Data[0].ToString() : "?"; }
            void ReadInode(FsNode x, string name)
            {
                var f = FileOf(x);
                if (f == null) return;
                Disk($"i-nodo {f.Inode} de {name} (B{inodeBlock(f.Inode)})");
            }

            var target = EngineCommon.WalkPath(ex.Root, path,
                onRoot: () => { ReadInode(ex.Root, "/"); Disk($"Bloque del directorio / (B{First(ex.Root)})"); },
                onLookup: c => ReadInode(c, c.Name),
                onDirData: dir => Disk($"Bloque del directorio {dir.Path} (B{First(dir)})"),
                onLinkData: link => Disk($"Bloque de {link.Name} (B{First(link)}) → contiene la ruta {EngineCommon.FindTarget(ex.Root, link)?.Path}"),
                errors);

            if (target == null) { foreach (var e in errors) Note("⚠ " + e); return steps; }
            var file = FileOf(target);
            if (file == null) return steps;
            if (target.IsRoot) { }
            if (target.IsDirectory && mode != AccessMode.Completo)
            {
                Disk($"Bloque del directorio {target.Path} (B{First(target)})");
                return steps;
            }

            var logical = EngineCommon.LogicalBlocks(d, file.Data.Count, mode, n, out var expl);
            Note(expl);
            var readPtr = new HashSet<long>();
            void ReadPtr(long b, string what) { if (readPtr.Add(b)) Disk($"Bloque de apuntadores {what} (B{b})"); }

            long D = p.DirectPointers;
            foreach (var k in logical)
            {
                long k2 = k - D;
                string where;
                if (k < D) where = $"apuntador directo {k}";
                else if (p.HasSimple && k2 < P)
                {
                    ReadPtr(file.Simple!.Value, "indirecto simple");
                    where = $"indirecto simple, posición {k2}";
                }
                else
                {
                    if (p.HasSimple) k2 -= P;
                    if (p.HasDouble && k2 < P * P)
                    {
                        ReadPtr(file.Double!.Value, "indirecto doble");
                        long i1 = k2 / P;
                        ReadPtr(file.DoubleL1[(int)i1], "de 2º nivel del doble");
                        where = $"indirecto doble [{i1}][{k2 % P}]";
                    }
                    else
                    {
                        if (p.HasDouble) k2 -= P * P;
                        ReadPtr(file.Triple!.Value, "indirecto triple");
                        long i2 = k2 / (P * P), i1 = (k2 / P) % P;
                        var l2 = file.TripleL2[(int)i2];
                        ReadPtr(l2, "de 2º nivel del triple");
                        ReadPtr(file.TripleL1[l2][(int)i1], "de 3er nivel del triple");
                        where = $"indirecto triple [{i2}][{i1}][{k2 % P}]";
                    }
                }
                Disk($"{k + 1}º bloque de datos de {target.Name} (B{file.Data[(int)k]}) — {where}");
            }
            return steps;
        }
    }
}
