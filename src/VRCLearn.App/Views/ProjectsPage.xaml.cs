using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using VRCLearn.App.ViewModels;

namespace VRCLearn.App.Views;

public partial class ProjectsPage : UserControl
{
    /// <summary>「⋯」菜单当前对应的那一行。</summary>
    private ProjectItemViewModel? _menuProject;

    private readonly DispatcherTimer _unityTimer;

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(ProjectsPage));

    public bool IsCompact => (bool)GetValue(IsCompactProperty);

    public ProjectsPage()
    {
        InitializeComponent();

        _unityTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _unityTimer.Tick += (_, _) => (DataContext as ProjectsViewModel)?.RefreshUnityStates();

        SizeChanged += OnLayoutSizeChanged;
        ProjectActions.SizeChanged += OnLayoutSizeChanged;
        Selectors.SizeChanged += OnLayoutSizeChanged;
        IsVisibleChanged += OnIsVisibleChanged;
        Unloaded += (_, _) => _unityTimer.Stop();
    }

    private void OnLayoutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && IsVisible)
        {
            UpdateLayoutMode();
        }
    }

    // 保留搜索框的最小宽度。切换语言、筛选长分类名或调整窗口大小时重新判断。
    private void UpdateLayoutMode()
    {
        var compact = IsVisible && ActualWidth < 2 * 32 + SearchBox.MinWidth + Selectors.ActualWidth
            + 8 + ProjectActions.ActualWidth;
        if (IsCompact == compact)
        {
            return;
        }

        SetValue(IsCompactProperty, compact);
        Toolbar.Margin = compact ? new Thickness(20, 16, 20, 0) : new Thickness(32, 40, 32, 0);
        EmptyState.Margin = compact ? new Thickness(20, 8, 20, 0) : new Thickness(32, 16, 32, 0);
        ProjectList.Padding = compact ? new Thickness(20, 8, 20, 8) : new Thickness(32, 16, 32, 32);

        // 只移动同一组按钮，离开页面时放回工具栏，避免影响缓存的其他页面。
        if (Window.GetWindow(this) is MainWindow window)
        {
            if (compact)
            {
                Toolbar.Children.Remove(ProjectActions);
                window.HeaderActions.Content = ProjectActions;
            }
            else
            {
                window.HeaderActions.Content = null;
                Toolbar.Children.Add(ProjectActions);
            }
        }
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateLayoutMode();
        if (e.NewValue is true && DataContext is ProjectsViewModel viewModel)
        {
            _ = viewModel.ReloadAsync();
            _unityTimer.Start();
        }
        else
        {
            _unityTimer.Stop();
        }
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (FromButton(e.OriginalSource as DependencyObject))
        {
            return;
        }

        if (sender is FrameworkElement { DataContext: ProjectItemViewModel project }
            && DataContext is ProjectsViewModel viewModel)
        {
            viewModel.OpenCommand.Execute(project);
        }
    }

    private static bool FromButton(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase)
            {
                return true;
            }

            source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { ContextMenu: { } menu } button)
        {
            return;
        }

        _menuProject = button.DataContext as ProjectItemViewModel;
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OnMoreMenuOpening(object sender, ContextMenuEventArgs e) =>
        _menuProject = (sender as FrameworkElement)?.DataContext as ProjectItemViewModel;

    private void OnOpenFolderClick(object sender, RoutedEventArgs e) => Execute(viewModel => viewModel.OpenFolderCommand);

    private void OnRenameClick(object sender, RoutedEventArgs e) => Execute(viewModel => viewModel.RenameCommand);

    private void OnRemoveClick(object sender, RoutedEventArgs e) => Execute(viewModel => viewModel.RemoveCommand);

    private void Execute(Func<ProjectsViewModel, ICommand> pick)
    {
        if (_menuProject is { } project && DataContext is ProjectsViewModel viewModel)
        {
            pick(viewModel).Execute(project);
        }
    }
}
