using System.Windows;
namespace ZoomWidget;
public partial class App : System.Windows.Application
{
}
public static class Bootstrap
{
 [STAThread] public static void Main(string[] args)
 {
  if(args.Contains("--self-test")) { Environment.Exit(SelfTest.Run(args)); return; }
  using var single = new System.Threading.Mutex(true,"Local\\ZoomWidget.Desktop",out bool first);
  if(!first) {System.Windows.MessageBox.Show("ZOOM Widget ya está abierto. Búscalo en la bandeja del sistema.");return;}
  var app = new App(); app.InitializeComponent(); app.Run(new MainWindow());
 }
}
