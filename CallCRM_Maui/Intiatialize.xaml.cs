using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for Intiatialize.xaml
    /// </summary>
    public partial class IntiatializePopUp : ContentPage
    {
        public IntiatializePopUp()
        {
            InitializeComponent();

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                var culture = System.Globalization.CultureInfo.GetCultureInfo(
                    SipClientSettings.Current.Culture);

                System.Threading.Thread.CurrentThread.CurrentCulture = culture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            }

            //Loaded += IntiatializePopUp_Loaded; 
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            try
            {
                await ((App)Application.Current).GetCalendar();
            }
            catch (Exception ex)
            {
                // Optional
                await DisplayAlert("Initialization Error", ex.Message, "OK");
            }

            // Close popup/page
            await ClosePage();
        }

        private async Task ClosePage()
        {
            if (Navigation.ModalStack.Contains(this))
                await Navigation.PopModalAsync();
            else if (Navigation.NavigationStack.Contains(this))
                await Navigation.PopAsync();
        }


        //private async void IntiatializePopUp_Loaded(object sender, EventArgs e)
        //{
        //    try
        //    {
        //        //MessageBox.Show("Before GetCalendar");
        //        await (App.Current as CallCRM_Maui.App).GetCalendar();
        //        //MessageBox.Show("After GetCalendar");
        //    }
        //    catch (Exception error)
        //    {

        //        //MessageBox.Show($"Error initializing calendar: {error.Message}{Environment.NewLine}{error.InnerException.Message}"  , "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
        //    }
        //    Close();
        //}
    }
}
