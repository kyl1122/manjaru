using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    // Mirrors StatusBadgeBgConverter exactly, for Priority badges - always
    // maps a task's own Priority to its badge color, so a "Low" priority task
    // doesn't show the same red badge as an "Urgent" one.
    public class PriorityBadgeBgConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> Colors = new()
        {
            { "Urgent", "#FDEAEA" },
            { "High", "#FEF0E4" },
            { "Normal", "#EAF1FE" },
            { "Low", "#E9F9EF" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var priority = value as string ?? "";
            return Colors.TryGetValue(priority, out var color) ? Color.FromArgb(color) : Color.FromArgb("#F0F0F0");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
