using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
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
    /// Interaction logic for ContactList.xaml
    /// </summary>
    public partial class ContactList : Window
    {
        public ContactList()
        {
            InitializeComponent();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            DataContext = this;
            //int yiannis = Contacts.Count;

            
        }

        

        public string ContactName;

        public event PropertyChangedEventHandler PropertyChanged;
        public CallingPerson SelectedContact { get; set; }

        public List<CallingPerson> Contacts
        {
            get
            {
                var person = (from callerperson in App.database.CallingPersonSet
                              where callerperson.Name.Contains(ContactName)
                              select callerperson).ToList();
                return person;
            }
            set
            {
                Contacts = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Contacts)));
            }
        }

        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                DialogResult = true;
                Close();
            }
        }

        private void ListBox_MouseDoubleClick()
        {

        }
    }
}
