using CallerIDEntities;
using System;
using System.Linq;

namespace CallCRM_Maui
{
    public partial class AddContactPage : ContentPage
    {
        private bool _saving;

        public AddContactPage()
        {
            InitializeComponent();
        }

        private async void Save_Click(object sender, EventArgs e)
        {
            if (_saving)
                return;

            string name = ContactName.Text?.Trim();
            string phone = ContactPhone.Text?.Trim();
            string address = ContactAddress.Text?.Trim();
            string company = ContactCompany.Text?.Trim();
            string email = ContactEmail.Text?.Trim();

            // Validate contact name.
            if (string.IsNullOrWhiteSpace(name))
            {
                await DisplayAlert("Validation", "Please enter a contact name.", "OK");

                return;
            }

            // Validate phone number.
            if (string.IsNullOrWhiteSpace(phone))
            {
                await DisplayAlert("Validation", "Please enter a phone number.", "OK");

                return;
            }

            if (App.database == null)
            {
                await DisplayAlert("Database", "Database is not available.", "OK");

                return;
            }

            _saving = true;
            SaveButton.IsEnabled = false;

            try
            {
                // Check whether the phone already exists.
                var existingPhone = App.database.PhoneNumberSet
                    .FirstOrDefault(x => x.Number == phone);

                if (existingPhone != null)
                {
                    await DisplayAlert("Contact Exists", "A contact with this phone number already exists.", "OK");

                    return;
                }

                // Create contact.
                var contact = new CallingPerson
                {
                    Name = name,
                    Address = address,
                    Company = company,
                    Email = email
                };

                // Add phone number.
                contact.PhoneNumbers.Add(
                    new PhoneNumber
                    {
                        Number = phone
                    });

                // Save contact.
                App.database.CallingPersonSet.Add(contact);

                App.database.SaveChanges();

                App.KeepLogFile($"[CONTACT CREATED] " + $"Name={name}, Phone={phone}");

                await DisplayAlert("Success", "Contact created successfully.", "OK");

                await Navigation.PopModalAsync();
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[ADD CONTACT ERROR] " + ex);
                await DisplayAlert("Error", "Unable to save contact.\n\n" + ex.Message, "OK");
            }
            finally
            {
                _saving = false;
                SaveButton.IsEnabled = true;
            }
        }

        private async void Cancel_Click(object sender, EventArgs e)
        {
            if (_saving)
                return;

            await Navigation.PopModalAsync();
        }
    }
}