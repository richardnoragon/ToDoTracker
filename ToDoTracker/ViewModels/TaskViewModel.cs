using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using ToDoTracker.Models;
using ToDoTracker.Data;
using ToDoTracker.Views;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ToDoTracker.ViewModels
{
    public class TaskViewModel : ViewModelBase
    {
        private readonly ToDoContext _context;
        private TodoTask? _selectedTask;
        private readonly TimerViewModel _timerViewModel;
        private string _searchQuery = string.Empty;

        public TimerViewModel TimerViewModel => _timerViewModel;
        public ToDoContext Context => _context;

        public ObservableCollection<TodoTask> TodoTasks { get; } = new();
        public ObservableCollection<TodoTask> InProgressTasks { get; } = new();
        public ObservableCollection<TodoTask> CompletedTasks { get; } = new();
        public ObservableCollection<Category> Categories { get; } = new();

        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    ApplySearch();
                }
            }
        }

        // Store original tasks for filtering
        private List<TodoTask> _allTasks = new();

        public TodoTask? SelectedTask
        {
            get => _selectedTask;
            set
            {
                if (_selectedTask != value)
                {
                    _selectedTask = value;
                    OnPropertyChanged();
                    _timerViewModel.CurrentTask = value;
                }
            }
        }

        public TaskViewModel(ToDoContext context)
        {
            _context = context;
            _timerViewModel = new TimerViewModel(context);
            LoadData();
        }

        private void LoadData()
        {
            var tasks = _context.Tasks
                .Include(t => t.DependsOnTask)
                .Include(t => t.DependentTasks)
                .Include(t => t.Category)
                .Include(t => t.RecurrencePattern)
                .ToList();

            _allTasks = tasks;
            ApplySearch();

            Categories.Clear();
            foreach (var category in _context.Categories.OrderBy(c => c.Name))
            {
                Categories.Add(category);
            }
        }

        private void ApplySearch()
        {
            TodoTasks.Clear();
            InProgressTasks.Clear();
            CompletedTasks.Clear();

            var filteredTasks = string.IsNullOrWhiteSpace(_searchQuery) 
                ? _allTasks 
                : _allTasks.Where(t => 
                    t.Title.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) ||
                    t.Description?.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) == true ||
                    t.Category?.Name.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) == true ||
                    (t.MarkdownLink != null && File.Exists(t.MarkdownLink) && 
                     File.ReadAllText(t.MarkdownLink).Contains(_searchQuery, StringComparison.OrdinalIgnoreCase)));

            foreach (var task in filteredTasks)
            {
                AddTaskToCollection(task);
            }
        }

        private void AddTaskToCollection(TodoTask task)
        {
            switch (task.Status)
            {
                case Models.TaskStatus.ToDo:
                    TodoTasks.Add(task);
                    break;
                case Models.TaskStatus.InProgress:
                    InProgressTasks.Add(task);
                    break;
                case Models.TaskStatus.Completed:
                    CompletedTasks.Add(task);
                    break;
            }
        }

        public void AddTask(TodoTask task)
        {
            _context.Tasks.Add(task);
            _context.SaveChanges();
            AddTaskToCollection(task);
        }

        public void UpdateTask(TodoTask task)
        {
            task.LastModifiedDate = DateTime.Now;
            _context.Entry(task).State = EntityState.Modified;
            _context.SaveChanges();

            TodoTasks.Remove(task);
            InProgressTasks.Remove(task);
            CompletedTasks.Remove(task);
            AddTaskToCollection(task);
        }

        public void DeleteTask(TodoTask task)
        {
            _context.Tasks.Remove(task);
            _context.SaveChanges();

            TodoTasks.Remove(task);
            InProgressTasks.Remove(task);
            CompletedTasks.Remove(task);
        }

        public bool CanAddDependency(TodoTask task, TodoTask dependsOn)
        {
            var visited = new HashSet<int>();
            var current = dependsOn;

            while (current != null)
            {
                if (!visited.Add(current.TaskID))
                    return false;  // Circular dependency detected

                if (current.TaskID == task.TaskID)
                    return false;  // Would create a cycle

                current = current.DependsOnTask;
            }

            return true;
        }

        public bool CanUpdateTaskStatus(TodoTask task, Models.TaskStatus newStatus)
        {
            if (newStatus == Models.TaskStatus.Completed && task.DependentTasks.Any())
            {
                return !task.DependentTasks.Any(t => t.Status != Models.TaskStatus.Completed);
            }

            if (task.DependsOnTaskId.HasValue && task.DependsOnTask != null)
            {
                return task.DependsOnTask.Status == Models.TaskStatus.Completed;
            }

            return true;
        }

        public void AddCategory(Category category)
        {
            _context.Categories.Add(category);
            _context.SaveChanges();
            Categories.Add(category);
        }

        public void OpenMarkdownFile(TodoTask task)
        {
            if (string.IsNullOrEmpty(task.MarkdownLink))
            {
                var fileName = $"{task.Title.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}.md";
                var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TaskNotes", fileName);
                
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(filePath, $"# {task.Title}\n\n");
                
                task.MarkdownLink = filePath;
                UpdateTask(task);
            }

            var editor = new MarkdownEditorWindow(task.MarkdownLink);
            editor.ShowDialog();
        }

        public DateTime CalculateNextRecurrence(DateTime currentDueDate, RecurrencePattern pattern)
        {
            var next = pattern.Type switch
            {
                RecurrenceType.Daily => currentDueDate.AddDays(pattern.Interval),
                RecurrenceType.Weekly => currentDueDate.AddDays(7 * pattern.Interval),
                RecurrenceType.Monthly => currentDueDate.AddMonths(pattern.Interval),
                RecurrenceType.Yearly => currentDueDate.AddYears(pattern.Interval),
                _ => throw new ArgumentException("Invalid recurrence type")
            };

            return next;
        }

        public void HandleDragOver(object sender, DragEventArgs e, Models.TaskStatus targetStatus)
        {
            if (e.Data.GetDataPresent(typeof(TodoTask)))
            {
                var sourceTask = (TodoTask)e.Data.GetData(typeof(TodoTask));
                if (CanUpdateTaskStatus(sourceTask, targetStatus))
                {
                    e.Effects = DragDropEffects.Move;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
                e.Handled = true;
            }
        }

        public void HandleDrop(object sender, DragEventArgs e, Models.TaskStatus targetStatus)
        {
            if (e.Data.GetDataPresent(typeof(TodoTask)))
            {
                var sourceTask = (TodoTask)e.Data.GetData(typeof(TodoTask));
                if (CanUpdateTaskStatus(sourceTask, targetStatus))
                {
                    sourceTask.Status = targetStatus;
                    UpdateTask(sourceTask);
                }
                e.Handled = true;
            }
        }

        public void ExportTasks(string filePath)
        {
            try
            {
                var backup = new TaskBackup
                {
                    ExportDate = DateTime.Now,
                    Tasks = _context.Tasks
                        .Include(t => t.Category)
                        .Include(t => t.RecurrencePattern)
                        .Include(t => t.DependsOnTask)
                        .ToList(),
                    Categories = _context.Categories.ToList(),
                    RecurrencePatterns = _context.RecurrencePatterns.ToList()
                };

                var settings = new JsonSerializerSettings
                {
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                    Formatting = Formatting.Indented
                };

                var json = JsonConvert.SerializeObject(backup, settings);
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting tasks: {ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ImportTasks(string filePath)
        {
            try
            {
                var json = File.ReadAllText(filePath);
                var backup = JsonConvert.DeserializeObject<TaskBackup>(json);

                if (backup == null)
                    throw new Exception("Invalid backup file format");

                // Import categories first
                foreach (var category in backup.Categories)
                {
                    if (!_context.Categories.Any(c => c.Name == category.Name))
                    {
                        category.CategoryID = 0; // Reset ID for new insert
                        _context.Categories.Add(category);
                    }
                }
                _context.SaveChanges();

                // Import recurrence patterns
                foreach (var pattern in backup.RecurrencePatterns)
                {
                    pattern.RecurrencePatternId = 0; // Reset ID for new insert
                    _context.RecurrencePatterns.Add(pattern);
                }
                _context.SaveChanges();

                // Import tasks
                foreach (var task in backup.Tasks)
                {
                    task.TaskID = 0; // Reset ID for new insert
                    
                    // Link to existing category if any
                    if (task.Category != null)
                    {
                        var existingCategory = _context.Categories.FirstOrDefault(c => c.Name == task.Category.Name);
                        if (existingCategory != null)
                        {
                            task.CategoryId = existingCategory.CategoryID;
                            task.Category = existingCategory;
                        }
                    }

                    _context.Tasks.Add(task);
                }
                _context.SaveChanges();

                // Reload data
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing tasks: {ex.Message}", "Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}