using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    public class FilterActiveBgConverter : IValueConverter
    {
        // Map of filter name -> its "active" background color
        private static readonly Dictionary<string, string> ActiveColors = new()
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

            // Active chip gets its colored background; inactive chips are plain white
            if (selected == thisChip && ActiveColors.TryGetValue(thisChip, out var color))
                return Color.FromArgb(color);

            return Colors.White;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
