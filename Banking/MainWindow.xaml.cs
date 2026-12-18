using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Banking.Presentation.ViewModels;

namespace Banking;

public partial class MainWindow : Window
{
    public MainWindow(BankingViewModel viewModel)
    {
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
        DataContext = viewModel;
    }
}
