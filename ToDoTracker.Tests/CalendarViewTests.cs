using Xunit;
using Moq;
using ToDoTracker.ViewModels;
using ToDoTracker.Models;
using ToDoTracker.Views;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;

namespace ToDoTracker.Tests
{
    public class CalendarViewTests
    {
        [Fact]
        public void CalendarView_InitializesCorrectly()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.CompletedTasks).Returns(new ObservableCollection<TodoTask>());

            // Act
            var calendarView = new CalendarView(mockViewModel.Object);

            // Assert
            Assert.NotNull(calendarView);
            Assert.Empty(calendarView.SelectedDateTasks);
        }

        [Fact]
        public void CalendarView_ShowsTasksForSelectedDate()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            var selectedDate = DateTime.Today;
            var task = new TodoTask 
            { 
                Title = "Test Task",
                Status = Models.TaskStatus.ToDo,
                DueDate = selectedDate
            };
            
            var todoTasks = new ObservableCollection<TodoTask> { task };
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(todoTasks);
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.CompletedTasks).Returns(new ObservableCollection<TodoTask>());

            var calendarView = new CalendarView(mockViewModel.Object);

            // Act - Simulate date selection
            var args = new SelectionChangedEventArgs(
                Calendar.SelectedDatesChangedEvent,
                new DateTime[] { },
                new DateTime[] { selectedDate }
            );
            calendarView.MainCalendar.RaiseEvent(args);

            // Assert
            Assert.Single(calendarView.SelectedDateTasks);
            Assert.Equal(task.Title, calendarView.SelectedDateTasks.First().Title);
            Assert.Equal(selectedDate, calendarView.SelectedDateTasks.First().DueDate);
        }

        [Fact]
        public void CalendarView_UpdatesWhenTaskDateChanges()
        {
            // Arrange
            var mockViewModel = new Mock<TaskViewModel>();
            var initialDate = DateTime.Today;
            var newDate = DateTime.Today.AddDays(1);
            
            var task = new TodoTask 
            { 
                Title = "Test Task",
                Status = Models.TaskStatus.ToDo,
                DueDate = initialDate
            };
            
            var todoTasks = new ObservableCollection<TodoTask> { task };
            mockViewModel.Setup(vm => vm.TodoTasks).Returns(todoTasks);
            mockViewModel.Setup(vm => vm.InProgressTasks).Returns(new ObservableCollection<TodoTask>());
            mockViewModel.Setup(vm => vm.CompletedTasks).Returns(new ObservableCollection<TodoTask>());

            var calendarView = new CalendarView(mockViewModel.Object);

            // Act
            task.DueDate = newDate;
            var args = new SelectionChangedEventArgs(
                Calendar.SelectedDatesChangedEvent,
                new DateTime[] { },
                new DateTime[] { newDate }
            );
            calendarView.MainCalendar.RaiseEvent(args);

            // Assert
            Assert.Single(calendarView.SelectedDateTasks);
            Assert.Equal(newDate, calendarView.SelectedDateTasks.First().DueDate);
        }
    }
}