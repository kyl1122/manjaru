using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    public class PriorityBadgeTextConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> Colors = new()
        {
            { "Urgent", "#FF4444" },
            { "High", "#F97316" },
            { "Normal", "#2563EB" },
            { "Low", "#16A34A" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var priority = value as string ?? "";
            return Colors.TryGetValue(priority, out var color) ? Color.FromArgb(color) : Color.FromArgb("#666666");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
