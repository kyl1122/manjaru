using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    // Unlike FilterActiveBgConverter (which only colors a chip when it matches
    // the currently-selected filter), this always maps a task's own Status to
    // its badge color - used on task cards, where every card's badge should
    // reflect its real status, not just whichever filter happens to be active.
    public class StatusBadgeBgConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> Colors = new()
        {
            { "To Do", "#FEF0E4" },
            { "Ongoing", "#EAF1FE" },
            { "Done", "#E9F9EF" }
        };

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var status = value as string ?? "";
            return Colors.TryGetValue(status, out var color) ? Color.FromArgb(color) : Color.FromArgb("#F0F0F0");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
