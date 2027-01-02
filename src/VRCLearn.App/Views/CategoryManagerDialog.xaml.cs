using System.Windows;
using System.Windows.Input;
using VRCLearn.App.ViewModels;

namespace VRCLearn.App.Views;

public partial class CategoryManagerDialog : DialogWindowBase
{
    public CategoryManagerDialog()
    {
        InitializeComponent();
        Loaded += (_, _) => NewCategoryBox.Focus();
    }

    private CategoryManagerViewModel ViewModel => (CategoryManagerViewModel)DataContext;

    private void OnNewCategoryKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        e.Handled = true;
        AddCategory();
    }

    private void OnAddClick(object sender, RoutedEventArgs e) => AddCategory();

    private void AddCategory()
    {
        ViewModel.AddCategoryCommand.Execute(null);
        if (ViewModel.NameError is null)
        {
            CategoryList.ScrollToEnd();
            ProjectCategories.ScrollToEnd();
        }
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.Commit())
        {
            DialogResult = true;
        }
    }
}
