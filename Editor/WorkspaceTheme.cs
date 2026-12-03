using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DSF.MenusMaster.Editor;

internal static class WorkspaceTheme {
    public static void Apply(string theme){
        var app=Application.Current;
        // Framework-provided Fluent theme; ThemeMode remains marked experimental in .NET 10.
        // Keep the original Windows theme available as a compatibility choice.
#pragma warning disable WPF0001
        app.ThemeMode=theme switch {"Dark"=>ThemeMode.Dark,"Classic"=>ThemeMode.None,_=>ThemeMode.Light};
#pragma warning restore WPF0001
        bool dark=theme=="Dark";
        Brush ColorBrush(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
        app.Resources["WorkspaceBackground"]=theme=="Classic"?SystemColors.ControlBrush:ColorBrush(dark?"#202124":"#F5F6F8");
        app.Resources["WorkspaceForeground"]=theme=="Classic"?SystemColors.ControlTextBrush:ColorBrush(dark?"#F0F1F4":"#22252B");
        app.Resources["WorkspaceBandBrush"]=ColorBrush(dark?"#292C31":"#E8EBF0");
        app.Resources["WorkspaceBorderBrush"]=ColorBrush(dark?"#454951":"#CCD2DB");
        app.Resources["WorkspaceMutedBrush"]=ColorBrush(dark?"#B8C0CC":"#536070");
        app.Resources["WorkspaceCanvasBrush"]=ColorBrush(dark?"#34373C":"#70747A");
    }
    // Use local sizing, not implicit styles that replace the framework theme.
    public static void Compact(Control control){
        control.MinHeight=0;control.Height=27;control.VerticalAlignment=VerticalAlignment.Center;
        control.Padding=control is ComboBox?new Thickness(4,0,4,0):new Thickness(6,1,6,1);
    }
    // Keep native MenuItem behavior but replace only its top-level presentation.
    // Fluent's fixed template margins cannot be compacted by Height/Padding alone.
    // The label keeps the explicit dynamic foreground from the tested 0.88.2 fix.
    public static void TopLevelMenu(MenuItem item,string label){
        item.Padding=new Thickness(9,2,9,2);
        item.MinHeight=0;
        item.ClearValue(FrameworkElement.HeightProperty);
        item.SetResourceReference(Control.TemplateProperty,"WorkspaceCompactMenuHeader");
        item.SetResourceReference(Control.ForegroundProperty,"WorkspaceForeground");
        var header=new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center};
        header.SetResourceReference(TextBlock.ForegroundProperty,"WorkspaceForeground");
        item.Header=header;
        System.Windows.Automation.AutomationProperties.SetName(item,label);
    }
    public static Button ToolbarButton(Button button,string label){
        // Segoe MDL2 Assets ships with Windows 10 and 11. Keep text as an accessible fallback.
        string icon=label switch{"Open…"=>"\uE8E5","Save project…"=>"\uE74E","Undo"=>"\uE7A7","Redo"=>"\uE7A6","Stored pose"=>"\uE8B3","Preview"=>"\uE890","Object tools"=>"\uE90F","Resources"=>"\uE8B7","Timeline"=>"\uE714","Logic"=>"\uE943","Diagnostics"=>"\uE9D9",_=>"\uE946"};
        Compact(button);button.Margin=new Thickness(0,0,4,0);
        var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(new TextBlock{Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=14,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)});row.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center});button.Content=row;button.ToolTip=label;System.Windows.Automation.AutomationProperties.SetName(button,label);return button;
    }
}
