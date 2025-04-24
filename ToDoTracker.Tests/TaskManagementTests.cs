using Xunit;
using Moq;
using ToDoTracker.ViewModels;
using ToDoTracker.Models;
using ToDoTracker.Views;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;

namespace ToDoTracker.Tests
{
    public class TaskManagementTests
    {
        [Fact]
        public void AddTask_AddsToCorrectColumn()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task = new TodoTask 
            { 
                Title = "New Task",
                Status = Models.TaskStatus.ToDo,
                DueDate = DateTime.Today
            };

            // Act
            viewModel.AddTask(task);

            // Assert
            Assert.Single(viewModel.TodoTasks);
            Assert.Equal("New Task", viewModel.TodoTasks.First().Title);
        }

        [Fact]
        public void EditTask_UpdatesTaskProperties()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var originalTask = new TodoTask 
            { 
                Title = "Original Task",
                Description = "Original Description",
                Status = Models.TaskStatus.ToDo,
                DueDate = DateTime.Today
            };
            viewModel.AddTask(originalTask);

            var updatedTask = new TodoTask
            {
                Title = "Updated Task",
                Description = "Updated Description",
                Status = Models.TaskStatus.InProgress,
                DueDate = DateTime.Today.AddDays(1)
            };

            // Act
            viewModel.UpdateTask(updatedTask);

            // Assert
            var task = viewModel.InProgressTasks.First();
            Assert.Equal("Updated Task", task.Title);
            Assert.Equal("Updated Description", task.Description);
            Assert.Equal(Models.TaskStatus.InProgress, task.Status);
            Assert.Equal(DateTime.Today.AddDays(1).Date, task.DueDate.Date);
        }

        [Fact]
        public void DeleteTask_RemovesFromCollection()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task = new TodoTask 
            { 
                Title = "Task to Delete",
                Status = Models.TaskStatus.ToDo
            };
            viewModel.AddTask(task);

            // Act
            viewModel.DeleteTask(task);

            // Assert
            Assert.Empty(viewModel.TodoTasks);
            Assert.Empty(viewModel.InProgressTasks);
            Assert.Empty(viewModel.CompletedTasks);
        }

        [Fact]
        public void Task_ChangingStatus_MovesTaskToCorrectCollection()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task = new TodoTask 
            { 
                Title = "Moving Task",
                Status = Models.TaskStatus.ToDo
            };
            viewModel.AddTask(task);

            // Act - Move to InProgress
            task.Status = Models.TaskStatus.InProgress;
            viewModel.UpdateTask(task);

            // Assert
            Assert.Empty(viewModel.TodoTasks);
            Assert.Single(viewModel.InProgressTasks);
            Assert.Empty(viewModel.CompletedTasks);

            // Act - Move to Completed
            task.Status = Models.TaskStatus.Completed;
            viewModel.UpdateTask(task);

            // Assert
            Assert.Empty(viewModel.TodoTasks);
            Assert.Empty(viewModel.InProgressTasks);
            Assert.Single(viewModel.CompletedTasks);
        }

        [Fact]
        public void AddDependency_CreatesValidDependency()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task1 = new TodoTask { Title = "Task 1", Status = Models.TaskStatus.ToDo };
            var task2 = new TodoTask { Title = "Task 2", Status = Models.TaskStatus.ToDo };
            viewModel.AddTask(task1);
            viewModel.AddTask(task2);

            // Act
            viewModel.AddDependency(task2, task1);

            // Assert
            Assert.Equal(task1.TaskID, task2.DependsOnTaskId);
        }

        [Fact]
        public void AddDependency_RejectsCircularDependency()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task1 = new TodoTask { Title = "Task 1", Status = Models.TaskStatus.ToDo };
            var task2 = new TodoTask { Title = "Task 2", Status = Models.TaskStatus.ToDo };
            viewModel.AddTask(task1);
            viewModel.AddTask(task2);
            viewModel.AddDependency(task2, task1);

            // Act & Assert
            Assert.False(viewModel.CanAddDependency(task1, task2));
        }

        [Fact]
        public void UpdateTaskStatus_EnforcesDependencyRules()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var task1 = new TodoTask { Title = "Task 1", Status = Models.TaskStatus.ToDo };
            var task2 = new TodoTask { Title = "Task 2", Status = Models.TaskStatus.ToDo };
            viewModel.AddTask(task1);
            viewModel.AddTask(task2);
            viewModel.AddDependency(task2, task1);

            // Act & Assert
            Assert.False(viewModel.CanUpdateTaskStatus(task2, Models.TaskStatus.InProgress));
            
            // Complete the dependency
            task1.Status = Models.TaskStatus.Completed;
            viewModel.UpdateTask(task1);
            
            // Now task2 should be able to move to InProgress
            Assert.True(viewModel.CanUpdateTaskStatus(task2, Models.TaskStatus.InProgress));
        }

        [Fact]
        public void ExportImport_PreservesTaskData()
        {
            // Arrange
            var viewModel = new TaskViewModel();
            var category = new Category { Name = "Test Category" };
            viewModel.AddCategory(category);

            var task = new TodoTask 
            { 
                Title = "Test Task",
                Description = "Test Description",
                Status = Models.TaskStatus.ToDo,
                DueDate = DateTime.Today,
                Priority = TaskPriority.High,
                Category = category,
                IsRecurring = true,
                RecurrencePattern = new RecurrencePattern
                {
                    Type = RecurrenceType.Weekly,
                    Interval = 1
                }
            };
            viewModel.AddTask(task);

            var tempFile = Path.GetTempFileName();

            try
            {
                // Act
                viewModel.ExportTasks(tempFile);
                viewModel.DeleteTask(task); // Clear the task
                viewModel.ImportTasks(tempFile);

                // Assert
                var importedTask = viewModel.TodoTasks.FirstOrDefault();
                Assert.NotNull(importedTask);
                Assert.Equal("Test Task", importedTask.Title);
                Assert.Equal("Test Description", importedTask.Description);
                Assert.Equal(Models.TaskStatus.ToDo, importedTask.Status);
                Assert.Equal(DateTime.Today.Date, importedTask.DueDate.Date);
                Assert.Equal(TaskPriority.High, importedTask.Priority);
                Assert.True(importedTask.IsRecurring);
                Assert.NotNull(importedTask.RecurrencePattern);
                Assert.Equal(RecurrenceType.Weekly, importedTask.RecurrencePattern.Type);
                Assert.Equal(1, importedTask.RecurrencePattern.Interval);
                Assert.NotNull(importedTask.Category);
                Assert.Equal("Test Category", importedTask.Category.Name);
            }
            finally
            {
                // Cleanup
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }
    }
}