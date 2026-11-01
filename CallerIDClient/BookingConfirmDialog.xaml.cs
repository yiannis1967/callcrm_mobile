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
using System.Windows.Shapes;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for BookingConfirmDialog.xaml
    /// </summary>
    public partial class BookingConfirmDialog : Window
    {
        public DateTime SelectedDateTime { get; private set; }
        private readonly int _minSlot;

        public BookingConfirmDialog(DateTime bookingDate, int minSlot)
        {
            InitializeComponent();
            _minSlot = minSlot;

            dpDate.SelectedDate = bookingDate.Date;

            for (int h = 0; h < 24; h++)
                cmbHour.Items.Add(h.ToString("00"));

            for (int m = 0; m < 60; m += _minSlot)
                cmbMinute.Items.Add(m.ToString("00"));

            cmbHour.SelectedItem = bookingDate.Hour.ToString("00");
            int minute = ((bookingDate.Minute + _minSlot - 1) / _minSlot) * _minSlot;
            if (minute >= 60)
            {
                minute = 0;

                int hour = bookingDate.Hour + 1;
                if (hour >= 24)
                    hour = 23;

                cmbHour.SelectedItem = hour.ToString("00");
            }
            else
            {
                cmbHour.SelectedItem = bookingDate.Hour.ToString("00");
            }

            cmbMinute.SelectedItem = minute.ToString("00");
        }
        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            DateTime date = dpDate.SelectedDate ?? DateTime.Today;

            int hour = int.Parse(cmbHour.SelectedItem.ToString());
            int minute = int.Parse(cmbMinute.SelectedItem.ToString());

            SelectedDateTime = new DateTime(date.Year, date.Month, date.Day, hour, minute, 0);
            DialogResult = true;
        }



        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

    }
}
