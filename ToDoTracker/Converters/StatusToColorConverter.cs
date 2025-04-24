using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ToDoTracker.Models;

namespace ToDoTracker.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Models.TaskStatus status)
            {
                return status switch
                {
                    Models.TaskStatus.ToDo => new SolidColorBrush(Colors.LightYellow),
                    Models.TaskStatus.InProgress => new SolidColorBrush(Colors.LightBlue),
                    Models.TaskStatus.Completed => new SolidColorBrush(Colors.LightGreen),
                    _ => new SolidColorBrush(Colors.White)
                };
            }
            return new SolidColorBrush(Colors.White);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}