using CallerIDEntities;

namespace CallCRM_Maui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
        }

        private async void ImportTasks_Clicked(object sender, EventArgs e)
        {
            try
            {
                var dataImport = new DataImport(typeof(CallerTask));

                dataImport.OnImportObjects = objs =>
                {
                    var tasks = objs.OfType<CallerTask>().ToList();

                    App.database.CallerTask.AddRange(tasks);
                    App.database.SaveChanges();
                };

                await Navigation.PushModalAsync(
                    new NavigationPage(dataImport));
            }
            catch (Exception ex)
            {
                await DisplayAlert("Import Tasks", ex.ToString(), "OK");
            }
        }
    }
}