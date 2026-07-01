using System;
using System.Globalization;
using System.Windows.Data;
using HollingerWPF.ViewModels; // For DashRowViewModel

namespace HollingerWPF.Converters
{
    /// <summary>
    /// This converter is used in a MultiBinding scenario for the DataGrid buttons.
    /// We need to pass TWO values to a command: (1) The entire DashRowViewModel (the row),
    /// and (2) a string specifying which column was clicked, e.g. "Filling", "Closed", etc.
    ///
    /// The MultiBinding in XAML will produce an object[] with exactly two elements.
    /// We return a single tuple (DashRowViewModel row, string columnName).
    /// </summary>
    public class ParameterConverter : IMultiValueConverter
    {
        /// <summary>
        /// Converts the object array into a (DashRowViewModel, string) tuple.
        /// </summary>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // We expect:
            //   values[0] = DashRowViewModel
            //   values[1] = string columnName
            if (values.Length == 2
                && values[0] is DashRowViewModel row
                && values[1] is string columnName)
            {
                return (row, columnName);
            }

            // If something is unexpected, return null (or throw)
            return null!;
        }

        /// <summary>
        /// We do not convert back in this scenario.
        /// </summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
