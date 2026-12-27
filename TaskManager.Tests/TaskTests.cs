using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManager.Desktop;
using TaskManager.Desktop.ViewModels;
using TaskManager.Desktop.Views;
using TaskManager.Domain;
using TaskManager.Infrastructure;
using TaskManager.Tests;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace TaskManager.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}

public class TaskTests
{
    [Fact]
    public void EmptyTitleIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem("  \t"));
    }

    [Fact]
    public void TitleLengthIsLimited()
    {
        Assert.Equal(100, new TaskItem(new string('a', 100)).Title.Length);
        Assert.Throws<ArgumentException>(() => new TaskItem(new string('a', 101)));
    }

    private static async Task<TasksContext> OpenDatabaseAsync()
    {
        TasksContext db = new(new DbContextOptionsBuilder<TasksContext>()
            .UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        return db;
    }

    [Fact]
    public async Task RepositoryPersistsChangesAndHidesDeletedRows()
    {
        await using TasksContext db = await OpenDatabaseAsync();
        TaskRepository repository = new(db);
        await repository.InitializeAsync();
        TaskItem task = new("  Купить хлеб  ");
        await repository.AddAsync(task);
        Assert.Equal("Купить хлеб", Assert.Single(await repository.ListAsync()).Title);
        await repository.SetCompletedAsync(task.Id, true);
        Assert.True(Assert.Single(await repository.ListAsync()).IsCompleted);
        await repository.SetCompletedAsync(task.Id, false);
        Assert.False(Assert.Single(await repository.ListAsync()).IsCompleted);
        await repository.DeleteAsync(task.Id);
        Assert.Empty(await repository.ListAsync());
        Assert.True((await db.Tasks.IgnoreQueryFilters().SingleAsync(TestContext.Current.CancellationToken)).IsDeleted);
    }

    [Fact]
    public async Task FailedSaveKeepsInputAndRetryCreatesOnlyOneRow()
    {
        await using TasksContext db = await OpenDatabaseAsync();
        MainViewModel vm = new(new TaskRepository(db), NullLogger<MainViewModel>.Instance);
        await vm.RefreshCommand.ExecuteAsync(null);
        await db.Database.ExecuteSqlRawAsync("PRAGMA query_only = ON", TestContext.Current.CancellationToken);
        vm.Title = "Повторить";
        await vm.AddCommand.ExecuteAsync(null);
        Assert.NotNull(vm.Error);
        Assert.Equal("Повторить", vm.Title);
        Assert.False(vm.IsBusy);
        await db.Database.ExecuteSqlRawAsync("PRAGMA query_only = OFF", TestContext.Current.CancellationToken);
        await vm.AddCommand.ExecuteAsync(null);
        Assert.Null(vm.Error);
        Assert.Empty(vm.Title);
        Assert.Single(vm.Items);
    }

    [Fact]
    public async Task RefreshRetriesFailedInitialization()
    {
        await using TasksContext db = await OpenDatabaseAsync();
        MainViewModel vm = new(new TaskRepository(db), NullLogger<MainViewModel>.Instance);
        await db.Database.ExecuteSqlRawAsync("PRAGMA query_only = ON", TestContext.Current.CancellationToken);
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.NotNull(vm.Error);
        Assert.False(vm.IsBusy);

        await db.Database.ExecuteSqlRawAsync("PRAGMA query_only = OFF", TestContext.Current.CancellationToken);
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.Null(vm.Error);
        Assert.Empty(vm.Items);
    }

    [AvaloniaFact]
    public async Task EnterValidatesAndAddsAndSpaceToggles()
    {
        await using TasksContext db = await OpenDatabaseAsync();
        MainViewModel vm = new(new TaskRepository(db), NullLogger<MainViewModel>.Instance);
        MainWindow window = new() { DataContext = vm };
        window.Show();
        try
        {
            await vm.RefreshCommand.ExecuteAsync(null);
            TextBox input = window.FindControl<TextBox>("Input")!;
            input.Focus();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.NotNull(vm.Error);
            Assert.Empty(await db.Tasks.ToListAsync(TestContext.Current.CancellationToken));
            window.KeyTextInput("Проверить");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await vm.AddCommand.ExecutionTask!;
            Assert.Null(vm.Error);
            Assert.Equal("Проверить", Assert.Single(vm.Items).Title);
            window.UpdateLayout();
            CheckBox checkbox = window.GetVisualDescendants().OfType<CheckBox>().Single();
            checkbox.Focus();
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            await vm.ToggleCommand.ExecutionTask!;
            Assert.True(Assert.Single(vm.Items).IsCompleted);
        }
        finally
        {
            window.Close();
        }
    }
}