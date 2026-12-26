namespace FileSystemVisualizer.Models.Core
{
    public enum BlockKind
    {
        Free,
        Region,     // Boot, FAT, superbloque, mapas de bits, tabla de i-nodos, MFT...
        Directory,
        Data,
        Link,       // bloque con la ruta de un enlace simbólico
        Pointer,    // bloque de apuntadores (Unix)
        Ellipsis    // marcador "..." de la vista comprimida
    }

    /// <summary>Contenido de un bloque concreto del disco.</summary>
    public class BlockContent
    {
        public long Index { get; set; }
        public BlockKind Kind { get; set; }
        /// <summary>Texto principal: nombre del fichero ("A/C"), ruta del enlace, tipo de región...</summary>
        public string Label { get; set; } = "";
        /// <summary>Identificador del dueño para agrupar bloques contiguos del mismo fichero.</summary>
        public string Owner { get; set; } = "";
        /// <summary>Filas de una tabla de directorio (FAT: nombre/tipo/bloque, Unix: i-nodo/nombre).</summary>
        public List<string[]> Rows { get; set; } = new();
        /// <summary>Líneas sueltas (bloques de apuntadores).</summary>
        public List<string> Lines { get; set; } = new();
        /// <summary>Texto secundario (p. ej. "RRLL 1-8").</summary>
        public string Note { get; set; } = "";
    }

    public class DiskRegion
    {
        public long Start { get; set; }
        public long End { get; set; }
        public string Label { get; set; } = "";
        public long Count => End - Start + 1;
    }

    /// <summary>Disco disperso: solo guarda las regiones de sistema y los bloques usados.</summary>
    public class DiskLayout
    {
        public long TotalBlocks { get; set; }
        public List<DiskRegion> Regions { get; } = new();
        public SortedDictionary<long, BlockContent> Blocks { get; } = new();

        public bool IsRegion(long b) => Regions.Any(r => b >= r.Start && b <= r.End);
        public bool IsUsed(long b) => Blocks.ContainsKey(b) || IsRegion(b);

        public void AddRegion(string label, long start, long count)
        {
            if (count <= 0) return;
            Regions.Add(new DiskRegion { Label = label, Start = start, End = start + count - 1 });
        }

        public BlockContent Put(long index, BlockKind kind, string label, string owner = "")
        {
            var bc = new BlockContent { Index = index, Kind = kind, Label = label, Owner = owner };
            Blocks[index] = bc;
            return bc;
        }

        public long UsedCount()
            => Regions.Sum(r => r.Count) + Blocks.Count;
    }

    /// <summary>Una celda del dibujo del disco (ya comprimido con "...").</summary>
    public class DiskCell
    {
        public BlockKind Kind { get; set; }
        public string Owner { get; set; } = "";
        public string Title { get; set; } = "";
        public string Footer { get; set; } = "";
        public string Note { get; set; } = "";
        public List<string[]> Rows { get; set; } = new();
        public List<string> Lines { get; set; } = new();
        public bool HasRows => Rows.Count > 0;
        public bool HasLines => Lines.Count > 0;
        public int ColumnCount => Rows.Count == 0 ? 0 : Rows.Max(r => r.Length);
    }

    /// <summary>Una casilla de la tabla FAT (valor arriba, índice abajo).</summary>
    public class FatCell
    {
        public string Value { get; set; } = "";
        public string Index { get; set; } = "";
        public bool Reserved { get; set; }
        public bool Free { get; set; }
        public bool Ellipsis { get; set; }
    }

    /// <summary>Columna de la tabla de i-nodos.</summary>
    public class InodeColumn
    {
        public int Number { get; set; }
        public string Names { get; set; } = "";
        public string Type { get; set; } = "";
        public string SizeText { get; set; } = "";
        public int Links { get; set; }
        /// <summary>Casillas: directos, luego simple, doble y triple.</summary>
        public List<InodeSlot> Slots { get; set; } = new();
        public bool Used { get; set; }
    }

    public class InodeSlot
    {
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
    }

    /// <summary>Fila de la MFT.</summary>
    public class MftRow
    {
        public string Entry { get; set; } = "";
        public string Header { get; set; } = "";
        public string StdInfo { get; set; } = "";
        public string FileName { get; set; } = "";
        public string Security { get; set; } = "";
        public List<string> Data { get; set; } = new();
        public bool System { get; set; }
        public bool Ellipsis { get; set; }
        public string DataText => string.Join("  |  ", Data);
    }

    /// <summary>Apartado de la pestaña de cálculos.</summary>
    public class CalcSection
    {
        public string Title { get; set; } = "";
        public List<string> Lines { get; set; } = new();
        public CalcSection(string title) { Title = title; }
        public CalcSection Add(string line) { Lines.Add(line); return this; }
    }

    public class AccessStep
    {
        public int Number { get; set; }
        public string Text { get; set; } = "";
        /// <summary>true si cuenta como acceso a disco.</summary>
        public bool IsDiskAccess { get; set; } = true;
    }
}
