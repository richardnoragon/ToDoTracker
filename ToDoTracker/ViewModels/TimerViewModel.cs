using System;
using System.Linq;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Media;
using ToDoTracker.Models;
using ToDoTracker.Data;

namespace ToDoTracker.ViewModels
{
    public class TimerViewModel : ViewModelBase
    {
        private readonly ToDoContext _context;
        private readonly DispatcherTimer _timer;
        private TodoTask? _currentTask;
        private DateTime? _startTime;
        private TimeSpan _elapsedTime;
        private TimeSpan _pomodoroTime = TimeSpan.FromMinutes(25);
        private TimeSpan _breakTime = TimeSpan.FromMinutes(5);
        private bool _isBreak;
        private bool _isPomodoroActive;
        private readonly SoundPlayer _soundPlayer;

        public TimerViewModel(ToDoContext context)
        {
            _context = context;
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;
            _soundPlayer = new SoundPlayer(@"c:\Windows\Media\Windows Notify.wav");
        }

        public TodoTask? CurrentTask
        {
            get => _currentTask;
            set
            {
                if (SetProperty(ref _currentTask, value))
                {
                    OnPropertyChanged(nameof(CanStartTimer));
                }
            }
        }

        public TimeSpan ElapsedTime
        {
            get => _elapsedTime;
            private set => SetProperty(ref _elapsedTime, value);
        }

        public TimeSpan PomodoroTime
        {
            get => _pomodoroTime;
            set => SetProperty(ref _pomodoroTime, value);
        }

        public TimeSpan BreakTime
        {
            get => _breakTime;
            set => SetProperty(ref _breakTime, value);
        }

        public bool IsTimerRunning => _timer.IsEnabled;
        public bool CanStartTimer => CurrentTask != null;
        public bool IsPomodoroActive
        {
            get => _isPomodoroActive;
            private set => SetProperty(ref _isPomodoroActive, value);
        }

        public string StatusText
        {
            get
            {
                if (!IsTimerRunning) return "Timer stopped";
                if (!IsPomodoroActive) return "Timer running";
                return _isBreak 
                    ? $"On break - {BreakTime - ElapsedTime:mm\\:ss} remaining" 
                    : $"Focus session - {PomodoroTime - ElapsedTime:mm\\:ss} remaining";
            }
        }

        public void StartTimer()
        {
            if (CurrentTask == null) return;

            _startTime = DateTime.Now;
            _timer.Start();
            OnPropertyChanged(nameof(IsTimerRunning));
            OnPropertyChanged(nameof(StatusText));

            // Create new time tracking entry
            var tracking = new TimeTracking
            {
                TaskID = CurrentTask.TaskID,
                Task = CurrentTask,
                StartTime = DateTime.Now
            };
            _context.TimeTrackings.Add(tracking);
            _context.SaveChanges();
        }

        public void StopTimer()
        {
            if (_startTime == null || CurrentTask == null) return;

            _timer.Stop();
            OnPropertyChanged(nameof(IsTimerRunning));
            OnPropertyChanged(nameof(StatusText));

            // Update time tracking entry
            var tracking = _context.TimeTrackings
                .Where(t => t.TaskID == CurrentTask.TaskID && t.EndTime == null)
                .OrderByDescending(t => t.StartTime)
                .FirstOrDefault();

            if (tracking != null)
            {
                tracking.EndTime = DateTime.Now;
                _context.SaveChanges();

                // Update total time spent on task
                CurrentTask.TimeSpent = (CurrentTask.TimeSpent ?? TimeSpan.Zero) + (DateTime.Now - tracking.StartTime);
                _context.SaveChanges();
            }

            ElapsedTime = TimeSpan.Zero;
            _startTime = null;
        }

        public void StartPomodoro()
        {
            if (CurrentTask == null) return;

            IsPomodoroActive = true;
            _isBreak = false;
            ElapsedTime = TimeSpan.Zero;
            StartTimer();
        }

        public void StopPomodoro()
        {
            IsPomodoroActive = false;
            StopTimer();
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
                    Content = new TextBlock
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

                var timer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(5)
                };
                timer.Tick += (s, e) =>
                {
                    timer.Stop();
                    notification.Close();
                };
                timer.Start();
            });
        }

        private void OnPomodoroStateChanged()
        {
            if (_isBreak)
            {
                ShowNotification("Break Time!", 
                    $"Time for a {_breakTime.TotalMinutes} minute break.");
                
                _startTime = DateTime.Now;
                ElapsedTime = TimeSpan.Zero;
                _timer.Start();
            }
            else if (IsPomodoroActive)
            {
                ShowNotification("Pomodoro Session", 
                    $"Starting new {_pomodoroTime.TotalMinutes} minute focus session.");
                
                _startTime = DateTime.Now;
                ElapsedTime = TimeSpan.Zero;
                _timer.Start();
            }
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_startTime == null) return;

            ElapsedTime = DateTime.Now - _startTime.Value;
            OnPropertyChanged(nameof(StatusText));

            if (IsPomodoroActive)
            {
                var targetTime = _isBreak ? BreakTime : PomodoroTime;
                if (ElapsedTime >= targetTime)
                {
                    StopTimer();
                    _isBreak = !_isBreak;
                    
                    if (!_isBreak)
                    {
                        ShowNotification("Break Over!", 
                            "Time to get back to work!");
                    }
                    else
                    {
                        ShowNotification("Time's Up!", 
                            "Great work! Take a break.");
                    }
                    
                    OnPomodoroStateChanged();
                }
            }
        }
    }
}