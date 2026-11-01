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

namespace SoftPhone
{
    /// <summary>
    /// Interaction logic for EnterTransferToNumberWin.xaml
    /// </summary>
    public partial class EnterTransferToNumberWin : Window, INotifyPropertyChanged
    {
        public EnterTransferToNumberWin()
        {
            InitializeComponent();

            phoneKeyBoard.CallKeyboard = false;
            phoneKeyBoard.PhoneEntered += PhoneKeyBoard_PhoneEntered;
            DataContext = this;
            phoneKeyBoard.IsFocused = true;
        }

        private void PhoneKeyBoard_PhoneEntered(object sender, string phoneNumber)
        {
            TypedCallNumber = phoneNumber;
            DialogResult = true;
            this.Close();
        }

        string _CancelLabel = CallerIDClient.Properties.Resource.CancelText;// "Cancel";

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
                    CancelLabel = CallerIDClient.Properties.Resource.CancelText;// "Cancel";
                else
                    CancelLabel = CallerIDClient.Properties.Resource.ClearText;// "Clear";


            }
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {


            var kc = new System.Windows.Input.KeyConverter();
            string chars = kc.ConvertToString(e.Key);


            if (chars.Length > 0 && (int)chars.Last() >= 48 && (int)chars.Last() <= 57)
            {
                int num = (int)chars.Last() - 48;
                TypedCallNumber = TypedCallNumber + num.ToString();

            }
        }



        private async void KeyPadButton_Click(object sender, RoutedEventArgs e)
        {
            Button keyButton = sender as Button;

            char keyPressed = (GetChildLabels(keyButton).FirstOrDefault().Content as string).ToCharArray()[0];

            if (keyPressed >= 48 && keyPressed <= 57)
            {
                TypedCallNumber = TypedCallNumber + keyPressed;
            }
           

        }



        public static List<Label> GetChildLabels(DependencyObject parent)
        {
            var labels = new List<Label>();
            if (parent == null) return labels;

            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is Label label)
                {
                    labels.Add(label);
                }
                labels.AddRange(GetChildLabels(child));
            }
            return labels;
        }

        private void cancelBtn_Click(object sender, RoutedEventArgs e)
        {
            if(string.IsNullOrWhiteSpace(TypedCallNumber))
            {
                DialogResult = false;
                this.Close();
            }
            else
            {
                TypedCallNumber = "";
            }
        }

        private void Transfer_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
