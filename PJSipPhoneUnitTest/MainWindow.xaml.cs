using pj;

using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PJSipPhoneUnitTest
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {


        public MainWindow()
        {
            InitializeComponent();

            try
            {
                //Phone = new SipPhone(); // Ensure SipPhone is a class, not a namespace
                MessageBox.Show("PJSipPhone started successfully");
                MessageBox.Show("PJSipPhone started successfully with credentials");
            }
            catch (Exception error)
            {
                MessageBox.Show("Error starting PJSipPhone: " + error.Message);
            }
        }

        //public SipPhone Phone { get; } // Ensure SipPhone is a class, not a namespace

        private void button_Click(object sender, RoutedEventArgs e)
        {
            //Phone.MakeCall("6932204045");
            //Phone.MakeCall("6972992632");
        }

        private void AnswerBtn_Click(object sender, RoutedEventArgs e)
        {
            //Phone.AnswerIncomingCall();
        }

        private void HangUpBtn_Click(object sender, RoutedEventArgs e)
        {
          //  if (Phone.CurrentIncomeCall != null)
            {
                // Hang up the current incoming call
                //Phone.HangUp(Phone.CurrentIncomeCall);
            }
          //  else if (Phone.CurrentOutgoingCall != null)
            {
                //Phone.HangUp(Phone.CurrentOutgoingCall);
                // Hang up the current outgoing call
            }
        }

        private void TransferBtn_Click(object sender, RoutedEventArgs e)
        {
            //Phone.Transfer("6932204045");
        }
    }
}
