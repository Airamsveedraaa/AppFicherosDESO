using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FileSystemVisualizer.Models.Core;

namespace FileSystemVisualizer.Services
{
    /// <summary>Guarda y abre ejercicios en ficheros .fsx (JSON).</summary>
    public static class ExerciseStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static void Save(Exercise ex, string path)
            => File.WriteAllText(path, JsonSerializer.Serialize(ex, Options));

        public static Exercise Load(string path)
        {
            var ex = JsonSerializer.Deserialize<Exercise>(File.ReadAllText(path), Options)
                     ?? throw new InvalidDataException("El fichero no contiene un ejercicio.");
            ex.Root.FixParents();
            return ex;
        }

        public static Exercise Clone(Exercise ex)
        {
            var copy = JsonSerializer.Deserialize<Exercise>(JsonSerializer.Serialize(ex, Options), Options)!;
            copy.Root.FixParents();
            return copy;
        }
    }
}
