using System.ComponentModel;
using System.Windows.Input;


namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for SignInWindow.xaml
    /// </summary>
    public partial class SignInWindow : ContentPage, INotifyPropertyChanged
    {
        public SignInWindow()
        {
            InitializeComponent();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            SignUpViewCommand = new Command(() =>
            {
                IsSignUpVisible = true;
                IsSignInVisible = false;
            });

            SignUpCommand = new Command(async () =>
            {
                if (string.IsNullOrWhiteSpace(UserName) ||
                    string.IsNullOrWhiteSpace(Password) ||
                    string.IsNullOrWhiteSpace(ConfirmPassword))
                {
                    await DisplayAlert(
                        "Sign Up Error",
                        "Please fill in all fields.",
                        "OK");

                    return;
                }

                if (Password != ConfirmPassword)
                {
                    await DisplayAlert(
                        "Sign Up Error",
                        "Passwords do not match. Please try again.",
                        "OK");

                    return;
                }

                bool success =
                    await ((App)Application.Current)
                    .SignUpUser(UserName, Password);

                if (!success)
                {
                    await DisplayAlert(
                        "Sign Up Error",
                        "Sign up failed. Please try again.",
                        "OK");

                    return;
                }

                await ((App)Application.Current).GetCalendar();

                if (Navigation.ModalStack.Count > 0)
                    await Navigation.PopModalAsync();
            });

            SignInCommand = new Command(async () =>
            {
                await ((App)Application.Current)
                    .SignInUser(UserName, Password);

                if (string.IsNullOrWhiteSpace(
                    ((App)Application.Current).SignedInUser?.UserID))
                {
                    await DisplayAlert(
                        "Sign In Error",
                        "Sign in failed. Please check your credentials and try again.",
                        "OK");

                    return;
                }

                if (Navigation.ModalStack.Count > 0)
                    await Navigation.PopModalAsync();
            });
            //SignUpCommand = new Command(async () =>
            //{



            //        if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(ConfirmPassword))
            //        {
            //            //MessageBox.Show("Please fill in all fields.", "Sign Up Error", MessageBoxButton.OK, MessageBoxImage.Error);
            //            await DisplayAlert("Sign Up Error", "Please fill in all fields.", "OK");
            //            return;
            //        }
            //        if (Password != ConfirmPassword)
            //        {
            //            await DisplayAlert("Sign Up Error", "Passwords do not match. Please try again.", "OK");
            //            return;
            //        }

            //        if (!await (Application.Current as App).SignUpUser(this.UserName, this.Password))
            //        {
            //            if (string.IsNullOrWhiteSpace((Application.Current as App).SignedInUser?.UserID))
            //            {
            //                //MessageBox.Show("Sign up failed. Please try again.", "Sign Up Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            //                await DisplayAlert("Sign Up Error", "Sign up failed. Please try again.", "OK");
            //                return;
            //            }
            //            else
            //            {
            //                try
            //                {
            //                    //DialogResult = true;

            //                    await (App.Current as App).GetCalendar();
            //                    //Close();
            //                    await Navigation.PopModalAsync();
            //                }
            //                catch (Exception error)
            //                {
            //                }
            //            }
            //        }


            //});

            //SignInCommand = new DelegateCommand
            //{
            //    CanExecuteFunc = () => true,
            //    CommandAction = async (param) =>
            //    {

            //        await (Application.Current as App).SignInUser(this.UserName, this.Password);

            //        if (string.IsNullOrWhiteSpace((Application.Current as App).SignedInUser?.UserID))
            //        {
            //            //MessageBox.Show("Sign in failed. Please check your credentials and try again.", "Sign In Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            //            await DisplayAlert("Sign In Error", "Sign in failed. Please check your credentials and try again.", "OK"); 
            //            return;
            //        }
            //        try
            //        {
            //            //DialogResult = true;
            //            //Close();
            //            await Navigation.PopModalAsync();
            //        }
            //        catch (Exception error)
            //        {
            //        }
            //    }
            //};
            //DataContext = this;
            BindingContext = this;
        }


        void OpenBrowser()
        {

        }




        public event PropertyChangedEventHandler PropertyChanged;


        //Visibility _SignInVisibility = Visibility.Visible;

        bool _isSignInVisible = true;
        public bool IsSignInVisible
        {
            get => _isSignInVisible;
            set
            {
                _isSignInVisible = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(IsSignInVisible)));
            }
        }

        //public Visibility SignInVisibility
        //{
        //    get => _SignInVisibility;
        //    set
        //    {
        //        _SignInVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInVisibility)));
        //    }
        //}


        //Visibility _SignUpVisibility = Visibility.Collapsed;
        bool _isSignUpVisible = false;
        public bool IsSignUpVisible
        {
            get => _isSignUpVisible;
            set
            {
                _isSignUpVisible = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(IsSignUpVisible)));
            }
        }
        //public Visibility SignUpVisibility
        //{
        //    get => _SignUpVisibility;
        //    set
        //    {
        //        _SignUpVisibility = value;
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignUpVisibility)));
        //    }

        //}



        //public string UserName { get; set; }
        private string _userName;
        public string UserName
        {
            get => _userName;
            set
            {
                _userName = value;
                PropertyChanged?.Invoke(this,                    new PropertyChangedEventArgs(nameof(UserName)));
            }
        }
        public string Password { get; set; }
        public ICommand SignUpViewCommand { get; }

        public ICommand SignUpCommand { get; }

        public ICommand SignInCommand { get; }
        public string ConfirmPassword { get;  set; }

        //private void PasswordBox_PasswordChanged(object sender, EventArgs e)
        //{

        //    Password = PasswordBox.Password;
        //}

        //private void ConfirmPasswordBox_PasswordChanged(object sender, EventArgs e)
        //{
        //    ConfirmPassword = ConfirmPasswordBox.Password;
        //}




        private void SignIn_Click(object sender, EventArgs e)
        {

        }
    }
}
