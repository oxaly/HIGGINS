using System.Windows;
using AdvisorVoiceModTool.Models;
using AdvisorVoiceModTool.Services;

namespace AdvisorVoiceModTool.Views;

public partial class ExportValidationWindow:Window
{
    readonly bool canExport;
    public ExportValidationWindow(ValidationResult result,bool offerExport=false)
    {
        InitializeComponent();DataContext=result;
        canExport=offerExport&&!result.HasErrors;
        ActionButton.Content=canExport?LocalizationService.Text("Export"):"OK";
        CancelButton.Visibility=canExport?Visibility.Visible:Visibility.Collapsed;
    }
    void ActionButtonClick(object sender,RoutedEventArgs e){if(canExport)DialogResult=true;else Close();}
}
