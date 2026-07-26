using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AdvisorVoiceModTool.Services;

namespace AdvisorVoiceModTool.Views;

public static class ThemedMessageBox
{
    public static MessageBoxResult Show(string message,string? title=null,MessageBoxButton buttons=MessageBoxButton.OK,MessageBoxImage image=MessageBoxImage.None)
    {
        title ??= LocalizationService.Text("Message");
        var result=MessageBoxResult.None;
        var window=new Window{Title=title,Width=460,SizeToContent=SizeToContent.Height,MaxHeight=700,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
        window.SetResourceReference(Window.BackgroundProperty,"SurfaceBrush");window.SetResourceReference(Window.ForegroundProperty,"TextBrush");
        var root=new DockPanel{Margin=new Thickness(18)};
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
        var text=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,MaxWidth=700};text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");root.Children.Add(text);
        foreach(var item in GetButtons(buttons)){var button=new Button{Content=item.Label,MinWidth=72,Margin=new Thickness(3,0,0,0),IsDefault=item.Result is MessageBoxResult.OK or MessageBoxResult.Yes,IsCancel=item.Result is MessageBoxResult.Cancel};if(button.IsDefault&&Application.Current.TryFindResource("PrimaryButtonStyle") is Style primary)button.Style=primary;button.Click+=(_,_)=>{result=item.Result;window.DialogResult=true;};actions.Children.Add(button);}
        window.Content=root;var owner=Application.Current?.Windows.OfType<Window>().FirstOrDefault(x=>x.IsActive)??Application.Current?.MainWindow;if(owner!=null&&owner!=window)window.Owner=owner;
        window.ShowDialog();if(result!=MessageBoxResult.None)return result;return buttons switch{MessageBoxButton.OK=>MessageBoxResult.OK,MessageBoxButton.OKCancel or MessageBoxButton.YesNoCancel=>MessageBoxResult.Cancel,_=>MessageBoxResult.No};
    }
    static IEnumerable<(string Label,MessageBoxResult Result)> GetButtons(MessageBoxButton buttons)=>buttons switch
    {
        MessageBoxButton.OK=>[("OK",MessageBoxResult.OK)],MessageBoxButton.OKCancel=>[("OK",MessageBoxResult.OK),(LocalizationService.Text("Cancel"),MessageBoxResult.Cancel)],
        MessageBoxButton.YesNo=>[(LocalizationService.Text("Yes"),MessageBoxResult.Yes),(LocalizationService.Text("No"),MessageBoxResult.No)],
        MessageBoxButton.YesNoCancel=>[(LocalizationService.Text("Yes"),MessageBoxResult.Yes),(LocalizationService.Text("No"),MessageBoxResult.No),(LocalizationService.Text("Cancel"),MessageBoxResult.Cancel)],_=>[("OK",MessageBoxResult.OK)]
    };
}
