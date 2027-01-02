using System.Windows;
using System.Windows.Controls;
using VRCLearn.Plugin.Sdk;

namespace VRCLearn.Plugin.Template;

public partial class TemplateView : UserControl
{
    private int _count;

    public TemplateView(IPluginContext context)
    {
        InitializeComponent();

        HintText.Text = $"{context.PluginId} {context.PluginVersion} on host {context.HostVersion}";
    }

    private void OnClick(object sender, RoutedEventArgs e)
    {
        _count++;
        CountText.Text = $"Clicked {_count} times";
    }
}
