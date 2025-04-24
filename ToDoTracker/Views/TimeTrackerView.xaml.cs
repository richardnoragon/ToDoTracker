using System.Windows;
using System.Windows.Controls;
using ToDoTracker.ViewModels;

namespace ToDoTracker.Views
{
    public partial class TimeTrackerView : UserControl
    {
        private readonly TimerViewModel _viewModel;

        public TimeTrackerView(TimerViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
        }

        private void StartTimer_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StartTimer();
        }

        private void StopTimer_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StopTimer();
        }

        private void StartPomodoro_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StartPomodoro();
        }

        private void StopPomodoro_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StopPomodoro();
        }
    }
}