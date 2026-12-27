using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskManager.Desktop.ViewModels;
using TaskManager.Desktop.Views;
using TaskManager.Domain;
using TaskManager.Infrastructure;

namespace TaskManager.Desktop;

public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ServiceProvider services = new ServiceCollection()
                                       .AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning))
                                       .AddScoped<TasksContext>(_ => desktop.Args?.Contains("--postgres") == true
                                           ? new PostgresContext()
                                           : new TasksContext())
                                       .AddScoped<ITaskRepository, TaskRepository>()
                                       .AddScoped<MainViewModel>()
                                       .BuildServiceProvider(true);
            IServiceScope scope = services.CreateScope();
            MainViewModel vm = scope.ServiceProvider.GetRequiredService<MainViewModel>();
            MainWindow window = new() { DataContext = vm };
            desktop.MainWindow = window;
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                vm.ReportError(e.Exception);
                e.Handled = true;
            };
            window.Opened += async (_, _) => await vm.RefreshCommand.ExecuteAsync(null);
            desktop.Exit += (_, _) =>
            {
                scope.Dispose();
                services.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}