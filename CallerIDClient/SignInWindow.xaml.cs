using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// Interaction logic for SignInWindow.xaml
    /// </summary>
    public partial class SignInWindow : Window, INotifyPropertyChanged
    {
        public SignInWindow()
        {
            InitializeComponent();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            SignUpViewCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (o) =>
                {
                    SignUpVisibility = Visibility.Visible;
                    SignInVisibility = Visibility.Collapsed;
                }
            };
            SignUpCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (o) =>
                {

                    if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(ConfirmPassword))
                    {
                        MessageBox.Show("Please fill in all fields.", "Sign Up Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    if (Password != ConfirmPassword)
                    {
                        MessageBox.Show("Passwords do not match. Please try again.", "Sign Up Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (!await (Application.Current as App).SignUpUser(this.UserName, this.Password))
                    {
                        if (string.IsNullOrWhiteSpace((Application.Current as App).SignedInUser?.UserID))
                        {
                            MessageBox.Show("Sign up failed. Please try again.", "Sign Up Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        else
                        {
                            try
                            {
                                DialogResult = true;

                                await (App.Current as App).GetCalendar(this);
                                Close();
                            }
                            catch (Exception error)
                            {
                            }
                        }
                    }

                }
            };

            SignInCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (param) =>
                {

                    await (Application.Current as App).SignInUser(this.UserName, this.Password);

                    if (string.IsNullOrWhiteSpace((Application.Current as App).SignedInUser?.UserID))
                    {
                        MessageBox.Show("Sign in failed. Please check your credentials and try again.", "Sign In Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    try
                    {
                        DialogResult = true;
                        Close();
                    }
                    catch (Exception error)
                    {
                    }
                }
            };
            DataContext = this;
        }


        void OpenBrowser()
        {

        }




        public event PropertyChangedEventHandler PropertyChanged;


        Visibility _SignInVisibility = Visibility.Visible;
        public Visibility SignInVisibility
        {
            get => _SignInVisibility;
            set
            {
                _SignInVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInVisibility)));
            }
        }


        Visibility _SignUpVisibility = Visibility.Collapsed;
        public Visibility SignUpVisibility
        {
            get => _SignUpVisibility;
            set
            {
                _SignUpVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignUpVisibility)));
            }

        }



        public string UserName { get; set; }
        public string Password { get; set; }
        public DelegateCommand SignUpViewCommand { get; }

        public DelegateCommand SignUpCommand { get; }

        public DelegateCommand SignInCommand { get; }
        public string ConfirmPassword { get; private set; }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {

            Password = PasswordBox.Password;
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ConfirmPassword = ConfirmPasswordBox.Password;
        }




        private void SignIn_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
