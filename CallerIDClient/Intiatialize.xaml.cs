using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for Intiatialize.xaml
    /// </summary>
    public partial class IntiatializePopUp : Window
    {
        public IntiatializePopUp()
        {
            InitializeComponent();

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            Loaded += IntiatializePopUp_Loaded; 
        }



        private async void IntiatializePopUp_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                //MessageBox.Show("Before GetCalendar");
                await (App.Current as CallerIDClient.App).GetCalendar(this);
                //MessageBox.Show("After GetCalendar");
            }
            catch (Exception error)
            {

                MessageBox.Show($"Error initializing calendar: {error.Message}{Environment.NewLine}{error.InnerException.Message}"  , "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            Close();
        }
    }
}
