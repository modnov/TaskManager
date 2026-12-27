using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TaskManager.Domain;

namespace TaskManager.Desktop.ViewModels;

public partial class MainViewModel(ITaskRepository repository, ILogger<MainViewModel> logger)
    : ObservableObject
{
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string? _error;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private List<TaskItem> _items = [];
    private bool _initialized;

    [RelayCommand]
    private Task RefreshAsync() => RunAsync(async () =>
    {
        if (!_initialized)
        {
            await repository.InitializeAsync();
            _initialized = true;
        }

        Items = await repository.ListAsync();
    });

    [RelayCommand]
    private Task AddAsync() => RunAsync(async () =>
    {
        TaskItem item;
        try
        {
            item = new TaskItem(Title);
        }
        catch (ArgumentException ex)
        {
            Error = ex.Message;
            return;
        }

        await repository.AddAsync(item);
        Title = "";
        Items = await repository.ListAsync();
    });

    [RelayCommand]
    private Task ToggleAsync(TaskItem item) => RunAsync(async () =>
    {
        await repository.SetCompletedAsync(item.Id, !item.IsCompleted);
        Items = await repository.ListAsync();
    });

    [RelayCommand]
    private Task DeleteAsync(TaskItem item) => RunAsync(async () =>
    {
        await repository.DeleteAsync(item.Id);
        Items = await repository.ListAsync();
    });

    private async Task RunAsync(Func<Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Items = [.. Items];
            ReportError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void ReportError(Exception ex)
    {
        logger.LogError(ex, "Ошибка при работе со списком задач");
        Error = "Не удалось выполнить операцию. Нажмите «Обновить», чтобы проверить список.";
    }
}