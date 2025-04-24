using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Media;
using ToDoTracker.Models;
using ToDoTracker.Data;

namespace ToDoTracker.Services
{
    public class NotificationService
    {
        private readonly ToDoContext _context;
        private readonly DispatcherTimer _checkTimer;
        private readonly SoundPlayer _soundPlayer;
        private readonly TimeSpan _deadlineWarningThreshold = TimeSpan.FromDays(1); // Notify when task is due within 24 hours
        private readonly TimeSpan _staleTaskThreshold = TimeSpan.FromDays(7); // Task is stale if no updates in 7 days

        public NotificationService(ToDoContext context)
        {
            _context = context;
            _checkTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(30) // Check every 30 minutes
            };
            _checkTimer.Tick += CheckTasks;
            _soundPlayer = new SoundPlayer(@"c:\Windows\Media\Windows Notify.wav");

            _checkTimer.Start();
        }

        private void CheckTasks(object? sender, EventArgs e)
        {
            var now = DateTime.Now;
            
            // Check for approaching deadlines
            var approachingDeadlines = _context.Tasks
                .Where(t => t.Status != TaskStatus.Completed &&
                           t.DueDate > now &&
                           t.DueDate <= now.Add(_deadlineWarningThreshold))
                .ToList();

            foreach (var task in approachingDeadlines)
            {
                var timeLeft = task.DueDate - now;
                ShowNotification("Approaching Deadline",
                    $"Task '{task.Title}' is due in {(int)timeLeft.TotalHours} hours.");
            }

            // Check for stale tasks
            var staleTasks = _context.Tasks
                .Where(t => t.Status != TaskStatus.Completed &&
                           t.LastModifiedDate != null &&
                           now.Subtract(t.LastModifiedDate.Value) >= _staleTaskThreshold)
                .ToList();

            foreach (var task in staleTasks)
            {
                var daysSinceUpdate = (now - task.LastModifiedDate!.Value).Days;
                ShowNotification("Stale Task",
                    $"Task '{task.Title}' has had no updates in {daysSinceUpdate} days.");
            }
        }

        private void ShowNotification(string title, string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var notification = new Window
                {
                    Title = title,
                    Width = 300,
                    Height = 150,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    WindowStyle = WindowStyle.ToolWindow,
                    Content = new System.Windows.Controls.TextBlock
                    {
                        Text = message,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(20),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextAlignment = TextAlignment.Center
                    }
                };

                _soundPlayer.Play();
                notification.Show();

                var closeTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(5)
                };
                closeTimer.Tick += (s, e) =>
                {
                    closeTimer.Stop();
                    notification.Close();
                };
                closeTimer.Start();
            });
        }
    }
}