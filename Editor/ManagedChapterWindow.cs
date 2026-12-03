using System.Windows;
using System.Windows.Controls;
namespace DSF.MenusMaster.Editor;
internal static class ManagedChapterWindow {
    internal static (int First,int Unlocked)? Choose(Window owner){
        var w=new Window{Owner=owner,Title="Chapter labels — explicit offline fixture",Width=470,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new Thickness(16)};w.Content=panel;
        panel.Children.Add(new TextBlock{Text="Populate the five authored labels using original localization and the actual populateItems action. Values are an explicit preview fixture, not your saved progress. The serialized chapterSelected value remains 1. Native selection and navigation are not executed.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
        panel.Children.Add(new TextBlock{Text="First displayed chapter"});var first=new ComboBox{ItemsSource=Enumerable.Range(1,5),SelectedIndex=1,Margin=new Thickness(0,4,0,12)};panel.Children.Add(first);
        panel.Children.Add(new TextBlock{Text="Number of unlocked chapters"});var unlocked=new ComboBox{ItemsSource=Enumerable.Range(1,9),SelectedIndex=2,Margin=new Thickness(0,4,0,12)};panel.Children.Add(unlocked);
        var run=new Button{Content="Populate and preview",IsDefault=true,Padding=new Thickness(10,5,10,5)};panel.Children.Add(run);(int First,int Unlocked)? result=null;run.Click+=(_,_)=>{if(first.SelectedItem is int a&&unlocked.SelectedItem is int b){result=(a,b);w.DialogResult=true;}};w.ShowDialog();return result;
    }
}
