using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services.Engines;

namespace FileSystemVisualizer.Helpers
{
    /// <summary>Color de fondo de una celda del disco según su tipo (y su dueño en los datos).</summary>
    public class CellBrushConverter : IValueConverter
    {
        private static readonly Color[] Pastels =
        {
            Color.FromRgb(0xFF, 0xF3, 0xC4), Color.FromRgb(0xD5, 0xF5, 0xE3), Color.FromRgb(0xFA, 0xDB, 0xD8),
            Color.FromRgb(0xFD, 0xEB, 0xD0), Color.FromRgb(0xE2, 0xF0, 0xCB), Color.FromRgb(0xF9, 0xE7, 0x9F),
            Color.FromRgb(0xF8, 0xD7, 0xE8), Color.FromRgb(0xE6, 0xE6, 0xB8), Color.FromRgb(0xCF, 0xEF, 0xD6),
        };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not DiskCell c) return Brushes.White;
            return c.Kind switch
            {
                BlockKind.Region => Freeze(Color.FromRgb(0xE5, 0xE8, 0xEC)),
                BlockKind.Directory => Freeze(Color.FromRgb(0xDC, 0xEB, 0xFA)),
                BlockKind.Link => Freeze(Color.FromRgb(0xEE, 0xE4, 0xF8)),
                BlockKind.Pointer => Freeze(Color.FromRgb(0xFF, 0xE9, 0xD2)),
                BlockKind.Data => Freeze(Pastels[(StableHash(c.Owner) & 0x7fffffff) % Pastels.Length]),
                BlockKind.Ellipsis => Brushes.Transparent,
                _ => Brushes.White
            };
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (var ch in s) h = h * 31 + ch;
                return h;
            }
        }

        private static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Nombres legibles para los enumerados de los desplegables.</summary>
    public class EnumLabelConverter : IValueConverter
    {
        private static readonly Dictionary<object, string> Labels = new()
        {
            [NodeKind.Directory] = "Directorio",
            [NodeKind.File] = "Fichero",
            [NodeKind.HardLink] = "Enlace duro",
            [NodeKind.SoftLink] = "Enlace simbólico",
            [SizeUnit.Registros] = "Registros lógicos",
            [SizeUnit.Bytes] = "Bytes",
            [SizeUnit.KB] = "KB",
            [SizeUnit.MB] = "MB",
            [SizeUnit.Bloques] = "Bloques",
            [BlockSizeMode.Directo] = "Tamaño de bloque",
            [BlockSizeMode.MultiploSector] = "Nº de sectores por bloque",
            [BlockSizeMode.DesdeNumeroBloques] = "Nº de bloques del disco",
            [Traversal.Anchura] = "En anchura",
            [Traversal.Profundidad] = "En profundidad",
            [AuxPlacement.Contiguos] = "Contiguos a los datos",
            [AuxPlacement.DesdeElFinal] = "Desde el final del disco",
            [AccessMode.Registro] = "Registro lógico nº",
            [AccessMode.Byte] = "Byte nº",
            [AccessMode.Completo] = "Recorrer entero",
        };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value != null && Labels.TryGetValue(value, out var s) ? s : value?.ToString() ?? "";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    public class BoolToVisibilityConverter : IValueConverter
    {
        public bool Invert { get; set; }
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool b = value is bool v && v;
            if (Invert) b = !b;
            return b ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Visible si la colección no está vacía.</summary>
    public class NotEmptyToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is System.Collections.ICollection c && c.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>
    /// Números en los TextBox aceptando tanto "9,5" como "9.5" (y sin separador de miles,
    /// para que "9,5" nunca se lea como 95).
    /// </summary>
    public class NumberConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value?.ToString() ?? "";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var s = (value as string ?? "").Trim().Replace(',', '.');
            if (s.Length == 0) s = "0";
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                return DependencyProperty.UnsetValue;
            try
            {
                var t = Nullable.GetUnderlyingType(targetType) ?? targetType;
                if (t == typeof(int)) return (int)Math.Round(d);
                if (t == typeof(long)) return (long)Math.Round(d);
                return d;
            }
            catch { return DependencyProperty.UnsetValue; }
        }
    }

    /// <summary>Compara un enumerado con el parámetro (para RadioButton y visibilidad).</summary>
    public class EnumEqualsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool eq = value?.ToString() == parameter?.ToString();
            if (targetType == typeof(Visibility)) return eq ? Visibility.Visible : Visibility.Collapsed;
            return eq;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is true ? Enum.Parse(targetType, parameter.ToString()!) : Binding.DoNothing;
    }
}
