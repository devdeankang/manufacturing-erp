using PaperGreen.Domain.Interfaces;
using System.Security.Policy;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PaperGreen.Wpf;

public partial class MainWindow : Window
{
    private readonly IECountClient _ecount;

    public MainWindow(IECountClient ecount)
    {
        InitializeComponent();
        _ecount = ecount;
    }

    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TbResult.Text = "요청 중...";

            var companyNo = TbCompany.Text.Trim();
            var userId = TbUserId.Text.Trim();            
            var apiCertKey = TbApiCertKey.Text.Trim();
            var zone = TbZone.Text.Trim();

            var raw = await _ecount.LoginRawAsync(companyNo, userId, apiCertKey, zone);

            TbResult.Text = raw;
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }
}