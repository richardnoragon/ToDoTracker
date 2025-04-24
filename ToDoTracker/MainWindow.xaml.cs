using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ToDoTracker.ViewModels;
using ToDoTracker.Views;
using ToDoTracker.Services;
using Microsoft.Win32;

namespace ToDoTracker
{
    public partial class MainWindow : Window
    {
        private readonly TaskViewModel _viewModel;
        private readonly KanbanView _kanbanView;
        private readonly CalendarView _calendarView;
        private readonly TimeTrackerView _timeTrackerView;
        private readonly NotificationService _notificationService;

        public MainWindow(TaskViewModel viewModel)
        {
            _viewModel = viewModel;
            DataContext = _viewModel;

            // Initialize views
            _kanbanView = new KanbanView(_viewModel);
            _calendarView = new CalendarView(_viewModel);
            _timeTrackerView = new TimeTrackerView(_viewModel.TimerViewModel);

            // Initialize notification service
            _notificationService = new NotificationService(_viewModel.Context);

            InitializeComponent();

            // Show Kanban view by default
            ContentArea?.Children.Add(_kanbanView);
            KanbanViewButton?.SetValue(ToggleButton.IsCheckedProperty, true);

            // Add timer view
            if (TimerContent != null)
            {
                TimerContent.Content = _timeTrackerView;
            }
        }

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new TaskDialog(_viewModel);
            dialog.Owner = this;

            if (dialog.ShowDialog() == true)
            {
                _viewModel.AddTask(dialog.TaskResult);
            }
        }

        private void EditTask_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedTask != null)
            {
                var dialog = new TaskDialog(_viewModel, _viewModel.SelectedTask);
                dialog.Owner = this;

                if (dialog.ShowDialog() == true)
                {
                    _viewModel.UpdateTask(dialog.TaskResult);
                }
            }
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedTask != null)
            {
                var result = MessageBox.Show("Are you sure you want to delete this task?", 
                    "Confirm Delete", MessageBoxButton.YesNo);
                
                if (result == MessageBoxResult.Yes)
                {
                    _viewModel.DeleteTask(_viewModel.SelectedTask);
                }
            }
        }

        private void KanbanViewButton_Checked(object sender, RoutedEventArgs e)
        {
            if (CalendarViewButton != null && _kanbanView != null && ContentArea != null)
            {
                CalendarViewButton.IsChecked = false;
                ContentArea.Children.Clear();
                ContentArea.Children.Add(_kanbanView);
            }
        }

        private void CalendarViewButton_Checked(object sender, RoutedEventArgs e)
        {
            if (KanbanViewButton != null && _calendarView != null && ContentArea != null)
            {
                KanbanViewButton.IsChecked = false;
                ContentArea.Children.Clear();
                ContentArea.Children.Add(_calendarView);
            }
        }

        private void ExportTasks_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = ".json",
                FileName = $"ToDoTracker_Backup_{DateTime.Now:yyyy-MM-dd}.json"
            };

            if (dialog.ShowDialog() == true)
            {
                _viewModel.ExportTasks(dialog.FileName);
                MessageBox.Show("Tasks exported successfully!", "Export Complete", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ImportTasks_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = ".json"
            };

            if (dialog.ShowDialog() == true)
            {
                var result = MessageBox.Show(
                    "Importing tasks will add them to your existing tasks. Continue?",
                    "Confirm Import",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _viewModel.ImportTasks(dialog.FileName);
                    MessageBox.Show("Tasks imported successfully!", "Import Complete", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }
    }
}