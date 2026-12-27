using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

public class TasksContext : DbContext
{
    public TasksContext() { }

    public TasksContext(DbContextOptions<TasksContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (options.IsConfigured) return;

        string directory = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "TaskManager");
        Directory.CreateDirectory(directory);
        options.UseSqlite(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "tasks.db"),
            DefaultTimeout = 5
        }.ToString());
    }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        EntityTypeBuilder<TaskItem> task = model.Entity<TaskItem>();
        task.HasQueryFilter(t => !t.IsDeleted);
        task.Property(t => t.Title).IsRequired().HasMaxLength(TaskItem.TitleLimit);
        task.Property(t => t.CreatedAt).HasConversion(
            date => date, date => DateTime.SpecifyKind(date, DateTimeKind.Utc));
    }
}

public sealed class PostgresContext : TasksContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseNpgsql("Host=127.0.0.1;Port=5433;Database=tasks;Username=tasks;Password=tasks;Timeout=5");
    }
}
