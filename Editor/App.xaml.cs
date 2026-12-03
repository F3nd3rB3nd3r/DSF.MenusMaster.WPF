using System.Windows;
namespace DSF.MenusMaster.Editor;
public partial class App : Application {
    protected override void OnStartup(StartupEventArgs e){
        base.OnStartup(e);
        WorkspaceTheme.Apply(WorkspacePreferences.Load().Theme);
        MainWindow=new ManagedWorkspace();
        MainWindow.Show();
    }
}
