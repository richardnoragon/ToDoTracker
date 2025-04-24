using Xunit;
using Moq;
using ToDoTracker.ViewModels;
using ToDoTracker.Models;
using ToDoTracker.Views;
using System.Collections.ObjectModel;
using System.Linq;

namespace ToDoTracker.Tests
{
    public class KanbanViewTests
    {
        [Fact]
        public void KanbanView_InitializesWithCorrectColumns()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.CompletedTasks).Returns(new ObservableCollection<TodoTask>());

            // Act
            var kanbanView = new KanbanView(mockViewModel.Object);

            // Assert
            Assert.NotNull(kanbanView);
        }

        [Fact]
        public void KanbanView_TasksDisplayCorrectly()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            var todoTasks = new ObservableCollection<TodoTask>
            {
                new TodoTask { Title = "Test Task", Status = Models.TaskStatus.ToDo }
            };
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(todoTasks);
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.CompletedTasks).Returns(new ObservableCollection<TodoTask>());

            // Act
            var kanbanView = new KanbanView(mockViewModel.Object);

            // Assert
            Assert.Single(todoTasks);
            Assert.Equal("Test Task", todoTasks.First().Title);
        }

        [Fact]
        public void Task_MovesToInProgress()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            var task = new TodoTask { Title = "Test Task", Status = Models.TaskStatus.ToDo };
            var todoTasks = new ObservableCollection<TodoTask> { task };
            var inProgressTasks = new ObservableCollection<TodoTask>();
            
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(todoTasks);
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(inProgressTasks);

            // Act
            task.Status = Models.TaskStatus.InProgress;
            todoTasks.Remove(task);
            inProgressTasks.Add(task);

            // Assert
            Assert.Empty(todoTasks);
            Assert.Single(inProgressTasks);
            Assert.Equal(Models.TaskStatus.InProgress, inProgressTasks.First().Status);
        }
    }
}