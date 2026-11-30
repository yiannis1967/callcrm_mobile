using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for SpeechReognitionWindow.xaml
    /// </summary>
    public partial class SpeechRecognitionWindow : ContentPage, INotifyPropertyChanged
    {
        public SpeechRecognitionWindow()
        {
            InitializeComponent();

            BindingContext = this;
        }

        private static readonly Regex _uintRegex = new Regex("^[0-9]+$");




        private void Entry_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(Amount) && !_uintRegex.IsMatch(Amount))
            {
                Amount = new string(Amount.Where(char.IsDigit).ToArray());
            }
        }

        private void Entry_Completed(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(Amount) && !_uintRegex.IsMatch(Amount))
            {
                Amount = new string(Amount.Where(char.IsDigit).ToArray());
            }
        }

        private string _amount;

        public string Amount
        {
            get => _amount;
            set
            {
                _amount = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(Amount)));
            }
        }
        //public string Amount
        //{
        //    get; set;
        //}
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

        public bool PayUrlVisibility
        {
            get
            {
                return !string.IsNullOrEmpty(PayUrl);
            }
        }

        private async void BuyBtn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(Amount))
            {
                await DisplayAlert("Error", Properties.Resource.InvalildAmountEntered, "OK");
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
                await DisplayAlert("Error", error, "OK");
                return;
            }
            response.EnsureSuccessStatusCode();

            PayUrl = await response.Content.ReadAsStringAsync();


        }

        //private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        //{
        //    Process.Start(new ProcessStartInfo(PayUrl) { UseShellExecute = true });
        //    e.Handled = true;
        //}
        private async void OpenPayUrl_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(PayUrl))
            {
                await Launcher.Default.OpenAsync(PayUrl);
            }
        }
    }
}
