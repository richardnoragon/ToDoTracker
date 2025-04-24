using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ToDoTracker.Models;
using ToDoTracker.ViewModels;

namespace ToDoTracker.Views
{
    public partial class TaskDialog : Window
    {
        public TodoTask TaskResult { get; private set; } = new() { Title = "" };
        private readonly TodoTask? _existingTask;
        private readonly TaskViewModel _viewModel;

        public TaskDialog(TaskViewModel viewModel, TodoTask? task = null)
        {
            InitializeComponent();
            _viewModel = viewModel;
            _existingTask = task;

            // Initialize ComboBoxes
            PriorityComboBox.ItemsSource = Enum.GetValues(typeof(TaskPriority));
            StatusComboBox.ItemsSource = Enum.GetValues(typeof(Models.TaskStatus));
            CategoryComboBox.ItemsSource = _viewModel.Categories;
            CategoryComboBox.DisplayMemberPath = "Name";

            // Initialize recurrence controls
            RecurrenceTypeComboBox.ItemsSource = Enum.GetValues(typeof(RecurrenceType));
            RecurrenceUnitComboBox.ItemsSource = new[] { "Days", "Weeks", "Months", "Years" };
            RecurrenceIntervalTextBox.Text = "1";

            // Initialize dependencies combobox - exclude current task to prevent self-dependency
            var availableTasks = _viewModel.TodoTasks.Concat(_viewModel.InProgressTasks)
                                                   .Concat(_viewModel.CompletedTasks)
                                                   .Where(t => task == null || t.TaskID != task.TaskID)
                                                   .ToList();
            DependsOnComboBox.ItemsSource = availableTasks;

            if (task != null)
            {
                // Populate fields with existing task data
                TitleTextBox.Text = task.Title;
                DescriptionTextBox.Text = task.Description;
                DueDatePicker.SelectedDate = task.DueDate;
                PriorityComboBox.SelectedItem = task.Priority;
                StatusComboBox.SelectedItem = task.Status;
                CategoryComboBox.SelectedItem = task.Category;
                MarkdownLinkTextBox.Text = task.MarkdownLink;

                // Set recurrence fields
                IsRecurringCheckBox.IsChecked = task.IsRecurring;
                if (task.IsRecurring && task.RecurrencePattern != null)
                {
                    RecurrenceTypeComboBox.SelectedItem = task.RecurrencePattern.Type;
                    RecurrenceIntervalTextBox.Text = task.RecurrencePattern.Interval.ToString();
                    RecurrenceUnitComboBox.SelectedIndex = (int)task.RecurrencePattern.Type;
                }

                // Set dependency
                if (task.DependsOnTaskId.HasValue)
                {
                    DependsOnComboBox.SelectedItem = availableTasks.FirstOrDefault(t => t.TaskID == task.DependsOnTaskId);
                }
            }
            else
            {
                // Set defaults for new task
                DueDatePicker.SelectedDate = DateTime.Today;
                PriorityComboBox.SelectedItem = TaskPriority.Medium;
                StatusComboBox.SelectedItem = Models.TaskStatus.ToDo;
                RecurrenceTypeComboBox.SelectedIndex = 0;
                RecurrenceUnitComboBox.SelectedIndex = 0;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                MessageBox.Show("Title is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TaskResult.Title = TitleTextBox.Text;
            TaskResult.Description = DescriptionTextBox.Text;
            TaskResult.DueDate = DueDatePicker.SelectedDate ?? DateTime.Today;
            TaskResult.Priority = (TaskPriority)PriorityComboBox.SelectedItem;
            TaskResult.Status = (Models.TaskStatus)StatusComboBox.SelectedItem;
            TaskResult.Category = CategoryComboBox.SelectedItem as Category;
            TaskResult.MarkdownLink = MarkdownLinkTextBox.Text;

            // Handle recurrence settings
            TaskResult.IsRecurring = IsRecurringCheckBox.IsChecked ?? false;
            if (TaskResult.IsRecurring)
            {
                if (!int.TryParse(RecurrenceIntervalTextBox.Text, out int interval) || interval <= 0)
                {
                    MessageBox.Show("Please enter a valid positive number for the recurrence interval.", 
                        "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var recurrenceType = (RecurrenceType)RecurrenceTypeComboBox.SelectedItem;
                TaskResult.RecurrencePattern = new RecurrencePattern
                {
                    Type = recurrenceType,
                    Interval = interval,
                    LastUpdated = DateTime.Now
                };

                // Calculate and set the next recurrence
                TaskResult.NextRecurrence = _viewModel.CalculateNextRecurrence(TaskResult.DueDate, TaskResult.RecurrencePattern);
            }
            else
            {
                TaskResult.RecurrencePattern = null;
                TaskResult.NextRecurrence = null;
            }

            // Handle dependencies
            var dependsOn = DependsOnComboBox.SelectedItem as TodoTask;
            if (dependsOn != null)
            {
                if (!_viewModel.CanAddDependency(TaskResult, dependsOn))
                {
                    MessageBox.Show("Cannot add this dependency as it would create a circular reference.",
                                  "Invalid Dependency",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    return;
                }
                TaskResult.DependsOnTaskId = dependsOn.TaskID;
                TaskResult.DependsOnTask = dependsOn;

                // Validate status based on dependencies
                if (TaskResult.Status == Models.TaskStatus.Completed && !_viewModel.CanUpdateTaskStatus(TaskResult, Models.TaskStatus.Completed))
                {
                    MessageBox.Show("Cannot mark this task as completed as it has incomplete dependent tasks.",
                                  "Invalid Status",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    return;
                }
            }
            else
            {
                TaskResult.DependsOnTaskId = null;
                TaskResult.DependsOnTask = null;
            }

            if (_existingTask == null)
            {
                TaskResult.CreatedDate = DateTime.Now;
            }
            TaskResult.LastModifiedDate = DateTime.Now;

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void BrowseMarkdownButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Markdown files (*.md)|*.md|All files (*.*)|*.*",
                FilterIndex = 1
            };

            if (openFileDialog.ShowDialog() == true)
            {
                MarkdownLinkTextBox.Text = openFileDialog.FileName;
            }
        }

        private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            var categoryName = NewCategoryTextBox.Text.Trim();
            if (!string.IsNullOrEmpty(categoryName))
            {
                var category = new Category { Name = categoryName };
                _viewModel.AddCategory(category);
                CategoryComboBox.SelectedItem = category;
                NewCategoryTextBox.Clear();
            }
        }

        private void IsRecurringCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            var isChecked = IsRecurringCheckBox.IsChecked ?? false;
            RecurrenceTypeComboBox.IsEnabled = isChecked;
            RecurrenceIntervalTextBox.IsEnabled = isChecked;
            RecurrenceUnitComboBox.IsEnabled = isChecked;

            if (isChecked && string.IsNullOrEmpty(RecurrenceIntervalTextBox.Text))
            {
                RecurrenceIntervalTextBox.Text = "1";
            }
        }

        private void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DependsOnComboBox.SelectedItem is TodoTask dependsOn)
            {
                var newStatus = (Models.TaskStatus)StatusComboBox.SelectedItem;
                if (!_viewModel.CanUpdateTaskStatus(TaskResult, newStatus))
                {
                    StatusWarningTextBlock.Text = newStatus == Models.TaskStatus.Completed
                        ? "Cannot mark this task as completed as it has incomplete dependent tasks."
                        : "Cannot update status until dependent task is completed.";
                    StatusWarningTextBlock.Visibility = Visibility.Visible;
                }
                else
                {
                    StatusWarningTextBlock.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void DependsOnComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DependsOnComboBox.SelectedItem is TodoTask dependsOn)
            {
                // Check status compatibility
                var currentStatus = (Models.TaskStatus)StatusComboBox.SelectedItem;
                if (!_viewModel.CanUpdateTaskStatus(TaskResult, currentStatus))
                {
                    StatusWarningTextBlock.Text = currentStatus == Models.TaskStatus.Completed
                        ? "Cannot mark this task as completed as it has incomplete dependent tasks."
                        : "Cannot have this status until dependent task is completed.";
                    StatusWarningTextBlock.Visibility = Visibility.Visible;
                }
                else
                {
                    StatusWarningTextBlock.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                StatusWarningTextBlock.Visibility = Visibility.Collapsed;
            }
        }

        private void RemoveDependencyButton_Click(object sender, RoutedEventArgs e)
        {
            DependsOnComboBox.SelectedItem = null;
            StatusWarningTextBlock.Visibility = Visibility.Collapsed;
        }
    }
}