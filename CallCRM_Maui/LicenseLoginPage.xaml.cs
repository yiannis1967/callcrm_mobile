

using SoftwareLockNet;

namespace CallCRM_Maui.Pages;

public partial class LicenseLoginPage : ContentPage
{
    public Guid CredentialID { get; private set; }

    public TaskCompletionSource<Guid> ResultTask { get; } = new();

    public LicenseLoginPage()
    {
        InitializeComponent();
    }



    private async void LoginClicked(object sender, EventArgs e)
    {
        try
        {
            BusyIndicator.IsVisible = true;
            BusyIndicator.IsRunning = true;

            var resourceGroupManager = Locker.CurrentAppLocker.ResourceGroupManager;

            Guid credentialId = await resourceGroupManager.LoginAsync(UserNameEntry.Text, PasswordEntry.Text);

            if (credentialId != Guid.Empty)
            {   
                CredentialID = credentialId;

                ResultTask.TrySetResult(credentialId);

                await Navigation.PopModalAsync();
            }
            else
            {
                await DisplayAlert("Login Failed", "Invalid username or password.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            BusyIndicator.IsRunning = false;
            BusyIndicator.IsVisible = false;
        }
    }
}