using System;
using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using ToDoTracker.Data;
using ToDoTracker.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using System.Threading;
using System.Linq;
using System.Collections.Generic;

namespace ToDoTracker.Services
{
    public class SyncService
    {
        private readonly ToDoContext _context;
        private readonly string _syncFolder;
        private readonly SemaphoreSlim _syncLock = new SemaphoreSlim(1, 1);
        private readonly FileSystemWatcher _watcher;
        private bool _isSyncing = false;

        public SyncService(ToDoContext context)
        {
            _context = context;
            _syncFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ToDoTracker",
                "Sync"
            );
            
            // Ensure sync directory exists
            Directory.CreateDirectory(_syncFolder);

            // Set up file system watcher for sync folder
            _watcher = new FileSystemWatcher(_syncFolder);
            _watcher.Created += OnSyncFileChanged;
            _watcher.Changed += OnSyncFileChanged;
            _watcher.Filter = "*.sync";
            _watcher.EnableRaisingEvents = true;
        }

        public async Task SynchronizeAsync()
        {
            if (_isSyncing) return;

            await _syncLock.WaitAsync();
            try
            {
                _isSyncing = true;

                // Create backup of current state
                var backup = new TaskBackup
                {
                    ExportDate = DateTime.UtcNow,
                    Tasks = await _context.Tasks.Include(t => t.Category)
                                              .Include(t => t.RecurrencePattern)
                                              .ToListAsync(),
                    Categories = await _context.Categories.ToListAsync(),
                    RecurrencePatterns = await _context.RecurrencePatterns.ToListAsync()
                };

                // Save to sync file with timestamp
                string fileName = $"sync_{DateTime.UtcNow:yyyyMMddHHmmss}.sync";
                string filePath = Path.Combine(_syncFolder, fileName);
                
                await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(backup));

                // Process any pending sync files
                await ProcessPendingSyncFilesAsync();
            }
            finally
            {
                _isSyncing = false;
                _syncLock.Release();
            }
        }

        private async void OnSyncFileChanged(object sender, FileSystemEventArgs e)
        {
            if (_isSyncing) return;
            await ProcessPendingSyncFilesAsync();
        }

        private async Task ProcessPendingSyncFilesAsync()
        {
            if (_isSyncing) return;

            await _syncLock.WaitAsync();
            try
            {
                _isSyncing = true;
                var files = Directory.GetFiles(_syncFolder, "*.sync")
                               .OrderBy(f => f)
                               .ToList();

                foreach (var file in files)
                {
                    try
                    {
                        var content = await File.ReadAllTextAsync(file);
                        var backup = JsonSerializer.Deserialize<TaskBackup>(content);

                        if (backup != null)
                        {
                            await MergeChangesAsync(backup);
                        }

                        // Move processed file to backup folder
                        string backupPath = Path.Combine(_syncFolder, "processed", Path.GetFileName(file));
                        string? backupDir = Path.GetDirectoryName(backupPath);
                        if (backupDir != null)
                        {
                            Directory.CreateDirectory(backupDir);
                            File.Move(file, backupPath, true);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log error and continue with next file
                        System.Diagnostics.Debug.WriteLine($"Error processing sync file: {ex.Message}");
                    }
                }
            }
            finally
            {
                _isSyncing = false;
                _syncLock.Release();
            }
        }

        private async Task MergeChangesAsync(TaskBackup backup)
        {
            // Merge categories
            foreach (var category in backup.Categories)
            {
                var existingCategory = await _context.Categories
                    .FirstOrDefaultAsync(c => c.CategoryID == category.CategoryID);

                if (existingCategory == null)
                {
                    _context.Categories.Add(category);
                }
                else
                {
                    _context.Entry(existingCategory).CurrentValues.SetValues(category);
                }
            }

            // Merge recurrence patterns
            foreach (var pattern in backup.RecurrencePatterns)
            {
                var existingPattern = await _context.RecurrencePatterns
                    .FirstOrDefaultAsync(r => r.RecurrencePatternId == pattern.RecurrencePatternId);

                if (existingPattern == null)
                {
                    _context.RecurrencePatterns.Add(pattern);
                }
                else
                {
                    _context.Entry(existingPattern).CurrentValues.SetValues(pattern);
                }
            }

            // Merge tasks
            foreach (var task in backup.Tasks)
            {
                var existingTask = await _context.Tasks
                    .FirstOrDefaultAsync(t => t.TaskID == task.TaskID);

                if (existingTask == null)
                {
                    _context.Tasks.Add(task);
                }
                else
                {
                    // Update only if the incoming task is newer
                    if (task.LastModified > existingTask.LastModified)
                    {
                        _context.Entry(existingTask).CurrentValues.SetValues(task);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}