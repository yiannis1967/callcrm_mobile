using CallerIDEntities;
using System;
using System.Data.Entity.Infrastructure;
using System.Threading.Tasks;

namespace CallCRM_Maui
{
    public partial class AddCallingTaskPage : ContentPage
    {
        private bool _saving;

        public AddCallingTaskPage()
        {
            InitializeComponent();

            TaskDatePicker.Date = DateTime.Today;
        }

        private async void SaveButton_Clicked(object sender, EventArgs e)
        {
            if (_saving)
                return;

            string contactName = ContactNameEntry.Text?.Trim();

            string phone = PhoneEntry.Text?.Trim();

            if (string.IsNullOrWhiteSpace(contactName))
            {
                await DisplayAlert("Validation", "Please enter a contact name.", "OK");

                return;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                await DisplayAlert("Validation", "Please enter a phone number.", "OK");

                return;
            }

            var app = Application.Current as App;

            if (app?.SignedInUser?.UserID == null)
            {
                await DisplayAlert("Authentication", "You must be signed in to create tasks.", "OK");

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
                DateTime taskDate = TaskDatePicker.Date.Date;

                var task = new CallerTask
                {
                    ContactName = contactName,

                    Description = DescriptionEditor.Text?.Trim(),

                    Identity = IdentityEntry.Text?.Trim(),

                    Type = TypeEntry.Text?.Trim(),

                    Phone = phone,

                    MobilePhone = MobilePhoneEntry.Text?.Trim(),

                    ExtraPhone = ExtraPhoneEntry.Text?.Trim(),

                    TaskDate = taskDate,

                    DueDate = taskDate.Date,



                    TaskUID = Guid.NewGuid().ToString("N")
                };

                App.database.CallerTask.Add(task);

                App.database.SaveChanges();

                App.KeepLogFile($"[MANUAL TASK] Created: " + $"{task.ContactName}, " + $"Phone={task.Phone}, " + $"Date={task.TaskDate}");

                await DisplayAlert("Success", "Calling task created successfully.", "OK");

                await Navigation.PopModalAsync();
            }
            catch (Exception ex)
            {
                App.KeepLogFile("[MANUAL TASK ERROR] " + ex);
                await DisplayAlert("Error", "Unable to save calling task.\n\n" + ex.Message, "OK");
            }
            finally
            {
                _saving = false;
                SaveButton.IsEnabled = true;
            }
        }

        private async void CancelButton_Clicked(object sender, EventArgs e)
        {
            if (_saving)
                return;

            await Navigation.PopModalAsync();
        }
    }
}