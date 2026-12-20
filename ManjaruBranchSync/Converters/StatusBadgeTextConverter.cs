using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    public class StatusBadgeTextConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> Colors = new()
        {
            { "To Do", "#F97316" },
            { "Ongoing", "#2563EB" },
            { "Done", "#16A34A" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var status = value as string ?? "";
            return Colors.TryGetValue(status, out var color) ? Color.FromArgb(color) : Color.FromArgb("#666666");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
