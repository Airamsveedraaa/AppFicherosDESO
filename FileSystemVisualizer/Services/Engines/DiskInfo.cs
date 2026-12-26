using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services.Engines
{
    /// <summary>Datos del disco ya resueltos (lo que falta se deduce de lo que da el enunciado).</summary>
    public class DiskInfo
    {
        public long CapacityBytes { get; private set; }
        public long SectorSize { get; private set; }
        public long TotalSectors { get; private set; }
        public long BlockSize { get; private set; }
        public long TotalBlocks { get; private set; }
        public long RecordSize { get; private set; }
        public double RecordsPerBlock => RecordSize > 0 ? (double)BlockSize / RecordSize : 1;
        public CalcSection Steps { get; } = new("Disco");
        public List<string> Errors { get; } = new();

        public static DiskInfo Resolve(DiskParameters p)
        {
            var d = new DiskInfo();
            var s = d.Steps;

            long geomSectors = (long)p.Heads * p.Cylinders * p.SectorsPerTrack;
            if (geomSectors > 0)
                s.Add($"Nº de sectores = {p.Heads} caras × {p.Cylinders} cilindros × {p.SectorsPerTrack} sectores/pista = {Fmt.N(geomSectors)} sectores");
            else if (p.TotalSectors > 0)
                geomSectors = p.TotalSectors;

            d.CapacityBytes = (long)p.Capacity.ToBytes();
            d.SectorSize = (long)p.SectorSize.ToBytes();

            if (d.CapacityBytes == 0 && geomSectors > 0 && d.SectorSize > 0)
            {
                d.CapacityBytes = geomSectors * d.SectorSize;
                s.Add($"Capacidad = {Fmt.N(geomSectors)} sectores × {Fmt.Bytes(d.SectorSize)} = {Fmt.Bytes(d.CapacityBytes)}");
            }
            else if (d.CapacityBytes > 0)
            {
                s.Add($"Capacidad del disco = {Fmt.Bytes(d.CapacityBytes)}");
            }

            if (d.SectorSize == 0 && d.CapacityBytes > 0 && geomSectors > 0)
            {
                d.SectorSize = d.CapacityBytes / geomSectors;
                s.Add($"Tamaño de sector = {Fmt.Bytes(d.CapacityBytes)} / {Fmt.N(geomSectors)} sectores = {Fmt.Bytes(d.SectorSize)}");
            }
            if (d.SectorSize > 0) d.TotalSectors = geomSectors > 0 ? geomSectors : (d.CapacityBytes > 0 ? d.CapacityBytes / d.SectorSize : 0);

            switch (p.BlockMode)
            {
                case BlockSizeMode.Directo:
                    d.BlockSize = (long)p.BlockSize.ToBytes(d.SectorSize);
                    s.Add($"Tamaño de bloque = {Fmt.Bytes(d.BlockSize)}");
                    break;
                case BlockSizeMode.MultiploSector:
                    if (d.SectorSize <= 0) { d.Errors.Add("Falta el tamaño de sector para calcular el bloque."); break; }
                    d.BlockSize = d.SectorSize * p.SectorsPerBlock;
                    s.Add($"Tamaño de bloque = {p.SectorsPerBlock} × {Fmt.Bytes(d.SectorSize)} = {Fmt.Bytes(d.BlockSize)}");
                    break;
                case BlockSizeMode.DesdeNumeroBloques:
                    if (p.TotalBlocks <= 0 || d.CapacityBytes <= 0) { d.Errors.Add("Faltan la capacidad o el nº de bloques para calcular el bloque."); break; }
                    d.BlockSize = d.CapacityBytes / p.TotalBlocks;
                    s.Add($"Tamaño de bloque = {Fmt.Bytes(d.CapacityBytes)} / {Fmt.N(p.TotalBlocks)} bloques = {Fmt.Bytes(d.BlockSize)}");
                    break;
            }

            if (d.BlockSize <= 0)
            {
                d.Errors.Add("No se puede determinar el tamaño de bloque.");
                return d;
            }

            if (p.BlockMode == BlockSizeMode.DesdeNumeroBloques)
                d.TotalBlocks = p.TotalBlocks;
            else if (p.TotalBlocks > 0)
                d.TotalBlocks = p.TotalBlocks;
            else if (d.CapacityBytes > 0)
                d.TotalBlocks = d.CapacityBytes / d.BlockSize;

            if (d.TotalBlocks > 0 && p.BlockMode != BlockSizeMode.DesdeNumeroBloques && p.TotalBlocks == 0)
                s.Add($"Nº de bloques = {Fmt.Bytes(d.CapacityBytes)} / {Fmt.Bytes(d.BlockSize)} = {Fmt.N(d.TotalBlocks)} bloques (del 0 al {Fmt.N(d.TotalBlocks - 1)})");
            else if (d.TotalBlocks > 0)
                s.Add($"Nº de bloques = {Fmt.N(d.TotalBlocks)} (del 0 al {Fmt.N(d.TotalBlocks - 1)})");

            if (d.CapacityBytes == 0 && d.TotalBlocks > 0)
            {
                d.CapacityBytes = d.TotalBlocks * d.BlockSize;
                s.Add($"Capacidad = {Fmt.N(d.TotalBlocks)} × {Fmt.Bytes(d.BlockSize)} = {Fmt.Bytes(d.CapacityBytes)}");
            }

            if (d.TotalBlocks <= 0) d.Errors.Add("No se puede determinar el nº de bloques del disco (indica la capacidad o el nº de bloques).");

            d.RecordSize = (long)p.RecordSize.ToBytes(d.SectorSize, d.BlockSize);
            if (d.RecordSize > 0)
            {
                if (d.RecordSize <= d.BlockSize)
                    s.Add($"Registros lógicos por bloque = {Fmt.Bytes(d.BlockSize)} / {Fmt.Bytes(d.RecordSize)} = {d.RecordsPerBlock:0.##} RRLL/bloque");
                else
                    s.Add($"Cada registro lógico ({Fmt.Bytes(d.RecordSize)}) ocupa {d.RecordSize / (double)d.BlockSize:0.##} bloques");
            }
            return d;
        }

        /// <summary>Tamaño de un nodo en bytes según su unidad.</summary>
        public double NodeBytes(FsNode n) => n.SizeUnit switch
        {
            SizeUnit.Registros => n.Size * (RecordSize > 0 ? RecordSize : BlockSize),
            SizeUnit.Bytes => n.Size,
            SizeUnit.KB => n.Size * 1024,
            SizeUnit.MB => n.Size * 1024 * 1024,
            SizeUnit.Bloques => n.Size * BlockSize,
            _ => n.Size
        };

        /// <summary>Bloques de datos de un nodo (directorios y enlaces simbólicos: 1 por defecto).</summary>
        public long NodeBlocks(FsNode n)
        {
            if (n.Kind == NodeKind.SoftLink) return 1;
            if (n.Size <= 0) return n.Kind == NodeKind.Directory ? 1 : 0;
            if (n.SizeUnit == SizeUnit.Bloques) return (long)Math.Ceiling(n.Size);
            return (long)Math.Ceiling(NodeBytes(n) / BlockSize - 1e-9);
        }

        public string NodeSizeExplanation(FsNode n)
        {
            if (n.Kind == NodeKind.SoftLink) return $"{n.Name}: enlace simbólico → 1 bloque con la ruta";
            if (n.Size <= 0) return n.Kind == NodeKind.Directory ? $"{n.Name}: directorio → 1 bloque" : $"{n.Name}: vacío → 0 bloques";
            long blocks = NodeBlocks(n);
            if (n.SizeUnit == SizeUnit.Bloques) return $"{n.Name}: {blocks} bloques";
            if (n.SizeUnit == SizeUnit.Registros && RecordSize > 0)
                return $"{n.Name}: {n.Size:0.##} RRLL × {Fmt.Bytes(RecordSize)} = {Fmt.Bytes((long)NodeBytes(n))} → ⌈{Fmt.Bytes((long)NodeBytes(n))} / {Fmt.Bytes(BlockSize)}⌉ = {blocks} bloques";
            return $"{n.Name}: ⌈{Fmt.Bytes((long)NodeBytes(n))} / {Fmt.Bytes(BlockSize)}⌉ = {blocks} bloques";
        }
    }

    public static class Fmt
    {
        public static string N(long v) => v.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
        public static string N(double v) => v.ToString("#,0.##", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));

        public static string Bytes(double b)
        {
            if (b <= 0) return "0 bytes";
            string[] u = { "bytes", "KB", "MB", "GB", "TB" };
            int i = 0;
            double v = b;
            while (v >= 1024 && i < u.Length - 1 && Math.Abs(v / 1024 - Math.Round(v / 1024, 2)) < 1e-9) { v /= 1024; i++; }
            return $"{N(v)} {u[i]}";
        }

        /// <summary>Bits necesarios para direccionar n elementos (⌈log2 n⌉).</summary>
        public static int BitsFor(long n)
        {
            if (n <= 1) return 1;
            int bits = 0;
            long v = 1;
            while (v < n) { v <<= 1; bits++; }
            return bits;
        }
    }
}
