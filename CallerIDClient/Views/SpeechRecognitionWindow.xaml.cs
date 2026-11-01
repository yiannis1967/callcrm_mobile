using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CallerIDClient.Views
{
    /// <summary>
    /// Interaction logic for SpeechReognitionWindow.xaml
    /// </summary>
    public partial class SpeechRecognitionWindow : Window, INotifyPropertyChanged
    {
        public SpeechRecognitionWindow()
        {
            InitializeComponent();

            DataContext = this;
        }

        private static readonly Regex _uintRegex = new Regex("^[0-9]+$");

        private void UIntOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !_uintRegex.IsMatch(e.Text);
        }

        private void UIntOnly_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                if (!_uintRegex.IsMatch(text))
                {
                    e.CancelCommand();
                }
            }
            else
            {
                e.CancelCommand();
            }
        }

        private void UIntOnly_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Block space, minus, and other non-digit keys
            if (e.Key == Key.Space || e.Key == Key.OemMinus || e.Key == Key.Subtract)
            {
                e.Handled = true;
            }
        }

        public string Amount
        {
            get; set;
        }
        string _PayUrl;

        public event PropertyChangedEventHandler PropertyChanged;

        public string PayUrl
        {
            get => _PayUrl; private set
            {

                
                _PayUrl = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PayUrl)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PayUrlVisibility)));
                
            }
        }

        public Visibility PayUrlVisibility
        {
            get
            {
                return string.IsNullOrEmpty(PayUrl) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private async void BuyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(Amount))
            {
                System.Windows.MessageBox.Show(Properties.Resource.InvalildAmountEntered);
                return;
            }

            string deviceID = SoftwareLock.Locker.GetWebDeviceID();
            string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;
            int amount = int.Parse(Amount);
            amount = amount * 100;
#if DEBUG
            deviceID = "424645424642464630303041303635332F334B43575242332F434E5753323030313143303253522F334B43575242334E4430434E42303839313337303134334C"; // dinerakis
            string url = $"http://localhost/ArionApplicationsStore/api/ArionAppActivation/CreateSpeechRecognitionTimeOrder?deviceID={deviceID}&appID={appID}&amount={amount}";
#else
            string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/CreateSpeechRecognitionTimeOrder?deviceID={deviceID}&appID={appID}&amount={amount}";
#endif
            url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/CreateSpeechRecognitionTimeOrder?deviceID={deviceID}&appID={appID}&amount={amount}";


            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Get, url);

            var response = await client.SendAsync(request);

            if (response.StatusCode != System.Net.HttpStatusCode.OK)
            {
                string error = await response.Content.ReadAsStringAsync();
                System.Windows.MessageBox.Show(string.Format(error));
                return;
            }
            response.EnsureSuccessStatusCode();

            PayUrl = await response.Content.ReadAsStringAsync();


        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(PayUrl) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}
