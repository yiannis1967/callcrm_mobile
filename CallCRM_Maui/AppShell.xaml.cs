using CallerIDEntities;

namespace CallCRM_Maui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
        }

        private async void ImportTasks_Clicked(object sender, EventArgs e)
        {
            try
            {
                var page = new AddCallingTaskPage();

                await Navigation.PushModalAsync(page);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Add Calling Task", ex.Message, "OK");
            }
        }

        private async void AddContact_Clicked(object sender, EventArgs e)
        {
            try
            {
                await Navigation.PushModalAsync(new AddContactPage());
            }
            catch (Exception ex)
            {
                await DisplayAlert("Add Contact", ex.Message, "OK");
            }
        }
    }
}