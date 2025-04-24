using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using ToDoTracker.Models;
using ToDoTracker.ViewModels;

namespace ToDoTracker.Views
{
    public partial class CalendarView : UserControl
    {
        private readonly TaskViewModel _viewModel;

        public CalendarView(TaskViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = this;
        }

        public ObservableCollection<TodoTask> SelectedDateTasks { get; } = new();

        private void MainCalendar_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedDateTasks.Clear();
            if (MainCalendar.SelectedDate.HasValue)
            {
                var selectedDate = MainCalendar.SelectedDate.Value.Date;
                var tasksForDate = _viewModel.TodoTasks.Concat(_viewModel.InProgressTasks)
                                                      .Concat(_viewModel.CompletedTasks)
                                                      .Where(t => t.DueDate.Date == selectedDate);
                
                foreach (var task in tasksForDate)
                {
                    SelectedDateTasks.Add(task);
                }
            }
        }

        private void OpenMarkdownButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TodoTask task)
            {
                _viewModel.OpenMarkdownFile(task);
            }
        }
    }
}