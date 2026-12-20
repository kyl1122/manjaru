using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    // Pairs with FilterActiveBgConverter / PriorityActiveBgConverter - once
    // those make the active chip a solid color, its label needs to go white
    // to stay readable. Inactive chips get a neutral gray instead of a
    // colored label, matching the mockup (only the selected chip is colorful).
    public class ActiveTextColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var selected = value as string ?? "";
            var thisChip = parameter as string ?? "";
            return selected == thisChip ? Colors.White : Color.FromArgb("#6B7280");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
