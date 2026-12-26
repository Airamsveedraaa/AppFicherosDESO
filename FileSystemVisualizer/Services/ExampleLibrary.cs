using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services
{
    /// <summary>Ejercicios del libro de problemas del Tema 5 listos para cargar.</summary>
    public static class ExampleLibrary
    {
        public record Example(string Name, string Description, Func<Exercise> Build);

        public static IReadOnlyList<Example> All { get; } = new List<Example>
        {
            new("El de siempre", "FAT16 y Unix sobre el mismo árbol, con enlace duro y simbólico", ElDeSiempre),
            new("Enlaces inFATigables", "FAT32, bloques fijados por el enunciado y enlace simbólico a un enlace duro", EnlacesInfatigables),
            new("Pelegrin returns (FAT)", "FAT16 con un fichero de 560 bloques fijados", Pelegrin),
            new("Mes de mudanza", "FAT16 con ficheros no contiguos (cadenas en la FAT)", MesDeMudanza),
            new("Yo me quedo en casa", "Unix en profundidad, apuntadores y rutas desde el final del disco", YoMeQuedoEnCasa),
            new("Podado de árboles", "Unix con bloques de 512 B, fichero grande con indirecto doble", PodadoDeArboles),
            new("Nada tiene fácil solución", "NTFS con extensiones de un fichero fragmentado", NadaTieneFacilSolucion),
            new("A falta de pan buenas son tortas", "NTFS y Unix: nº máximo de ficheros y tamaño máximo", AFaltaDePan),
        };

        // ---------- helpers ----------
        private static FsNode Dir(string name, params FsNode[] children)
        {
            var d = new FsNode { Name = name, Kind = NodeKind.Directory };
            foreach (var c in children) d.AddChild(c);
            return d;
        }

        private static FsNode File(string name, double size, SizeUnit unit, string blocks = "")
            => new() { Name = name, Kind = NodeKind.File, Size = size, SizeUnit = unit, Blocks = blocks };

        private static FsNode HL(string name, string target) => new() { Name = name, Kind = NodeKind.HardLink, LinkTarget = target };
        private static FsNode SL(string name, string target, string blocks = "") => new() { Name = name, Kind = NodeKind.SoftLink, LinkTarget = target, Blocks = blocks };

        private static Exercise New(string title, FsKind sys, params FsNode[] rootChildren)
        {
            var ex = new Exercise { Title = title, System = sys };
            foreach (var c in rootChildren) ex.Root.AddChild(c);
            return ex;
        }

        // ---------- ejercicios ----------
        public static Exercise ElDeSiempre()
        {
            var ex = New("El de siempre", FsKind.FAT,
                File("A", 15, SizeUnit.Registros),
                Dir("B",
                    HL("C", "/A"),
                    Dir("D", SL("F", "/B/E")),
                    File("E", 8, SizeUnit.Registros)));
            ex.Disk.Heads = 2; ex.Disk.Cylinders = 256; ex.Disk.SectorsPerTrack = 16;
            ex.Disk.SectorSize.Value = 256; ex.Disk.SectorSize.Unit = QUnit.Bytes;
            ex.Disk.Capacity.Value = 0;
            ex.Disk.BlockMode = BlockSizeMode.DesdeNumeroBloques; ex.Disk.TotalBlocks = 1024;
            ex.Disk.RecordSize.Value = 1; ex.Disk.RecordSize.Unit = QUnit.KB;
            ex.Fat.FatType = "FAT16"; ex.Fat.BootSize.Value = 3; ex.Fat.BootSize.Unit = QUnit.Bloques; ex.Fat.Copies = 2; ex.Fat.DotEntries = false;
            ex.Unix.BootSize.Value = 1; ex.Unix.BootSize.Unit = QUnit.Bloques;
            ex.Unix.SuperblockSize.Value = 2; ex.Unix.SuperblockSize.Unit = QUnit.KB;
            ex.Unix.NumInodes = 24; ex.Unix.InodeInfoBytes = 246; ex.Unix.DirectPointers = 3;
            ex.Unix.HasSimple = true; ex.Unix.HasDouble = true; ex.Unix.HasTriple = false; ex.Unix.PointerBits = 16;
            ex.Unix.DotEntries = false;
            return ex;
        }

        public static Exercise EnlacesInfatigables()
        {
            var ex = New("Enlaces inFATigables", FsKind.FAT,
                Dir("D1",
                    File("A", 127, SizeUnit.Registros, "200"),
                    HL("B", "/E")),
                SL("C", "/D1/B"),
                File("E", 800, SizeUnit.Registros, "69"));
            ex.Disk.Capacity.Value = 32; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.Heads = 4; ex.Disk.Cylinders = 256; ex.Disk.SectorsPerTrack = 32;
            ex.Disk.SectorSize.Value = 0;
            ex.Disk.BlockMode = BlockSizeMode.MultiploSector; ex.Disk.SectorsPerBlock = 2;
            ex.Disk.RecordSize.Value = 256; ex.Disk.RecordSize.Unit = QUnit.Bytes;
            ex.Fat.FatType = "FAT32"; ex.Fat.BootSize.Value = 4096; ex.Fat.BootSize.Unit = QUnit.Bytes; ex.Fat.Copies = 2; ex.Fat.DotEntries = true;
            return ex;
        }

        public static Exercise Pelegrin()
        {
            var ex = New("Pelegrin returns", FsKind.FAT,
                Dir("etc", File("passwd", 560, SizeUnit.Bloques, "15824")),
                Dir("tmp"));
            ex.Root.Children[0].Blocks = "15800";
            ex.Root.Children[1].Blocks = "14000";
            ex.Disk.Capacity.Value = 16; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.SectorSize.Value = 1; ex.Disk.SectorSize.Unit = QUnit.KB;
            ex.Disk.BlockMode = BlockSizeMode.DesdeNumeroBloques; ex.Disk.TotalBlocks = 16384;
            ex.Disk.RecordSize.Value = 0;
            ex.Fat.FatType = "Auto"; ex.Fat.BootSize.Value = 1; ex.Fat.BootSize.Unit = QUnit.Bloques; ex.Fat.Copies = 2; ex.Fat.DotEntries = true;
            ex.Unix.NumInodes = 6; ex.Unix.InodeSize.Value = 0.5; ex.Unix.InodeSize.Unit = QUnit.Bloques;
            ex.Unix.PointerBits = 16; ex.Unix.DirectPointers = 10;
            return ex;
        }

        public static Exercise MesDeMudanza()
        {
            var ex = New("Mes de mudanza", FsKind.FAT,
                Dir("A",
                    File("E", 0, SizeUnit.Bloques, "3-5, 12, 6, 13"),
                    SL("F", "/B", "14")),
                File("B", 0, SizeUnit.Bloques, "7, 15, 9, 8, 17"),
                HL("C", "/B"),
                Dir("D", SL("G", "/A/F", "16")));
            ex.Root.Blocks = "2";
            ex.Root.Children[0].Blocks = "10";
            ex.Root.Children[3].Blocks = "11";
            ex.Disk.Capacity.Value = 1; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.BlockMode = BlockSizeMode.DesdeNumeroBloques; ex.Disk.TotalBlocks = 512;
            ex.Disk.RecordSize.Value = 1; ex.Disk.RecordSize.Unit = QUnit.KB;
            ex.Fat.FatType = "FAT16"; ex.Fat.BootSize.Value = 0; ex.Fat.Copies = 2; ex.Fat.DotEntries = false; ex.Fat.FatInMemory = true;
            ex.Unix.BootSize.Value = 0; ex.Unix.SuperblockSize.Value = 1; ex.Unix.SuperblockSize.Unit = QUnit.Bloques;
            ex.Unix.NumInodes = 64; ex.Unix.InodeInfoBytes = 22; ex.Unix.DirectPointers = 3;
            ex.Unix.HasSimple = true; ex.Unix.HasDouble = true; ex.Unix.HasTriple = false; ex.Unix.PointerBits = 16;
            ex.Unix.DotEntries = false;
            return ex;
        }

        public static Exercise YoMeQuedoEnCasa()
        {
            var ex = New("Yo me quedo en casa", FsKind.Unix,
                File("A", 2056, SizeUnit.KB, "100"),
                Dir("D",
                    HL("C", "/A"),
                    SL("E82", "/D/C"),
                    File("F", 9.5, SizeUnit.KB, "50")),
                File("B02", 3, SizeUnit.KB, "70"));
            ex.Root.Children[1].Blocks = "4";
            ex.Root.Children[1].Size = 2; ex.Root.Children[1].SizeUnit = SizeUnit.KB;
            ex.Traversal = Traversal.Profundidad;
            ex.Disk.Capacity.Value = 4; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.Heads = 4; ex.Disk.Cylinders = 64; ex.Disk.SectorsPerTrack = 16;
            ex.Disk.SectorSize.Value = 0;
            ex.Disk.BlockMode = BlockSizeMode.MultiploSector; ex.Disk.SectorsPerBlock = 2;
            ex.Disk.RecordSize.Value = 256; ex.Disk.RecordSize.Unit = QUnit.Bytes;
            ex.Unix.BootSize.Value = 1; ex.Unix.BootSize.Unit = QUnit.Bloques;
            ex.Unix.SuperblockSize.Value = 2; ex.Unix.SuperblockSize.Unit = QUnit.KB;
            ex.Unix.SuperblockHasBlockBitmap = true; ex.Unix.SuperblockHasInodeBitmap = true;
            ex.Unix.NumInodes = 64; ex.Unix.InodeInfoBytes = 22; ex.Unix.DirectPointers = 3;
            ex.Unix.HasSimple = true; ex.Unix.HasDouble = true; ex.Unix.HasTriple = false; ex.Unix.PointerBits = 16;
            ex.Unix.AuxPlacement = AuxPlacement.DesdeElFinal;
            ex.Unix.DotEntries = true;
            return ex;
        }

        public static Exercise PodadoDeArboles()
        {
            var ex = New("Podado de árboles", FsKind.Unix,
                Dir("D1", File("B", 1300, SizeUnit.KB, "60")),
                HL("A", "/D1/B"),
                Dir("D2", SL("C", "/A")));
            ex.Root.Blocks = "13"; ex.Root.Size = 2; ex.Root.SizeUnit = SizeUnit.KB;
            ex.Root.Children[0].Blocks = "14"; ex.Root.Children[0].Size = 2; ex.Root.Children[0].SizeUnit = SizeUnit.KB;
            ex.Root.Children[2].Blocks = "15"; ex.Root.Children[2].Size = 2; ex.Root.Children[2].SizeUnit = SizeUnit.KB;
            ex.Disk.Capacity.Value = 128; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.Heads = 8; ex.Disk.Cylinders = 512; ex.Disk.SectorsPerTrack = 16;
            ex.Disk.SectorSize.Value = 0;
            ex.Disk.BlockMode = BlockSizeMode.MultiploSector; ex.Disk.SectorsPerBlock = 1;
            ex.Disk.RecordSize.Value = 1; ex.Disk.RecordSize.Unit = QUnit.KB;
            ex.Unix.BootSize.Value = 0;
            ex.Unix.SuperblockSize.Value = 5; ex.Unix.SuperblockSize.Unit = QUnit.Bloques;
            ex.Unix.NumInodes = 16; ex.Unix.InodeSize.Value = 0.5; ex.Unix.InodeSize.Unit = QUnit.Bloques;
            ex.Unix.DirectPointers = 10; ex.Unix.HasSimple = true; ex.Unix.HasDouble = true; ex.Unix.HasTriple = true;
            ex.Unix.PointerBits = 32;
            ex.Unix.DotEntries = true;
            return ex;
        }

        public static Exercise NadaTieneFacilSolucion()
        {
            var ex = New("Nada tiene fácil solución", FsKind.NTFS,
                File("A", 0, SizeUnit.Bloques, "32768-32771, 33000-33100, 34004-34008, 1048574-1048575"));
            ex.Disk.Capacity.Value = 1; ex.Disk.Capacity.Unit = QUnit.GB;
            ex.Disk.BlockSize.Value = 1; ex.Disk.BlockSize.Unit = QUnit.KB;
            ex.Ntfs.BootSize.Value = 0;
            ex.Ntfs.MftSize.Value = 32; ex.Ntfs.MftSize.Unit = QUnit.MB;
            ex.Ntfs.HeaderBytes = 32; ex.Ntfs.StdInfoBytes = 6144; ex.Ntfs.FileNameBytes = 512; ex.Ntfs.SecurityBytes = 9696;
            ex.Ntfs.DataBytes = 16384;
            ex.Ntfs.MaxExtensionSize.Value = 64; ex.Ntfs.MaxExtensionSize.Unit = QUnit.MB;
            ex.Ntfs.ReservedEntries = 16;
            return ex;
        }

        public static Exercise AFaltaDePan()
        {
            var ex = New("A falta de pan buenas son tortas", FsKind.NTFS);
            ex.Disk.Capacity.Value = 256; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.BlockSize.Value = 1; ex.Disk.BlockSize.Unit = QUnit.KB;
            ex.Ntfs.BootSize.Value = 1; ex.Ntfs.BootSize.Unit = QUnit.Bloques;
            ex.Ntfs.MftSize.Value = 32; ex.Ntfs.MftSize.Unit = QUnit.MB;
            ex.Ntfs.HeaderBytes = 2; ex.Ntfs.StdInfoBytes = 1024; ex.Ntfs.FileNameBytes = 256; ex.Ntfs.SecurityBytes = 6128 / 8.0;
            ex.Ntfs.DataBytes = 6144;
            ex.Ntfs.MaxExtensionSize.Value = 16; ex.Ntfs.MaxExtensionSize.Unit = QUnit.MB;
            ex.Unix.BootSize.Value = 1; ex.Unix.BootSize.Unit = QUnit.Bloques;
            ex.Unix.SuperblockSize.Value = 0;
            ex.Unix.NoBitmaps = true;
            ex.Unix.NumInodes = 0; ex.Unix.InodeTableSize.Value = 32; ex.Unix.InodeTableSize.Unit = QUnit.MB;
            ex.Unix.InodeInfoBytes = (64 + 16 + 32508) / 8.0;
            ex.Unix.DirectPointers = 8; ex.Unix.HasSimple = true; ex.Unix.HasDouble = true; ex.Unix.HasTriple = false;
            ex.Unix.PointerBits = 18;
            return ex;
        }
    }
}
