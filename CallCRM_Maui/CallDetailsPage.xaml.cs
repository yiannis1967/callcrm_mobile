namespace CallCRM_Maui
{
    public partial class CallDetailsPage : ContentPage
    {
        public CallDetailsPage(CallViewModel call)
        {
            InitializeComponent();

            BindingContext = call;
        }

        private async void Close_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}