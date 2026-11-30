using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for PhoneKeyboard.xaml
    /// </summary>
    /// <MetaDataID>{95b21dc8-d376-45bd-b947-873285618cd1}</MetaDataID>
    public partial class PhoneKeyboard : ContentView, INotifyPropertyChanged
    {

        public PhoneKeyboard()
        {
            InitializeComponent();

            this.CallKeyboard = true;
            BindingContext = this;

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            //this.Loaded += PhoneKeyboard_Loaded;

        }

        public bool IsFocused { get; set; }


        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        //private void PhoneKeyboard_Loaded(object sender, EventArgs e)
        //{
        //    hostingWindow = Window.GetWindow(this);

        //    if (hostingWindow != null)
        //    {
        //        IsVisibleChanged += PhoneKeyboard_IsVisibleChanged;
        //    }
        //}

        //private void PhoneKeyboard_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        //{
        //    if (hostingWindow == null)
        //        return;

        //    if (IsVisible)
        //        hostingWindow.KeyDown += Window_KeyDown;
        //    else
        //        hostingWindow.KeyDown -= Window_KeyDown;
        //}


        string _CancelLabel = CallCRM_Maui.Properties.Resource.CancelText;

        public string CancelLabel
        {
            get => _CancelLabel;
            set
            {
                _CancelLabel = value;
                OnPropertyChanged(nameof(CancelLabel));
            }
        }


        string _typedCallNumber = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string TypedCallNumber
        {
            get => _typedCallNumber;
            set
            {
                _typedCallNumber = value;
                OnPropertyChanged(nameof(TypedCallNumber));

                if (string.IsNullOrWhiteSpace(_typedCallNumber))
                    CancelLabel = CallCRM_Maui.Properties.Resource.CancelText;
                else
                    CancelLabel = CallCRM_Maui.Properties.Resource.ClearText;// "Clear";


            }
        }



        //private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        //{

        //    if (!IsFocused)
        //    {
        //        //return;
        //    }

        //    var kc = new System.Windows.Input.KeyConverter();
        //    string chars = kc.ConvertToString(e.Key);


        //    if (chars.Length > 0 && (int)chars.Last() >= 48 && (int)chars.Last() <= 57)
        //    {
        //        int num = (int)chars.Last() - 48;
        //        TypedCallNumber = TypedCallNumber + num.ToString();

        //        e.Handled = true; // Mark the event as handled to prevent further processing    
        //    }


        //}

        private async void KeyPadButton_Click(object sender, EventArgs e)
        {
            if (sender is Button button)
            {
                TypedCallNumber += button.Text;
            }
            //Button keyButton = (Button)sender;

            //var panel = (StackPanel)keyButton.Content;

            //char keyPressed =
            //    ((TextBlock)panel.Children[0]).Text[0];

            //if (char.IsDigit(keyPressed) ||
            //    keyPressed == '*' ||
            //    keyPressed == '#')
            //{
            //    TypedCallNumber += keyPressed;
            //}
            //else if (keyPressed == 'C')
            //{
            //    if (!string.IsNullOrEmpty(TypedCallNumber))
            //        TypedCallNumber = TypedCallNumber.Substring(0, TypedCallNumber.Length - 1);
            //}
        }

        //private async void KeyPadButton_Click(object sender, RoutedEventArgs e)
        //{
        //    Button keyButton = (Button)sender;

        //    var label = GetChildLabels(keyButton).FirstOrDefault();

        //    if (label == null)
        //        return;

        //    char keyPressed = label.Content.ToString()[0];

        //    if (char.IsDigit(keyPressed))
        //    {
        //        TypedCallNumber += keyPressed;
        //    }
        //    else if (keyPressed == 'C')
        //    {
        //        if (!string.IsNullOrEmpty(TypedCallNumber))
        //        {
        //            TypedCallNumber =
        //                TypedCallNumber.Substring(
        //                    0,
        //                    TypedCallNumber.Length - 1);
        //        }
        //    }

        //    //Button keyButton = sender as Button;
        //    //Button btn = (Button)sender;

        //    //char keyPressed = (GetChildLabels(keyButton).FirstOrDefault().Content as string).ToCharArray()[0];

        //    //if (keyPressed >= 48 && keyPressed <= 57)
        //    //{
        //    //    TypedCallNumber = TypedCallNumber + keyPressed;
        //    //}
        //    //if (keyPressed == 'C')
        //    //    TypedCallNumber = TypedCallNumber.Substring(0,TypedCallNumber.Length-1);
        //}

        bool _CallKeyboard;
        public bool CallKeyboard
        {
            get
            {
                return _CallKeyboard;
            }
            set
            {
                _CallKeyboard = value;
                if (_CallKeyboard)
                {
                    HoldVisible = true;
                    OKVisible = false;
                }
                else
                {
                    HoldVisible = false;
                    OKVisible = true;
                }
                //if (_CallKeyboard)
                //{
                //    HoldVisibility = Visibility.Visible;
                //    OKVisibility = Visibility.Collapsed;
                //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HoldVisibility)));
                //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OKVisibility)));
                //}
                //else
                //{
                //    HoldVisibility = Visibility.Collapsed;
                //    OKVisibility = Visibility.Visible;
                //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HoldVisibility)));
                //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OKVisibility)));


                //}

            }
        }

        bool _holdVisible = true;
        public bool HoldVisible
        {
            get => _holdVisible;
            set
            {
                _holdVisible = value;
                OnPropertyChanged(nameof(HoldVisible));
            }
        }

        bool _okVisible;
        public bool OKVisible
        {
            get => _okVisible;
            set
            {
                _okVisible = value;
                OnPropertyChanged(nameof(OKVisible));
            }
        }

        //public Visibility HoldVisibility { get; set; } = Visibility.Visible;

        //public Visibility OKVisibility { get; set; } = Visibility.Collapsed;

        //public static List<Label> GetChildLabels(DependencyObject parent)
        //{
        //    var labels = new List<Label>();
        //    if (parent == null) return labels;

        //    int count = VisualTreeHelper.GetChildrenCount(parent);
        //    for (int i = 0; i < count; i++)
        //    {
        //        DependencyObject child = VisualTreeHelper.GetChild(parent, i);
        //        if (child is Label label)
        //        {
        //            labels.Add(label);
        //        }
        //        labels.AddRange(GetChildLabels(child));
        //    }
        //    return labels;
        //}

        public event PhoneEnteredEventHandler PhoneEntered;

        public event HoldEventHandler Hold;

        private void cancelBtn_Click(object sender, EventArgs e)
        {
            //if (string.IsNullOrWhiteSpace(TypedCallNumber))
            //{
            //    DialogResult = false;
            //    this.Close();
            //}
            //else
            //{
            //    TypedCallNumber = "";
            //}
        }

        private void PoneEntered_Click(object sender, EventArgs e)
        {

            PhoneEntered?.Invoke(this, TypedCallNumber);
        }

    }


    public delegate void HoldEventHandler(object sender, string phoneNumber);

    public delegate void PhoneEnteredEventHandler(object sender, string phoneNumber);




}
