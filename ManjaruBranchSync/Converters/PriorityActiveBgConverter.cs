using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    public class PriorityActiveBgConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> ActiveColors = new()
        {
            { "Urgent", "#FF4444" },
            { "High", "#F97316" },
            { "Normal", "#2563EB" },
            { "Low", "#16A34A" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var selected = value as string ?? "Normal";
            var thisChip = parameter as string ?? "";

            if (selected == thisChip && ActiveColors.TryGetValue(thisChip, out var color))
                return Color.FromArgb(color);

            return Colors.White;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
