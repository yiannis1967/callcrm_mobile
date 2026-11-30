using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for EnterTransferToNumberWin.xaml
    /// </summary>
    public partial class EnterTransferToNumberPage : ContentPage, INotifyPropertyChanged
    {
        private readonly TaskCompletionSource<bool> _tcs = new();

        public Task<bool> ResultTask => _tcs.Task;
        public EnterTransferToNumberPage()
        {
            InitializeComponent();
            BindingContext = this;

            //phoneKeyBoard.CallKeyboard = false;
            //phoneKeyBoard.PhoneEntered += PhoneKeyBoard_PhoneEntered;

            //phoneKeyBoard.CallKeyboard = false;
            //phoneKeyBoard.PhoneEntered += PhoneKeyBoard_PhoneEntered;
            //BindingContext = this;
            //phoneKeyBoard.IsFocused = true;
        }

        private void PhoneKeyBoard_PhoneEntered(object sender, string phoneNumber)
        {
            TypedCallNumber = phoneNumber;
            //DialogResult = true;
            //this.Close();
        }

        string _CancelLabel = CallCRM_Maui.Properties.Resource.CancelText;// "Cancel";

        public string CancelLabel
        {
            get => _CancelLabel;
            set
            {
                _CancelLabel = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CancelLabel)));
            }
        }


        string _TypedCallNumber;

        public event PropertyChangedEventHandler PropertyChanged;

        public string TypedCallNumber
        {
            get => _TypedCallNumber;
            set
            {
                _TypedCallNumber = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TypedCallNumber)));

                if (string.IsNullOrWhiteSpace(_TypedCallNumber))
                    CancelLabel = CallCRM_Maui.Properties.Resource.CancelText;// "Cancel";
                else
                    CancelLabel = CallCRM_Maui.Properties.Resource.ClearText;// "Clear";


            }
        }

        //private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        //{


        //    var kc = new System.Windows.Input.KeyConverter();
        //    string chars = kc.ConvertToString(e.Key);


        //    if (chars.Length > 0 && (int)chars.Last() >= 48 && (int)chars.Last() <= 57)
        //    {
        //        int num = (int)chars.Last() - 48;
        //        TypedCallNumber = TypedCallNumber + num.ToString();

        //    }
        //}



        private async void KeyPadButton_Click(object sender, EventArgs e)
        {
            //Button keyButton = sender as Button;

            //char keyPressed = (GetChildLabels(keyButton).FirstOrDefault().Content as string).ToCharArray()[0];

            //if (keyPressed >= 48 && keyPressed <= 57)
            //{
            //    TypedCallNumber = TypedCallNumber + keyPressed;
            //}

            if (sender is Button button)
            {
                TypedCallNumber += button.Text;
            }
        }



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

        private async void cancelBtn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TypedCallNumber))
            {
                _tcs.TrySetResult(false);

                await Navigation.PopModalAsync();
            }
            else
            {
                TypedCallNumber = "";
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            if (!_tcs.Task.IsCompleted)
                _tcs.TrySetResult(false);
        }

        private void Transfer_Click(object sender, EventArgs e)
        {
            //DialogResult = true;
        }
    }
}
