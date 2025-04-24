using Microsoft.EntityFrameworkCore;
using ToDoTracker.Models;

namespace ToDoTracker.Data
{
    public class ToDoContext : DbContext
    {
        public ToDoContext(DbContextOptions<ToDoContext> options) : base(options)
        {
        }

        public DbSet<TodoTask> Tasks { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<TaskHistory> TaskHistories { get; set; }
        public DbSet<TimeTracking> TimeTrackings { get; set; }
        public DbSet<Goal> Goals { get; set; }
        public DbSet<RecurrencePattern> RecurrencePatterns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TodoTask>(entity =>
            {
                entity.HasKey(e => e.TaskID);
                entity.Property(e => e.Title).IsRequired();
                
                // Configure task dependencies
                entity.HasOne(t => t.DependsOnTask)
                      .WithMany(t => t.DependentTasks)
                      .HasForeignKey(t => t.DependsOnTaskId)
                      .OnDelete(DeleteBehavior.Restrict);  // Don't cascade delete dependencies

                // Configure user relationship
                entity.HasOne(t => t.User)
                      .WithMany(u => u.Tasks)
                      .HasForeignKey(t => t.UserID)
                      .OnDelete(DeleteBehavior.SetNull);  // Set task's UserID to null if user is deleted
            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.CategoryID);
                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<UserProfile>(entity =>
            {
                entity.HasKey(e => e.UserID);
                entity.Property(e => e.Username).IsRequired();
                entity.HasIndex(e => e.Username).IsUnique();  // Ensure usernames are unique
            });

            modelBuilder.Entity<RecurrencePattern>(entity =>
            {
                entity.HasKey(e => e.RecurrencePatternId);
                entity.Property(e => e.Type).IsRequired();
            });

            modelBuilder.Entity<TaskHistory>(entity =>
            {
                entity.HasKey(e => e.HistoryID);
                entity.HasOne(h => h.Task)
                    .WithMany()
                    .HasForeignKey(h => h.TaskID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TimeTracking>(entity =>
            {
                entity.HasKey(e => e.TrackingID);
                entity.HasOne(t => t.Task)
                    .WithMany()
                    .HasForeignKey(t => t.TaskID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Goal>(entity =>
            {
                entity.HasKey(e => e.GoalID);
                entity.Property(e => e.Title).IsRequired();
            });
        }
    }
}