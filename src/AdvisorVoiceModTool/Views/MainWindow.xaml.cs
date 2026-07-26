using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using AdvisorVoiceModTool.Models;
using AdvisorVoiceModTool.Services;
using AdvisorVoiceModTool.ViewModels;

namespace AdvisorVoiceModTool.Views;
public partial class MainWindow:Window
{
    bool closingConfirmed;
    bool syncingOutputLanguages;
    MainWindowViewModel? observedViewModel;
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged+=(_,_)=>AttachOutputLanguageViewModel();
        Loaded+=(_,_)=>AttachOutputLanguageViewModel();
    }
    void AttachOutputLanguageViewModel()
    {
        if(observedViewModel is not null)observedViewModel.PropertyChanged-=OutputLanguageViewModelChanged;
        observedViewModel=DataContext as MainWindowViewModel;
        if(observedViewModel is not null)observedViewModel.PropertyChanged+=OutputLanguageViewModelChanged;
        RebuildOutputLanguageMenus();
    }
    void OutputLanguageViewModelChanged(object? sender,PropertyChangedEventArgs e)
    {
        if(e.PropertyName==nameof(MainWindowViewModel.OutputLanguageOptions))RebuildOutputLanguageMenus();
        else if(e.PropertyName is nameof(MainWindowViewModel.PrimaryLanguageId) or nameof(MainWindowViewModel.SecondaryLanguageId) or nameof(MainWindowViewModel.Project))SelectCurrentOutputLanguages();
    }
    void RebuildOutputLanguageMenus()
    {
        if(DataContext is not MainWindowViewModel vm)return;
        syncingOutputLanguages=true;
        PrimaryLanguageComboBox.Items.Clear();SecondaryLanguageComboBox.Items.Clear();
        foreach(var choice in vm.OutputLanguageOptions)
        {
            PrimaryLanguageComboBox.Items.Add(CreateOutputLanguageItem(choice,true));
            SecondaryLanguageComboBox.Items.Add(CreateOutputLanguageItem(choice,false));
        }
        SelectCurrentOutputLanguages();
        syncingOutputLanguages=false;
    }
    ComboBoxItem CreateOutputLanguageItem(OutputLanguageChoice choice,bool primary)
    {
        var item=new ComboBoxItem{Content=choice.Label,Tag=choice.Id};
        item.PreviewMouseLeftButtonUp+=(_,e)=>{ApplyOutputLanguageChoice(primary,item);e.Handled=true;};
        return item;
    }
    void ApplyOutputLanguageChoice(bool primary,ComboBoxItem item)
    {
        if(DataContext is not MainWindowViewModel vm||item.Tag is not string id)return;
        syncingOutputLanguages=true;
        if(primary){PrimaryLanguageComboBox.SelectedItem=item;vm.PrimaryLanguageId=id;PrimaryLanguageComboBox.IsDropDownOpen=false;}
        else{SecondaryLanguageComboBox.SelectedItem=item;vm.SecondaryLanguageId=id;SecondaryLanguageComboBox.IsDropDownOpen=false;}
        syncingOutputLanguages=false;
    }
    void SelectCurrentOutputLanguages()
    {
        if(DataContext is not MainWindowViewModel vm)return;
        syncingOutputLanguages=true;
        PrimaryLanguageComboBox.SelectedItem=PrimaryLanguageComboBox.Items.OfType<ComboBoxItem>().FirstOrDefault(x=>Equals(x.Tag,vm.PrimaryLanguageId));
        SecondaryLanguageComboBox.SelectedItem=SecondaryLanguageComboBox.Items.OfType<ComboBoxItem>().FirstOrDefault(x=>Equals(x.Tag,vm.SecondaryLanguageId));
        syncingOutputLanguages=false;
    }
    void PrimaryLanguageSelectionChanged(object sender,SelectionChangedEventArgs e)
    {if(!syncingOutputLanguages&&PrimaryLanguageComboBox.SelectedItem is ComboBoxItem item)ApplyOutputLanguageChoice(true,item);}
    void SecondaryLanguageSelectionChanged(object sender,SelectionChangedEventArgs e)
    {if(!syncingOutputLanguages&&SecondaryLanguageComboBox.SelectedItem is ComboBoxItem item)ApplyOutputLanguageChoice(false,item);}
    void ThemeButtonClick(object sender,RoutedEventArgs e)
    {
        if(DataContext is not MainWindowViewModel vm)return;
        LanguagePanel.Visibility=Visibility.Collapsed;
        if(ThemePanel.Visibility==Visibility.Visible){ThemePanel.Visibility=Visibility.Collapsed;return;}
        ThemeOptionsPanel.Children.Clear();
        ThemeOptionsPanel.Children.Add(ModeItem(LocalizationService.Text("Light"),false,vm));
        ThemeOptionsPanel.Children.Add(ModeItem(LocalizationService.Text("Dark"),true,vm));
        ThemeOptionsPanel.Children.Add(new Separator{Margin=new Thickness(4)});
        foreach(var theme in vm.Themes)ThemeOptionsPanel.Children.Add(ColorItem(theme,vm));
        ThemePanel.Visibility=Visibility.Visible;
    }
    void LanguageButtonClick(object sender,RoutedEventArgs e)
    {
        if(DataContext is not MainWindowViewModel vm)return;
        ThemePanel.Visibility=Visibility.Collapsed;
        if(LanguagePanel.Visibility==Visibility.Visible){LanguagePanel.Visibility=Visibility.Collapsed;return;}
        LanguageOptionsPanel.Children.Clear();
        foreach(var language in vm.UiLanguages)LanguageOptionsPanel.Children.Add(LanguageItem(language.MenuLabel,language.Id,vm));
        LanguagePanel.Margin=new Thickness(0,8,ThemeButton.ActualWidth+8,0);
        LanguagePanel.Visibility=Visibility.Visible;
    }
    MenuItem LanguageItem(string name,string id,MainWindowViewModel vm)
    {
        var item=new MenuItem{Header=$"{(vm.UiLanguageId==id?"●":"　")}  {name}"};
        item.Click+=(_,_)=>{vm.SelectUiLanguage(id);LanguagePanel.Visibility=Visibility.Collapsed;};
        return item;
    }
    MenuItem ModeItem(string name,bool dark,MainWindowViewModel vm)
    {var item=new MenuItem{Header=$"{(ThemeService.IsDarkMode==dark?"●":"　")}  {name}"};item.Click+=(_,_)=>{vm.SelectThemeMode(dark);ThemePanel.Visibility=Visibility.Collapsed;};return item;}
    MenuItem ColorItem(ThemeOption theme,MainWindowViewModel vm)
    {
        var swatch=new Border{Width=14,Height=14,CornerRadius=new CornerRadius(4),Background=theme.PreviewBrush,Margin=new Thickness(0,0,8,0)};
        var label=new TextBlock{Text=LocalizationService.CurrentLanguage=="en"
            ?System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(theme.Id)
            :theme.Name};label.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
        var check=new TextBlock{Text=ThemeService.CurrentThemeId==theme.Id?"●":"　",Width=20};check.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
        var header=new StackPanel{Orientation=Orientation.Horizontal};header.Children.Add(check);header.Children.Add(swatch);header.Children.Add(label);
        var item=new MenuItem{Header=header};item.Click+=(_,_)=>{vm.SelectThemeColor(theme.Id);ThemePanel.Visibility=Visibility.Collapsed;};return item;
    }
    void WindowPreviewMouseDown(object sender,System.Windows.Input.MouseButtonEventArgs e)
    {
        if(ThemePanel.Visibility==Visibility.Visible&&!ThemePanel.IsMouseOver&&!ThemeButton.IsMouseOver)ThemePanel.Visibility=Visibility.Collapsed;
        if(LanguagePanel.Visibility==Visibility.Visible&&!LanguagePanel.IsMouseOver&&!LanguageButton.IsMouseOver)LanguagePanel.Visibility=Visibility.Collapsed;
    }
    void TrackSelectionChanged(object sender,SelectionChangedEventArgs e)
    {if(!IsLoaded)return;_ = Dispatcher.BeginInvoke(new Action(()=>{DetailScrollViewer.ScrollToTop();DetailScrollViewer.InvalidateMeasure();DetailScrollViewer.UpdateLayout();}));}
    void DetailDrop(object s,DragEventArgs e){if(DataContext is MainWindowViewModel vm&&vm.SelectedTrack is{}t&&e.Data.GetData(DataFormats.FileDrop) is string[] f)t.Drop(f);}
    void TrackListDrop(object s,DragEventArgs e){if(DataContext is MainWindowViewModel vm&&vm.SelectedTrack is{}t&&e.Data.GetData(DataFormats.FileDrop) is string[] f)t.Drop(f);}
    void ThumbnailDrop(object s,DragEventArgs e){if(DataContext is MainWindowViewModel vm&&e.Data.GetData(DataFormats.FileDrop) is string[] f)vm.SetThumbnail(f);}
    void IconDrop(object s,DragEventArgs e){if(DataContext is MainWindowViewModel vm&&e.Data.GetData(DataFormats.FileDrop) is string[] f)vm.SetIcon(f);}
    async void OnClosing(object? s,CancelEventArgs e)
    {
        if(DataContext is not MainWindowViewModel vm)return;if(closingConfirmed||!vm.IsDirty){vm.Shutdown();return;}e.Cancel=true;
        var result=ThemedMessageBox.Show(LocalizationService.Text("SaveChanges"),LocalizationService.Text("UnsavedChanges"),MessageBoxButton.YesNoCancel,MessageBoxImage.Question);if(result==MessageBoxResult.Cancel)return;
        if(result==MessageBoxResult.Yes){await vm.SavePendingChanges();if(vm.IsDirty)return;}closingConfirmed=true;_ = Dispatcher.BeginInvoke(new Action(Close));
    }
}
