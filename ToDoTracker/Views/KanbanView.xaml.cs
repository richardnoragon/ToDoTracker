using System;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using ToDoTracker.ViewModels;
using ToDoTracker.Models;

namespace ToDoTracker.Views
{
    public partial class KanbanView : UserControl
    {
        private readonly TaskViewModel _viewModel;
        private Point _startPoint;

        public KanbanView(TaskViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
        }

        private void ListView_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                var listView = sender as ListView;
                if (listView?.SelectedItem is TodoTask task)
                {
                    var point = e.GetPosition(null);

                    if (Math.Abs(_startPoint.X - point.X) > SystemParameters.MinimumHorizontalDragDistance ||
                        Math.Abs(_startPoint.Y - point.Y) > SystemParameters.MinimumVerticalDragDistance)
                    {
                        DragDrop.DoDragDrop(listView, task, DragDropEffects.Move);
                    }
                }
            }
        }

        private void TodoTasks_DragOver(object sender, DragEventArgs e)
        {
            _viewModel.HandleDragOver(sender, e, Models.TaskStatus.ToDo);
        }

        private void InProgressTasks_DragOver(object sender, DragEventArgs e)
        {
            _viewModel.HandleDragOver(sender, e, Models.TaskStatus.InProgress);
        }

        private void CompletedTasks_DragOver(object sender, DragEventArgs e)
        {
            _viewModel.HandleDragOver(sender, e, Models.TaskStatus.Completed);
        }

        private void TodoTasks_Drop(object sender, DragEventArgs e)
        {
            _viewModel.HandleDrop(sender, e, Models.TaskStatus.ToDo);
        }

        private void InProgressTasks_Drop(object sender, DragEventArgs e)
        {
            _viewModel.HandleDrop(sender, e, Models.TaskStatus.InProgress);
        }

        private void CompletedTasks_Drop(object sender, DragEventArgs e)
        {
            _viewModel.HandleDrop(sender, e, Models.TaskStatus.Completed);
        }

        private void OpenMarkdownButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TodoTask task)
            {
                _viewModel.OpenMarkdownFile(task);
            }
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(null);
            base.OnPreviewMouseLeftButtonDown(e);
        }
    }
}