using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ToDoTracker.Data;
using ToDoTracker.Services;
using ToDoTracker.ViewModels;

namespace ToDoTracker
{
    public partial class App : Application
    {
        private readonly ServiceProvider _serviceProvider;
        private SyncService? _syncService;

        public App()
        {
            try
            {
                var serviceCollection = new ServiceCollection();
                ConfigureServices(serviceCollection);
                _serviceProvider = serviceCollection.BuildServiceProvider();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Startup error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<ToDoContext>(options =>
                options.UseSqlite("Data Source=TodoTracker.db"));

            services.AddLogging(builder =>
            {
                builder.SetMinimumLevel(LogLevel.Information);
            });

            services.AddSingleton<TaskViewModel>();
            services.AddSingleton<MainWindow>();
            services.AddSingleton<SyncService>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                base.OnStartup(e);

                // Ensure database is created and up to date
                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<ToDoContext>();
                    context.Database.EnsureCreated();
                }

                // Initialize sync service
                _syncService = _serviceProvider.GetRequiredService<SyncService>();

                // Perform initial sync
                Task.Run(async () =>
                {
                    await Task.Delay(5000); // Wait for app to fully start
                    if (_syncService != null)
                    {
                        await _syncService.SynchronizeAsync();
                    }
                });

                // Set up periodic sync
                var syncTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMinutes(5)
                };
                syncTimer.Tick += async (s, e) =>
                {
                    if (_syncService != null)
                    {
                        await _syncService.SynchronizeAsync();
                    }
                };
                syncTimer.Start();

                var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Startup error: {ex.Message}\n\nStack trace:\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }
    }
}

