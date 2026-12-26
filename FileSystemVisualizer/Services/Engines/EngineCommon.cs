using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services.Engines
{
    public enum AccessMode
    {
        Registro,   // registro lógico nº N (empezando en 1)
        Byte,       // byte N (desplazamiento desde 0)
        Completo    // recorrer el fichero entero
    }

    /// <summary>Resultado de simular un sistema de ficheros sobre el ejercicio.</summary>
    public class FsResult
    {
        public FsKind Kind { get; set; }
        public DiskInfo Disk { get; set; } = null!;
        public DiskLayout Layout { get; set; } = new();
        public List<CalcSection> Calcs { get; } = new();
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public List<DiskCell> Cells { get; set; } = new();
        public List<FatCell> FatCells { get; set; } = new();
        public List<InodeColumn> Inodes { get; set; } = new();
        public List<MftRow> Mft { get; set; } = new();
        public Func<string, AccessMode, long, List<AccessStep>>? Access { get; set; }
        public bool Ok => Errors.Count == 0;
    }

    /// <summary>Lista de bloques fijada por el enunciado.</summary>
    public class FixedBlocks
    {
        public long? Start { get; set; }
        public List<long> Explicit { get; } = new();

        public static FixedBlocks? Parse(string text, out string? error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(text)) return null;
            var fb = new FixedBlocks();
            var parts = text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1 && !parts[0].Contains('-'))
            {
                if (long.TryParse(parts[0], out var s)) { fb.Start = s; return fb; }
                error = $"Bloque no válido: '{text}'";
                return null;
            }
            foreach (var p in parts)
            {
                var r = p.Split('-', StringSplitOptions.RemoveEmptyEntries);
                if (r.Length == 1 && long.TryParse(r[0], out var one)) fb.Explicit.Add(one);
                else if (r.Length == 2 && long.TryParse(r[0], out var a) && long.TryParse(r[1], out var b) && b >= a)
                {
                    if (b - a > 5_000_000) { error = $"Rango demasiado grande: '{p}'"; return null; }
                    for (long i = a; i <= b; i++) fb.Explicit.Add(i);
                }
                else { error = $"Bloques no válidos: '{p}' (usa 60  ó  60-70, 80)"; return null; }
            }
            return fb;
        }

        /// <summary>Bloques concretos para un fichero de n bloques (null si hay que pedir más al asignador).</summary>
        /// <param name="contiguous">Si es false (directorios), con un bloque inicial solo se fija ese bloque.</param>
        public List<long> Expand(long n, bool contiguous = true)
        {
            if (Start.HasValue)
            {
                var l = new List<long>();
                if (!contiguous) { if (n > 0) l.Add(Start.Value); return l; }
                for (long i = 0; i < n; i++) l.Add(Start.Value + i);
                return l;
            }
            return Explicit.Take((int)Math.Min(n, Explicit.Count)).ToList();
        }
    }

    /// <summary>Asignador de bloques libres: de menor a mayor, o desde el final del disco.</summary>
    public class BlockAllocator
    {
        private readonly DiskLayout _layout;
        private readonly HashSet<long> _reserved = new();
        private long _cursor;
        private long _top;

        public BlockAllocator(DiskLayout layout, long firstDataBlock)
        {
            _layout = layout;
            _cursor = firstDataBlock;
            _top = layout.TotalBlocks - 1;
        }

        public long FirstDataBlock { get; set; }

        /// <summary>Reserva bloques fijados por el enunciado para que el asignador automático no los use.</summary>
        public void Reserve(IEnumerable<long> blocks)
        {
            foreach (var b in blocks) _reserved.Add(b);
        }

        public void Release(long b) => _reserved.Remove(b);

        private bool IsFree(long b) => !_reserved.Contains(b) && !_layout.IsUsed(b);

        public long Next()
        {
            while (_cursor < _layout.TotalBlocks && !IsFree(_cursor)) _cursor++;
            if (_cursor >= _layout.TotalBlocks) throw new InvalidOperationException("No quedan bloques libres en el disco.");
            var b = _cursor++;
            _reserved.Add(b);
            return b;
        }

        public long NextFromEnd()
        {
            while (_top >= 0 && !IsFree(_top)) _top--;
            if (_top < 0) throw new InvalidOperationException("No quedan bloques libres en el disco.");
            var b = _top--;
            _reserved.Add(b);
            return b;
        }
    }

    public static class EngineCommon
    {
        /// <summary>Busca el nodo al que apunta un enlace: ruta absoluta o nombre.</summary>
        public static FsNode? FindTarget(FsNode root, FsNode link)
        {
            var t = link.LinkTarget.Trim();
            if (t.Length == 0) return null;
            if (t.StartsWith("/")) return FindPath(root, t);
            return root.BreadthFirst().FirstOrDefault(n => n != link && n.Name == t);
        }

        public static FsNode? FindPath(FsNode root, string path)
        {
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var cur = root;
            foreach (var p in parts)
            {
                cur = cur.Children.FirstOrDefault(c => c.Name == p);
                if (cur == null) return null;
            }
            return cur;
        }

        /// <summary>Nodo "real" detrás de un enlace duro (sigue cadenas de enlaces duros).</summary>
        public static FsNode? Real(FsNode root, FsNode n)
        {
            var seen = new HashSet<FsNode>();
            var cur = n;
            while (cur.Kind == NodeKind.HardLink)
            {
                if (!seen.Add(cur)) return null;
                cur = FindTarget(root, cur)!;
                if (cur == null) return null;
            }
            return cur;
        }

        /// <summary>Todos los nombres que comparten los datos de un nodo real (p. ej. "A/C").</summary>
        public static string SharedNames(FsNode root, FsNode real)
        {
            var names = new List<string> { real.Name };
            foreach (var n in root.BreadthFirst())
                if (n.Kind == NodeKind.HardLink && Real(root, n) == real && !names.Contains(n.Name))
                    names.Add(n.Name);
            return string.Join("/", names);
        }

        public static void ValidateTree(FsNode root, FsResult r)
        {
            foreach (var n in root.DescendantsAndSelf())
            {
                if (n.IsRoot) continue;
                if (string.IsNullOrWhiteSpace(n.Name)) r.Errors.Add($"Hay un elemento sin nombre dentro de {n.Parent!.Path}.");
                if (n.Parent != null && n.Parent.Children.Count(c => c.Name == n.Name) > 1)
                    r.Warnings.Add($"Nombre repetido en {n.Parent.Path}: {n.Name}");
                if (n.IsLink)
                {
                    var t = FindTarget(root, n);
                    if (t == null) r.Errors.Add($"El enlace {n.Path} apunta a '{n.LinkTarget}', que no existe.");
                    else if (n.Kind == NodeKind.HardLink && Real(root, n) == null) r.Errors.Add($"Ciclo de enlaces duros en {n.Path}.");
                    else if (n.Kind == NodeKind.HardLink && Real(root, n)!.IsDirectory) r.Warnings.Add($"{n.Path}: enlace duro a un directorio (normalmente no se permite).");
                }
                if (n.Children.Count > 0 && !n.IsDirectory) r.Errors.Add($"{n.Path} tiene hijos pero no es un directorio.");
            }
        }

        public static string NodeTypeShort(FsNode n, FsNode root)
        {
            var real = n.Kind == NodeKind.HardLink ? Real(root, n) ?? n : n;
            return real.Kind switch
            {
                NodeKind.Directory => "DIR",
                NodeKind.SoftLink => "LINK",
                _ => "DAT"
            };
        }

        /// <summary>Resume una lista de números en rangos: 6-13, 20.</summary>
        public static string Ranges(IEnumerable<long> values)
        {
            var list = values.OrderBy(v => v).ToList();
            if (list.Count == 0) return "-";
            var parts = new List<string>();
            long s = list[0], prev = list[0];
            for (int i = 1; i <= list.Count; i++)
            {
                if (i < list.Count && list[i] == prev + 1) { prev = list[i]; continue; }
                parts.Add(s == prev ? $"{s}" : $"{s}-{prev}");
                if (i < list.Count) { s = list[i]; prev = list[i]; }
            }
            return string.Join(", ", parts);
        }

        /// <summary>Recorta listas largas de apuntadores: 10, 11, 12, …, 525.</summary>
        public static List<string> ShortList(List<long> values, int head = 4, int tail = 1)
        {
            if (values.Count <= head + tail + 1) return values.Select(v => v.ToString()).ToList();
            var l = values.Take(head).Select(v => v.ToString()).ToList();
            l.Add("…");
            l.AddRange(values.Skip(values.Count - tail).Select(v => v.ToString()));
            return l;
        }

        /// <summary>
        /// Convierte el disco disperso en la fila de celdas del dibujo, comprimiendo con "..."
        /// los tramos largos de un mismo fichero y los huecos libres.
        /// </summary>
        public static List<DiskCell> BuildCells(DiskLayout layout, int maxRun = 5)
        {
            var cells = new List<DiskCell>();
            long total = layout.TotalBlocks;
            var regions = layout.Regions.OrderBy(r => r.Start).ToList();
            var blocks = layout.Blocks;

            // Puntos de interés ordenados
            var keys = new SortedSet<long>(blocks.Keys);
            long pos = 0;
            int ri = 0;
            using var it = keys.GetEnumerator();
            bool hasKey = it.MoveNext();

            while (pos < total)
            {
                // Región de sistema que empieza aquí
                if (ri < regions.Count && regions[ri].Start <= pos)
                {
                    var r = regions[ri++];
                    if (r.End < pos) continue;
                    cells.Add(new DiskCell
                    {
                        Kind = BlockKind.Region,
                        Title = r.Label,
                        Footer = r.Count == 1 ? $"{r.Start}" : $"{r.Start}..{r.End}"
                    });
                    pos = r.End + 1;
                    while (hasKey && it.Current < pos) hasKey = it.MoveNext();
                    continue;
                }

                long nextRegion = ri < regions.Count ? regions[ri].Start : long.MaxValue;
                long nextKey = hasKey ? it.Current : long.MaxValue;
                long next = Math.Min(nextRegion, nextKey);

                if (next > pos)
                {
                    // Hueco libre [pos, next-1]
                    long end = Math.Min(next, total) - 1;
                    long len = end - pos + 1;
                    if (len <= 2)
                        for (long b = pos; b <= end; b++) cells.Add(new DiskCell { Kind = BlockKind.Free, Footer = $"{b}" });
                    else
                    {
                        cells.Add(new DiskCell { Kind = BlockKind.Free, Footer = $"{pos}" });
                        cells.Add(new DiskCell { Kind = BlockKind.Ellipsis, Title = "…", Footer = "" });
                        cells.Add(new DiskCell { Kind = BlockKind.Free, Footer = $"{end}" });
                    }
                    pos = end + 1;
                    continue;
                }

                // Tramo de bloques usados consecutivos del mismo dueño y tipo simple
                var first = blocks[pos];
                var run = new List<BlockContent> { first };
                long p2 = pos + 1;
                if (first.Kind == BlockKind.Data)
                {
                    while (p2 < total && p2 < nextRegion && blocks.TryGetValue(p2, out var bc)
                           && bc.Kind == BlockKind.Data && bc.Owner == first.Owner)
                    {
                        run.Add(bc);
                        p2++;
                    }
                }

                if (run.Count > maxRun)
                {
                    cells.Add(ToCell(run[0]));
                    cells.Add(ToCell(run[1]));
                    cells.Add(new DiskCell { Kind = BlockKind.Ellipsis, Title = "…", Footer = "" });
                    cells.Add(ToCell(run[^1]));
                }
                else
                {
                    foreach (var bc in run) cells.Add(ToCell(bc));
                }

                pos = p2;
                while (hasKey && it.Current < pos) hasKey = it.MoveNext();
            }
            return cells;
        }

        private static DiskCell ToCell(BlockContent bc) => new()
        {
            Kind = bc.Kind,
            Owner = bc.Owner,
            Title = bc.Label,
            Footer = bc.Index.ToString(),
            Note = bc.Note,
            Rows = bc.Rows,
            Lines = bc.Lines
        };

        /// <summary>
        /// Recorre una ruta como lo haría el sistema operativo, avisando de cada lectura:
        /// onRoot (empezar en /), onLookup (entrada/i-nodo del hijo), onDirData (leer el directorio),
        /// onLinkData (leer la ruta de un enlace simbólico; después se vuelve a empezar desde /).
        /// </summary>
        public static FsNode? WalkPath(FsNode root, string path, Action onRoot, Action<FsNode> onLookup,
            Action<FsNode> onDirData, Action<FsNode> onLinkData, List<string> errors, int depth = 0)
        {
            if (depth > 16) { errors.Add("Demasiados enlaces simbólicos encadenados (¿ciclo?)."); return null; }
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            onRoot();
            var cur = root;
            for (int i = 0; i < parts.Length; i++)
            {
                var child = cur.Children.FirstOrDefault(c => c.Name == parts[i]);
                if (child == null) { errors.Add($"No existe '{parts[i]}' dentro de {cur.Path}."); return null; }
                onLookup(child);
                if (child.Kind == NodeKind.SoftLink)
                {
                    var target = FindTarget(root, child);
                    if (target == null) { errors.Add($"El enlace {child.Path} no apunta a nada."); return null; }
                    onLinkData(child);
                    var rest = string.Join("/", parts.Skip(i + 1));
                    var newPath = target.Path + (rest.Length > 0 ? "/" + rest : "");
                    return WalkPath(root, newPath, onRoot, onLookup, onDirData, onLinkData, errors, depth + 1);
                }
                var real = Real(root, child);
                if (real == null) { errors.Add($"Enlace roto: {child.Path}."); return null; }
                if (i < parts.Length - 1)
                {
                    if (!real.IsDirectory) { errors.Add($"{child.Path} no es un directorio."); return null; }
                    onDirData(real);
                }
                cur = real;
            }
            return cur;
        }

        /// <summary>Bloques del fichero que contienen un registro/byte, o todos.</summary>
        public static List<long> LogicalBlocks(DiskInfo d, long fileBlocks, AccessMode mode, long n, out string explanation)
        {
            explanation = "";
            var res = new List<long>();
            if (fileBlocks <= 0) { explanation = "El fichero no tiene bloques de datos."; return res; }
            switch (mode)
            {
                case AccessMode.Completo:
                    for (long i = 0; i < fileBlocks; i++) res.Add(i);
                    explanation = $"Hay que leer los {fileBlocks} bloques de datos del fichero.";
                    break;
                case AccessMode.Byte:
                {
                    long k = n / d.BlockSize;
                    explanation = $"Byte {Fmt.N(n)} → ⌊{Fmt.N(n)} / {Fmt.N(d.BlockSize)}⌋ = {k} → bloque nº {k + 1} del fichero.";
                    res.Add(k);
                    break;
                }
                default:
                {
                    long rs = d.RecordSize > 0 ? d.RecordSize : d.BlockSize;
                    long firstByte = (n - 1) * rs, lastByte = n * rs - 1;
                    long k1 = firstByte / d.BlockSize, k2 = lastByte / d.BlockSize;
                    if (k1 == k2)
                        explanation = $"RL {n}: bytes {Fmt.N(firstByte)}-{Fmt.N(lastByte)} → ⌊{Fmt.N(firstByte)} / {Fmt.N(d.BlockSize)}⌋ = {k1} → bloque nº {k1 + 1} del fichero ({d.RecordsPerBlock:0.##} RRLL por bloque).";
                    else
                        explanation = $"RL {n}: bytes {Fmt.N(firstByte)}-{Fmt.N(lastByte)} → bloques nº {k1 + 1} a {k2 + 1} del fichero.";
                    for (long k = k1; k <= k2; k++) res.Add(k);
                    break;
                }
            }
            if (res.Any(k => k >= fileBlocks))
            {
                explanation += $"  ⚠ El fichero solo tiene {fileBlocks} bloques.";
                res = res.Where(k => k < fileBlocks).ToList();
            }
            return res;
        }
    }
}
