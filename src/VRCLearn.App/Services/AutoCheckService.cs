using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VRCLearn.App.ViewModels;
using VRCLearn.Core.Configuration;
using VRCLearn.Core.Vpm;
using VRCLearn.Infrastructure.Storage;

namespace VRCLearn.App.Services;

public sealed class AutoCheckService(
    IServiceProvider services,
    GuiConfigStore configs,
    RepositoryService repositories,
    ILogger<AutoCheckService> logger) : ObservableObject
{
    private bool _isRunning;

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public async Task CheckIfDueAsync()
    {
        var config = configs.Current;

        if (!CheckSchedule.IsDue(config.LastCheckAt, config.CheckFrequency, DateTimeOffset.UtcNow))
        {
            return;
        }

        logger.LogInformation("开始自动检查仓库和插件更新（频率：{Frequency}）", config.CheckFrequency);

        await RunAsync(announce: false);
    }

    public Task CheckNowAsync() => RunAsync(announce: true);

    private async Task RunAsync(bool announce)
    {
        if (IsRunning)
        {
            return;
        }

        IsRunning = true;

        try
        {
            await RefreshRepositoriesAsync(announce);
            await CheckPluginsAsync(announce);
            configs.Current.LastCheckAt = DateTimeOffset.UtcNow;
            configs.Save();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "检查仓库和插件更新失败");
        }
        finally
        {
            IsRunning = false;
        }
    }

    private async Task RefreshRepositoriesAsync(bool announce)
    {
        var count = repositories.List().Count(x => x.Url is not null);
        var timeout = TimeSpan.FromSeconds(20 * Math.Max(1, count));

        using var cancellation = new CancellationTokenSource(timeout);

        try
        {
            var viewModel = services.GetRequiredService<RepositoriesViewModel>();

            if (announce)
            {
                await viewModel.RefreshNowAsync(cancellation.Token);
            }
            else
            {
                await viewModel.RefreshOnStartupAsync(cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            logger.LogWarning(
                "仓库刷新超过 {Seconds} 秒（{Count} 个仓库），继续检查插件更新",
                timeout.TotalSeconds,
                count);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "刷新仓库失败");
        }
    }

    private async Task CheckPluginsAsync(bool announce)
    {
        try
        {
            var viewModel = services.GetRequiredService<PluginsViewModel>();

            if (announce)
            {
                await viewModel.CheckNowAsync();
            }
            else
            {
                await viewModel.CheckOnStartupAsync();
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "检查插件更新失败");
        }
    }
}
