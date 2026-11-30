using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Maui.Controls;
namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for ContactList.xaml
    /// </summary>
    public partial class ContactList : ContentPage
    {
        private readonly TaskCompletionSource<bool> _tcs = new();
        public Task<bool> ResultTask => _tcs.Task;
        public CallingPerson SelectedContact { get; private set; }

        public ContactList()
        {
            InitializeComponent();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            BindingContext = this;
            //int yiannis = Contacts.Count;


        }



        public string ContactName;

        public event PropertyChangedEventHandler PropertyChanged;
        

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

        //private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        //{
        //    if (e.ClickCount == 2)
        //    {
        //        DialogResult = true;
        //        Close();
        //    }
        //}

        private async void ContactTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is CallingPerson person)
            {
                SelectedContact = person;
            }

            _tcs.TrySetResult(true);

            await Navigation.PopModalAsync();
        }
        private async void CollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedContact = e.CurrentSelection.FirstOrDefault() as CallingPerson;

            if (SelectedContact == null)
                return;

            _tcs.TrySetResult(true);

            await Navigation.PopModalAsync();
        }

    }
}
