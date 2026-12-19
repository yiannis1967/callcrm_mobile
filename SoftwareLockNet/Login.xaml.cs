using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace SoftwareLockNet;

public partial class LoginPage : ContentPage
{
    private readonly ILoginBackend _backend;
    private bool _busy;
    private bool _codeRequested;
    private readonly TaskCompletionSource<Guid> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Guid CredentialID { get; private set; } = Guid.Empty;
    public Task<Guid> LoginResult => _completion.Task;

    public LoginPage(ILoginBackend backend)
    {
        InitializeComponent();
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        if (_busy) return;
        if (string.IsNullOrWhiteSpace(UserName.Text) || string.IsNullOrWhiteSpace(Password.Text))
        {
            await DisplayAlert("Sign in", "Enter your email and password.", "OK");
            return;
        }
        await RunBusyAsync(async () =>
        {
            var id = await _backend.LoginAsync(UserName.Text.Trim(), Password.Text);
            if (id == Guid.Empty)
                await DisplayAlert("Sign in", "Invalid username or password.", "OK");
            else
                await FinishAsync(id);
        });
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        if (_busy) return;
        var email = UserName.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(Password.Text))
        {
            await DisplayAlert("Registration", "Enter an email and password.", "OK");
            return;
        }
        if (Password.Text != ConfirmPassword.Text)
        {
            await DisplayAlert("Registration", "Passwords do not match.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(ActivationCode.Text))
        {
            await DisplayAlert("Registration", "Enter your verification code.", "OK");
            return;
        }
        await RunBusyAsync(async () =>
        {
            // The server must validate the emailed code before registration.
            if (!await _backend.VerifyEmailCodeAsync(email, ActivationCode.Text.Trim()))
            {
                await DisplayAlert("Registration", "Invalid or expired verification code.", "OK");
                return;
            }
            if (await _backend.UserExistsAsync(email))
            {
                await DisplayAlert("Registration", "This user already exists.", "OK");
                return;
            }
            var id = await _backend.RegisterAsync(email, Password.Text,
                OrganizationName.Text ?? "", Vat.Text ?? "", Address.Text ?? "");
            if (id == Guid.Empty)
                await DisplayAlert("Registration", "Account creation failed.", "OK");
            else
                await FinishAsync(id);
        });
    }

    private void OnCreateAccountClicked(object sender, EventArgs e)
    {
        NewUserPanel.IsVisible = true;
        LoginButton.IsVisible = false;
        CreateAccountButton.IsVisible = false;
        SignInLabel.Text = "Create account";
        Title = "New account";
    }

    private void OnExistingAccountClicked(object sender, EventArgs e)
    {
        NewUserPanel.IsVisible = false;
        LoginButton.IsVisible = true;
        CreateAccountButton.IsVisible = true;
        NoMailReceived.IsVisible = false;
        SignInLabel.Text = "Sign in your account using your credentials or";
        Title = "Sign in";
    }

    private async void OnEmailUnfocused(object sender, FocusEventArgs e)
    {
        if (NewUserPanel.IsVisible && !_codeRequested)
            await SendCodeAsync();
    }

    private async void OnResendCodeClicked(object sender, EventArgs e) => await SendCodeAsync();

    private async Task SendCodeAsync()
    {
        if (_busy || string.IsNullOrWhiteSpace(UserName.Text)) return;
        await RunBusyAsync(async () =>
        {
            await _backend.SendVerificationCodeAsync(UserName.Text.Trim().ToLowerInvariant());
            _codeRequested = true;
            SignInLabel.Text = "We just sent a code to your email";
            NoMailReceived.IsVisible = true;
        });
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        _busy = true;
        try { await action(); }
        catch (Exception ex) { await DisplayAlert("Error", ex.Message, "OK"); }
        finally { _busy = false; }
    }

    private async Task FinishAsync(Guid id)
    {
        CredentialID = id;
        _completion.TrySetResult(id);
        if (Navigation.ModalStack.Contains(this))
            await Navigation.PopModalAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // If dismissed without login, the awaiting caller receives Guid.Empty.
        _completion.TrySetResult(CredentialID);
    }
}

// Implement this interface using your existing ArionAppStore WCF client.
// A server-side verification operation is required for VerifyEmailCodeAsync.
public interface ILoginBackend
{
    Task<Guid> LoginAsync(string email, string password);
    Task<bool> UserExistsAsync(string email);
    Task<Guid> RegisterAsync(string email, string password, string company, string vat, string address);
    Task SendVerificationCodeAsync(string email);
    Task<bool> VerifyEmailCodeAsync(string email, string code);
}
