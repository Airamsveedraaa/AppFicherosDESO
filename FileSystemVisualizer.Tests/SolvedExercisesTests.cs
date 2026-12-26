using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services;
using FileSystemVisualizer.Services.Engines;

namespace FileSystemVisualizer.Tests;

/// <summary>Comprueba los motores contra las soluciones oficiales del libro de problemas.</summary>
public class SolvedExercisesTests
{
    private static FsResult Ok(FsResult r)
    {
        Assert.True(r.Ok, string.Join("\n", r.Errors));
        return r;
    }

    private static List<long> BlocksLabeled(FsResult r, string label)
        => r.Layout.Blocks.Values.Where(b => b.Label == label).Select(b => b.Index).OrderBy(x => x).ToList();

    private static List<long> Range(long a, long b) => Enumerable.Range((int)a, (int)(b - a + 1)).Select(x => (long)x).ToList();

    private static string AllCalcs(FsResult r) => string.Join("\n", r.Calcs.SelectMany(c => c.Lines));

    private static List<string> DiskSteps(List<AccessStep> s) => s.Where(x => x.IsDiskAccess).Select(x => x.Text).ToList();

    // ---------------- El de siempre ----------------

    [Fact]
    public void ElDeSiempre_Fat()
    {
        var r = Ok(FatEngine.Run(ExampleLibrary.ElDeSiempre()));
        Assert.Equal(2048, r.Disk.BlockSize);
        Assert.Equal(1024, r.Disk.TotalBlocks);
        Assert.Contains(r.Layout.Regions, x => x.Label == "BOOT" && x.Start == 0 && x.End == 2);
        Assert.Contains(r.Layout.Regions, x => x.Start == 3 && x.End == 3);
        Assert.Contains(r.Layout.Regions, x => x.Start == 4 && x.End == 4);

        var root = r.Layout.Blocks[5];
        Assert.Equal(new[] { "A", "DAT", "6" }, root.Rows[0]);
        Assert.Equal(new[] { "B", "DIR", "14" }, root.Rows[1]);
        Assert.Equal(Range(6, 13), BlocksLabeled(r, "A/C"));
        var b = r.Layout.Blocks[14];
        Assert.Equal(new[] { "C", "DAT", "6" }, b.Rows[0]);
        Assert.Equal(new[] { "D", "DIR", "15" }, b.Rows[1]);
        Assert.Equal(new[] { "E", "DAT", "16" }, b.Rows[2]);
        Assert.Equal(new[] { "F", "LINK", "20" }, r.Layout.Blocks[15].Rows[0]);
        Assert.Equal(Range(16, 19), BlocksLabeled(r, "E"));
        Assert.Equal("/B/E", r.Layout.Blocks[20].Label);

        Assert.Contains("1 bloques por copia", AllCalcs(r));

        var acc = DiskSteps(r.Access!("/B/E", AccessMode.Registro, 1));
        Assert.Equal(3, acc.Count);
        Assert.Contains("B5", acc[0]);
        Assert.Contains("B14", acc[1]);
        Assert.Contains("B16", acc[2]);
    }

    [Fact]
    public void ElDeSiempre_Unix()
    {
        var r = Ok(UnixEngine.Run(ExampleLibrary.ElDeSiempre()));
        Assert.Contains(r.Layout.Regions, x => x.Label == "Tabla de i-nodos" && x.Start == 2 && x.End == 4);
        Assert.Equal(new[] { "2", "A" }, r.Layout.Blocks[5].Rows[0]);
        Assert.Equal(new[] { "3", "B" }, r.Layout.Blocks[5].Rows[1]);
        Assert.Equal(new long[] { 6, 7, 8, 10, 11, 12, 13, 14 }, BlocksLabeled(r, "A/C"));
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[9].Kind);
        Assert.Equal(new[] { "10", "11", "12", "13", "14" }, r.Layout.Blocks[9].Lines);
        Assert.Equal(new[] { "2", "C" }, r.Layout.Blocks[15].Rows[0]);
        Assert.Equal(new[] { "4", "D" }, r.Layout.Blocks[15].Rows[1]);
        Assert.Equal(new[] { "5", "E" }, r.Layout.Blocks[15].Rows[2]);
        Assert.Equal(new[] { "6", "F" }, r.Layout.Blocks[16].Rows[0]);
        Assert.Equal(new long[] { 17, 18, 19, 21 }, BlocksLabeled(r, "E"));
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[20].Kind);
        Assert.Equal("/B/E", r.Layout.Blocks[22].Label);

        // i-nodos: / 1, A/C 2, B 3, D 4, E 5, F 6
        var cols = r.Inodes.Where(c => c.Used).ToDictionary(c => c.Number);
        Assert.Equal("/", cols[1].Names);
        Assert.Equal("A/C", cols[2].Names);
        Assert.Equal("F", cols[6].Names);
        Assert.Equal("9", cols[2].Slots.First(s => s.Label == "IS").Value);

        // 2.a) registro 8 de F: 15 accesos, el último el bloque 21
        var acc = DiskSteps(r.Access!("/B/D/F", AccessMode.Registro, 8));
        Assert.Equal(15, acc.Count);
        Assert.Contains("B22", acc[7]);
        Assert.Contains("B20", acc[13]);
        Assert.Contains("B21", acc[14]);

        // 2.b) recorrer A completo: 12 accesos
        var all = DiskSteps(r.Access!("/A", AccessMode.Completo, 0));
        Assert.Equal(12, all.Count);
        Assert.Contains("B9", all[6]);
        Assert.Contains("B14", all[11]);
    }

    // ---------------- Enlaces inFATigables ----------------

    [Fact]
    public void EnlacesInfatigables_Fat()
    {
        var r = Ok(FatEngine.Run(ExampleLibrary.EnlacesInfatigables()));
        Assert.Equal(2048, r.Disk.BlockSize);
        Assert.Equal(16384, r.Disk.TotalBlocks);
        Assert.Contains(r.Layout.Regions, x => x.Label == "BOOT" && x.End == 1);
        Assert.Contains(r.Layout.Regions, x => x.Start == 2 && x.End == 33);
        Assert.Contains(r.Layout.Regions, x => x.Start == 34 && x.End == 65);

        var root = r.Layout.Blocks[66];
        Assert.Equal(new[] { ".", "DIR", "66" }, root.Rows[0]);
        Assert.Equal(new[] { "..", "DIR", "66" }, root.Rows[1]);
        Assert.Equal(new[] { "D1", "DIR", "67" }, root.Rows[2]);
        Assert.Equal(new[] { "C", "LINK", "68" }, root.Rows[3]);
        Assert.Equal(new[] { "E", "DAT", "69" }, root.Rows[4]);
        var d1 = r.Layout.Blocks[67];
        Assert.Equal(new[] { "A", "DAT", "200" }, d1.Rows[2]);
        Assert.Equal(new[] { "B", "DAT", "69" }, d1.Rows[3]);
        Assert.Equal("/D1/B", r.Layout.Blocks[68].Label);
        Assert.Equal(Range(69, 168), BlocksLabeled(r, "E/B"));
        Assert.Equal(Range(200, 215), BlocksLabeled(r, "A"));
        Assert.Contains("32 bloques por copia", AllCalcs(r));

        // 4.1) registro 30 de C: 5 accesos, el último el bloque 72
        var acc = DiskSteps(r.Access!("/C", AccessMode.Registro, 30));
        Assert.Equal(5, acc.Count);
        Assert.Contains("B66", acc[0]);
        Assert.Contains("B68", acc[1]);
        Assert.Contains("B66", acc[2]);
        Assert.Contains("B67", acc[3]);
        Assert.Contains("B72", acc[4]);

        // 4.2) recorrer A: 18 accesos
        Assert.Equal(18, DiskSteps(r.Access!("/D1/A", AccessMode.Completo, 0)).Count);
    }

    // ---------------- Pelegrin ----------------

    [Fact]
    public void Pelegrin_Fat()
    {
        var r = Ok(FatEngine.Run(ExampleLibrary.Pelegrin()));
        var calcs = AllCalcs(r);
        Assert.Contains("FAT16", calcs);
        Assert.Contains("32 bloques por copia", calcs);
        Assert.Contains("16.318 bloques", calcs);
        Assert.Equal(new[] { "etc", "DIR", "15800" }, r.Layout.Blocks[65].Rows[2]);
        Assert.Equal(new[] { "passwd", "DAT", "15824" }, r.Layout.Blocks[15800].Rows[2]);
        Assert.Equal(Range(15824, 16383), BlocksLabeled(r, "passwd"));
    }

    // ---------------- Mes de mudanza ----------------

    [Fact]
    public void MesDeMudanza_FatChains()
    {
        var r = Ok(FatEngine.Run(ExampleLibrary.MesDeMudanza()));
        var fat = r.FatCells.Where(c => !c.Ellipsis).ToDictionary(c => c.Index, c => c.Value);
        Assert.Equal("4", fat["3"]);
        Assert.Equal("12", fat["5"]);
        Assert.Equal("6", fat["12"]);
        Assert.Equal("EOF", fat["13"]);
        Assert.Equal("15", fat["7"]);
        Assert.Equal("17", fat["8"]);
        Assert.Equal("EOF", fat["2"]);
        // Registro 9 de B (1 KB por registro, bloques de 2 KB) → 5º bloque = 17
        var acc = DiskSteps(r.Access!("/B", AccessMode.Registro, 9));
        Assert.Contains("B17", acc[^1]);
    }

    // ---------------- Yo me quedo en casa ----------------

    [Fact]
    public void YoMeQuedoEnCasa_UnixDesdeElFinal()
    {
        var r = Ok(UnixEngine.Run(ExampleLibrary.YoMeQuedoEnCasa()));
        Assert.Equal(2048, r.Disk.BlockSize);
        Assert.Equal(2048, r.Disk.TotalBlocks);
        Assert.Equal(BlockKind.Directory, r.Layout.Blocks[3].Kind);   // / tras la tabla de i-nodos
        Assert.Equal(BlockKind.Directory, r.Layout.Blocks[4].Kind);   // D
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[2047].Kind);  // simple de A
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[2046].Kind);  // doble de A
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[2045].Kind);  // 2º nivel
        Assert.Equal(BlockKind.Link, r.Layout.Blocks[2044].Kind);     // ruta de E82
        Assert.Equal(Range(100, 1127), BlocksLabeled(r, "A/C"));
    }

    [Fact]
    public void PodadoDeArboles_Unix()
    {
        var r = Ok(UnixEngine.Run(ExampleLibrary.PodadoDeArboles()));
        // 128 MB / (8 × 512 × 16 sectores) = sectores (y bloques) de 2 KB
        Assert.Equal(2048, r.Disk.BlockSize);
        Assert.Equal(BlockKind.Directory, r.Layout.Blocks[13].Kind);
        Assert.Equal(BlockKind.Directory, r.Layout.Blocks[14].Kind);
        Assert.Equal(BlockKind.Directory, r.Layout.Blocks[15].Kind);
        Assert.Equal(Range(60, 709), BlocksLabeled(r, "B/A"));
        Assert.Equal(BlockKind.Pointer, r.Layout.Blocks[16].Kind);   // indirecto simple de B en el primer libre
    }

    // ---------------- NTFS ----------------

    [Fact]
    public void NadaTieneFacilSolucion_Ntfs()
    {
        var r = Ok(NtfsEngine.Run(ExampleLibrary.NadaTieneFacilSolucion()));
        var calcs = AllCalcs(r);
        Assert.Contains("= 1.024", calcs);
        Assert.Contains("1.008 ficheros", calcs);
        Assert.Contains("= 36 bits", calcs);
        Assert.Contains("= 3.640", calcs);
        Assert.Contains(r.Layout.Regions, x => x.Label == "MFT" && x.Start == 0 && x.End == 32767);
        var a = r.Mft.First(m => m.FileName == "A");
        Assert.Equal("16", a.Entry);
        Assert.Equal(new[] { "32768", "4", "33000", "101", "34004", "5", "1048574", "2" }, a.Data);
        var root = r.Mft.First(m => m.FileName == "/");
        Assert.Equal("5", root.Entry);
        Assert.Equal(new[] { "16" }, root.Data);
    }

    [Fact]
    public void AFaltaDePan_NtfsYUnix()
    {
        var ex = ExampleLibrary.AFaltaDePan();
        var n = Ok(NtfsEngine.Run(ex));
        var c = AllCalcs(n);
        Assert.Contains("8 KB", c);
        Assert.Contains("4.080 ficheros", c);
        Assert.Contains("= 32 bits", c);
        Assert.Contains("= 1.536", c);

        var u = Ok(UnixEngine.Run(ex));
        var cu = AllCalcs(u);
        Assert.Contains("= 4.096 bytes", cu);
        Assert.Contains("8.192", cu);
        Assert.Contains("= 455", cu);
        Assert.Contains("207.488", cu);
    }

    // ---------------- Varios ----------------

    [Fact]
    public void AllExamplesRunOnTheirSystem()
    {
        foreach (var e in ExampleLibrary.All)
        {
            var ex = e.Build();
            ex.Root.FixParents();
            var r = ex.System switch
            {
                FsKind.FAT => FatEngine.Run(ex),
                FsKind.Unix => UnixEngine.Run(ex),
                _ => NtfsEngine.Run(ex)
            };
            Assert.True(r.Ok, e.Name + ": " + string.Join("; ", r.Errors));
            Assert.NotEmpty(r.Cells);
        }
    }
}
