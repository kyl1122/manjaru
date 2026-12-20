using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    public class FilterActiveBorderConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> BorderColors = new()
        {
            { "All", "#FF4444" },
            { "To Do", "#F97316" },
            { "Ongoing", "#2563EB" },
            { "Done", "#16A34A" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var selected = value as string ?? "All";
            var thisChip = parameter as string ?? "";

            if (selected == thisChip && BorderColors.TryGetValue(thisChip, out var color))
                return Color.FromArgb(color);

            // Inactive chips get a subtle neutral border, so they still look tappable
            return Color.FromArgb("#E5E7EB");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
