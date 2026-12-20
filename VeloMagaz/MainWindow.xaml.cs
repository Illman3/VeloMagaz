
using System.Windows;
using VeloMagaz.Pages;

namespace VeloMagaz
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            MainFrame.Navigate(new LoginPage());
        }
    }
}
