using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace ToDoTracker.Models
{
    public class TodoTask
    {
        public int TaskID { get; set; }
        public required string Title { get; set; }
        public string? Description { get; set; }
        public DateTime DueDate { get; set; }
        public TaskPriority Priority { get; set; }
        public TaskStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? LastModifiedDate { get; set; }
        public string? MarkdownLink { get; set; }
        public TimeSpan? TimeSpent { get; set; }
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        // Category relationship
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        // User relationship
        public int? UserID { get; set; }
        public UserProfile? User { get; set; }

        // Recurring task properties
        public bool IsRecurring { get; set; }
        public RecurrencePattern? RecurrencePattern { get; set; }
        public DateTime? LastRecurrence { get; set; }
        public DateTime? NextRecurrence { get; set; }

        // Task dependencies
        public int? DependsOnTaskId { get; set; }
        public TodoTask? DependsOnTask { get; set; }
        public ICollection<TodoTask> DependentTasks { get; set; } = new List<TodoTask>();

        public bool IsBlocked => DependsOnTaskId.HasValue && DependsOnTask?.Status != TaskStatus.Completed;
    }

    public enum TaskPriority
    {
        Low,
        Medium,
        High
    }

    public enum TaskStatus
    {
        ToDo,
        InProgress,
        Completed
    }

    public class Category
    {
        public int CategoryID { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public string? Color { get; set; }
        public ICollection<TodoTask> Tasks { get; set; } = new List<TodoTask>();
    }

    public class UserProfile
    {
        public int UserID { get; set; }
        public required string Username { get; set; }
        public string? DisplayName { get; set; }
        public string? ThemePreference { get; set; }
        public ICollection<TodoTask> Tasks { get; set; } = new List<TodoTask>();
    }

    public class TaskHistory
    {
        public int HistoryID { get; set; }
        public int TaskID { get; set; }
        public TodoTask Task { get; set; } = null!;
        public DateTime Timestamp { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? PreviousState { get; set; }
        public string? NewState { get; set; }
    }

    public class TimeTracking
    {
        public int TrackingID { get; set; }
        public int TaskID { get; set; }
        public TodoTask Task { get; set; } = null!;
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string? Notes { get; set; }
    }

    public class Goal
    {
        public int GoalID { get; set; }
        public required string Title { get; set; }
        public string? Description { get; set; }
        public DateTime? Deadline { get; set; }
        public int Progress { get; set; }
        public ICollection<TodoTask> LinkedTasks { get; set; } = new List<TodoTask>();
    }

    public class RecurrencePattern
    {
        public int RecurrencePatternId { get; set; }
        public RecurrenceType Type { get; set; }
        public int Interval { get; set; }  // e.g., every 2 days, every 3 weeks
        public DayOfWeek[]? DaysOfWeek { get; set; }  // for weekly recurrence
        public int[]? DaysOfMonth { get; set; }  // for monthly recurrence
        public DateTime? EndDate { get; set; }
        public int? Occurrences { get; set; }
        public DateTime LastUpdated { get; set; }  // Track when the pattern was last processed
    }

    public enum RecurrenceType
    {
        Daily,
        Weekly,
        Monthly,
        Yearly
    }

    public class TaskBackup
    {
        public DateTime ExportDate { get; set; }
        public List<TodoTask> Tasks { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<RecurrencePattern> RecurrencePatterns { get; set; } = new();
        public string ApplicationVersion { get; set; } = "1.0";
    }
}