using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    // Turns the password-visible bool into the "Show"/"Hide" label text.
    public class ShowHideTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value is bool b && b) ? "Hide" : "Show";

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
