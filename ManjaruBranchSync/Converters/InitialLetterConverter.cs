using System.Globalization;

namespace ManjaruBranchSync.Converters
{
    // Used for avatar badges - "Admin User" -> "A".
    public class InitialLetterConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var text = value as string;
            return string.IsNullOrWhiteSpace(text) ? "?" : text.Trim().Substring(0, 1).ToUpper();
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
