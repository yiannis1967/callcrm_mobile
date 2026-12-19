namespace CallCRM_Maui.Pages;

public partial class LicensePage : ContentPage
{
    public TaskCompletionSource<bool> ResultTask { get; }
        = new();

    public LicensePage(string activationUrl)
    {
        InitializeComponent();

        LicenseWebView.Navigating += LicenseWebView_Navigating;
        LicenseWebView.Navigated += LicenseWebView_Navigated;

        LicenseWebView.Source = activationUrl;
    }

    private void LicenseWebView_Navigating(
        object sender,
        WebNavigatingEventArgs e)
    {
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;
    }

    private async void LicenseWebView_Navigated(
        object sender,
        WebNavigatedEventArgs e)
    {
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        // Adjust according to your license server
        if (e.Url.Contains("ActivationSuccess",
                StringComparison.OrdinalIgnoreCase))
        {
            ResultTask.TrySetResult(true);

            await Navigation.PopModalAsync();
        }
    }

    private async void CloseButton_Clicked(
        object sender,
        EventArgs e)
    {
        ResultTask.TrySetResult(false);

        await Navigation.PopModalAsync();
    }
}
