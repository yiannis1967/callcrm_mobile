using System;
using System.Windows;
using System.Windows.Controls;

namespace CallerIDClient.Controls
{
    public partial class PhoneKeyboard : UserControl
    {
        public event Action<string> NumberPressed;
        public event Action CallPressed;
        public event Action ClearPressed;

        public PhoneKeyboard()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                // Raise the NumberPressed event with the button's content
                NumberPressed?.Invoke(button.Content.ToString());
            }
        }

        private void CallButton_Click(object sender, RoutedEventArgs e)
        {
            // Raise the CallPressed event
            CallPressed?.Invoke();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            // Raise the ClearPressed event
            ClearPressed?.Invoke();
        }
    }
}
