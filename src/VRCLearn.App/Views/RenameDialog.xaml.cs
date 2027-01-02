using System.Windows;
using VRCLearn.App.Services;
using VRCLearn.Core.Projects;

namespace VRCLearn.App.Views;

public partial class RenameDialog : DialogWindowBase
{
    private readonly Func<string, string?> _validate;

    public RenameDialog(
        string title,
        string currentName,
        string confirmText,
        Func<string, string?>? validate = null)
    {
        InitializeComponent();

        _validate = validate ?? ValidateProjectName;
        Title = title;
        ConfirmButton.Content = confirmText;

        NameBox.Text = currentName;

        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string NewName => NameBox.Text.Trim();

    private static string? ValidateProjectName(string name)
    {
        if (name.Length == 0)
        {
            return LocalizationService.Instance["Templates.Status.NameEmpty"];
        }

        return ProjectService.IsValidName(name)
            ? null
            : LocalizationService.Instance.Format("Templates.Status.NameInvalid", name);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_validate(NewName) is { } error)
        {
            StatusText.Text = error;
            return;
        }

        DialogResult = true;
    }
}
