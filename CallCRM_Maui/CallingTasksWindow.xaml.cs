using CallCRM_Maui.Controllers;
using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;
using CallCRM_Maui.Properties;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for CallingTasksWindow.xaml
    /// </summary>
    public partial class CallingTasksWindow : ContentPage, INotifyPropertyChanged
    {
        public CallingTasksWindow()
        {
            InitializeComponent();

            //Loaded += (_, __) =>
            //{
            //    Left = SystemParameters.WorkArea.Right - ActualWidth;
            //};

            //Closed += OnCallingTasksWindowClosed;
            CallerTasks = new List<CallerTask>(); // callerTasks.OrderBy(x => x.ImportDate).ToList();

            //Loaded += CallingTasksWindow_Loaded;

            //try
            //{
            //    string callID = null;

            //    App.database.CallSet.Where(x => x.CallUID == callID).FirstOrDefault();

            //}
            //catch (Exception dasas)
            //{


            //}



            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            //DateTime? lastTaskDate = null;
            //foreach (CallerTask callerTask in CallerTasks)
            //{
            //    if (lastTaskDate != null && lastTaskDate >= callerTask.ImportDate)
            //    {
            //        callerTask.ImportDate = lastTaskDate.Value + TimeSpan.FromSeconds(1);
            //        App.database.CallerTask.AddOrUpdate(callerTask);
            //    }
            //    lastTaskDate = callerTask.ImportDate;
            //}
            //App.database.SaveChanges();


            DataView = GetCallerTasksDataView();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
            SelectedTaskIndex = 0;


            SignInCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (object param) =>
                {
                    if ((Application.Current as App).SignedInUser?.UserID != null)
                        return;

                    //SignInWindow signInWindow = new SignInWindow();
                    //signInWindow.Owner = this;
                    //signInWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;

                    //signInWindow.ShowDialog();

                    await (Application.Current as App).SignInUser();

                    //if ((Application.Current as App).SignedInUser?.UserID != null)
                    //{
                    //    SignInUser = (Application.Current as App).SignedInUser.UserName;
                    //    List<CallerTask> callerTasks = await this.GetCallerTask();
                    //    SignedIn = true;
                    //    var loadedIds = CallerTasks.Select(y => y.Id).ToList();
                    //    var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();
                    //    CallerTasks.AddRange(newTasks);
                    //    DataView = GetCallerTasksDataView();
                    //    PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                    //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                    //}

                }
            };

            CallNextCommand = new DelegateCommand
            {
                CanExecuteFunc = () => true,
                CommandAction = async (cmdParam) =>
                {

                    try
                    {
                        var row = DataView.Table.Rows.OfType<DataRow>().FirstOrDefault();
                        var callingTask = CallerTasks.Where(x => x.tag == row).FirstOrDefault();


                        //      CallerIDEntities.CallingPerson tt;

                        CallingPerson contact = GetCallingTaskContact(callingTask);
                        //var softPhoneWindow = new SoftPhone(callingTask, contact);


                        //softPhoneWindow.Owner = this;
                        //softPhoneWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        //softPhoneWindow.ShowDialog();
                        await Navigation.PushModalAsync(new SoftPhone(callingTask, contact));

                        var page = new SoftPhone(callingTask, contact);

                        await Navigation.PushModalAsync(page);

                        //var result = await page.WaitForResultAsync();


                        //                        if (softPhoneWindow.DialogResult == true)
                        //if (result)
                        {
                            List<CallerTask> callerTasks = null;

                            callingTask.CallUID = page.IncommingCall?.CallEntity?.CallUID;

                            if (!string.IsNullOrWhiteSpace(page.IncommingCall?.CallEntity.Notes))
                                callerTasks = await TaskCompleted(callingTask.Id, callingTask.CallUID);
                            else
                                callerTasks = await SkipTask(callingTask.Id);


                            await ReloadSelectedDateTasks();
                            return;

                            //CallerTasks.Remove(callingTask);

                            //if (callerTasks != null)
                            //{


                            //    var loadedIds = CallerTasks.Select(y => y.Id).ToList();
                            //    var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();

                            //    CallerTasks.Where(x => !callerTasks.Any(y => x.Id == y.Id)).ToList().ForEach(
                            //        x => CallerTasks.Remove(x)
                            //        );

                            //    CallerTasks.AddRange(newTasks);

                            //    DataView = GetCallerTasksDataView();
                            //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
                            //    PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                            //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                            //}

          
                        }
                        //else
                        //{
                        //    List<CallerTask> callerTasks = null;
                        //    callingTask.CallUID = softPhoneWindow.IncommingCall?.CallEntity?.CallUID;
                        //    if (!string.IsNullOrWhiteSpace(softPhoneWindow.IncommingCall?.CallEntity.Notes))
                        //    {
                        //        callerTasks = await TaskCompleted(callingTask.Id, callingTask.CallUID);
                        //    }
                        //    else
                        //        callerTasks = await SkipTask(callingTask.Id);

                        //    await ReloadSelectedDateTasks();
                        //    return;

                        //    //CallerTasks.Remove(callingTask);


                        //    //if (callerTasks != null)
                        //    //{

                        //    //    CallerTasks.Where(x => !callerTasks.Any(y => x.Id == y.Id)).ToList().ForEach(
                        //    //     x => CallerTasks.Remove(x)
                        //    //     );

                        //    //    var loadedIds = CallerTasks.Select(y => y.Id).ToList();
                        //    //    var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();
                        //    //    CallerTasks.AddRange(newTasks);

                        //    //    DataView = GetCallerTasksDataView();
                        //    //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
                        //    //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                        //    //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                        //    //}

                        //    //if (CallerTasks.Count > 1)
                        //    //{
                        //    //    //DataView.Table.Rows.Remove(row);
                        //    //    //CallerTasks.Remove(callingTask);

                        //    //    //callingTask.ImportDate = CallerTasks.Last().ImportDate + TimeSpan.FromSeconds(1);
                        //    //    //CallerTasks.Add(callingTask);
                        //    //    //var dataRow = DataView.Table.Rows.Add(
                        //    //    // callingTask.TaskName,
                        //    //    // callingTask.TaskDescription,
                        //    //    // callingTask.ImportDate,
                        //    //    // callingTask.Phone,
                        //    //    //callingTask.MobilePhone,
                        //    //    //callingTask.ExtraPhone,
                        //    //    //callingTask.IsCompleted );


                        //    //    //callingTask.tag = dataRow;
                        //    //}

                        //}
                    }
                    catch (Exception error)
                    {
                        (App.Current as App).KeepLogFile($"{DateTime.Now} - Error in CallNextCommand = {error.Message} - InnerException = {error.InnerException} {Environment.NewLine}");

                    }


                }
            };
            //DataContext = this;
            BindingContext = this;


        }



        protected override async void OnAppearing()
        {
            base.OnAppearing();

            (Application.Current as App).SignedInUserChanged += CallingTasksWindow_SignedInUserChanged;

            if ((Application.Current as App).SignedInUser?.UserID != null)
            {
                await RefreshTasks();
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            (Application.Current as App).SignedInUserChanged -= CallingTasksWindow_SignedInUserChanged;

            _ = ReleaseTasks();
        }



        private async Task ReleaseTasks()
        {
            try
            {
                var userId = (Application.Current as App)?.SignedInUser?.UserID;

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    using var client = new HttpClient();

                    await client.GetAsync(
                        $"{SipClientSettings.Current.IPLocalServerForCalls}ReleaseTasks?userID={userId}");
                }
            }
            catch (Exception ex)
            {
                (App.Current as App).KeepLogFile(ex.ToString());
            }
        }


        //public ObservableCollection<CallerTask> CallerTasks { get; } = new();
        public string PendingTasksText
        {
            get
            {
                if (!SelectedDate.HasValue)
                    return "";

                DateTime start = SelectedDate.Value.Date;
                DateTime end = start.AddDays(14);

                return $"{Properties.Resource.FromText} {FirstPendingTaskDate?.ToString("dd/MM/yy")} : {PendingTasksCount} {Properties.Resource.Next14DaysText}";
            }
        }


        public static CallingPerson GetCallingTaskContact(CallerTask callingTask)
        {
            var phonesa = (from PhoneNumber in App.database.PhoneNumberSet
                           where PhoneNumber.Number == callingTask.Phone || PhoneNumber.Number == callingTask.MobilePhone || PhoneNumber.Number == callingTask.ExtraPhone
                           select PhoneNumber).ToList();

            var contacts = (from PhoneNumber in App.database.PhoneNumberSet
                            where PhoneNumber.Number == callingTask.Phone //|| PhoneNumber.Number == callingTask.MobilePhone || PhoneNumber.Number == callingTask.ExtraPhone
                            select PhoneNumber).ToList().Where(x => !string.IsNullOrWhiteSpace(x.Number)).Select(x => x.CallingPerson).ToList();


            var contactTexts = contacts.Select(x => new FuzzyText { Tag = x, Text = x.Name });
            var contactOld = contacts.FirstOrDefault();

            foreach (var contactText in contactTexts.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
            {
                contactText.Ratio = FuzzySharp.Fuzz.PartialRatio(contactText.Text?.ToUpper(), callingTask.ContactName?.ToUpper());
            }
            contactTexts = contactTexts.OrderByDescending(x => x.Ratio).ToList();
            var contact = contactTexts.FirstOrDefault()?.Tag as CallingPerson;

            if (contact == null)
            {
                contact = new CallingPerson();
                contact.Name = callingTask.ContactName;
                contact.PhoneNumbers = new List<PhoneNumber>();


                if (!string.IsNullOrWhiteSpace(callingTask.Phone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.Phone.Trim()) &&
                !contact.PhoneNumbers.Any(x => x.Number == callingTask.Phone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.Phone.Trim() });
                if (!string.IsNullOrWhiteSpace(callingTask.MobilePhone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.MobilePhone.Trim()) &&
                !contact.PhoneNumbers.Any(x => x.Number == callingTask.MobilePhone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.MobilePhone.Trim() });
                if (!string.IsNullOrWhiteSpace(callingTask.ExtraPhone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.ExtraPhone.Trim()) &&
                !contact.PhoneNumbers.Any(x => x.Number == callingTask.ExtraPhone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.ExtraPhone.Trim() });

                //if (!string.IsNullOrWhiteSpace(callingTask.Phone))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.Phone });
                //if (!string.IsNullOrWhiteSpace(callingTask.MobilePhone))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.MobilePhone });
                //if (!string.IsNullOrWhiteSpace(callingTask.ExtraPhone))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.ExtraPhone });

                App.database.CallingPersonSet.AddOrUpdate(contact);
                App.database.SaveChanges();
            }
            else
            {
                var phones = contact.PhoneNumbers.ToList();

                //if (!string.IsNullOrWhiteSpace(callingTask.Phone) && !contact.PhoneNumbers.Any(x => x.Number == callingTask.Phone.Trim()))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.Phone.Trim() });

                //if (!string.IsNullOrWhiteSpace(callingTask.MobilePhone) && !contact.PhoneNumbers.Any(x => x.Number == callingTask.MobilePhone.Trim()))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.MobilePhone.Trim() });

                //if (!string.IsNullOrWhiteSpace(callingTask.ExtraPhone) && !contact.PhoneNumbers.Any(x => x.Number == callingTask.ExtraPhone.Trim()))
                //    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.ExtraPhone.Trim() });


                if (!string.IsNullOrWhiteSpace(callingTask.Phone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.Phone.Trim()) &&
                         !contact.PhoneNumbers.Any(x => x.Number == callingTask.Phone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.Phone.Trim() });

                if (!string.IsNullOrWhiteSpace(callingTask.MobilePhone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.MobilePhone.Trim()) &&
                        !contact.PhoneNumbers.Any(x => x.Number == callingTask.MobilePhone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.MobilePhone.Trim() });

                if (!string.IsNullOrWhiteSpace(callingTask.ExtraPhone) && !App.database.PhoneNumberSet.Any(x => x.Number == callingTask.ExtraPhone.Trim()) &&
                        !contact.PhoneNumbers.Any(x => x.Number == callingTask.ExtraPhone.Trim()))
                    contact.PhoneNumbers.Add(new PhoneNumber() { Number = callingTask.ExtraPhone.Trim() });



                if (phones.Count != contact.PhoneNumbers.Count)
                {
                    App.database.CallingPersonSet.AddOrUpdate(contact);
                    App.database.SaveChanges();
                }
            }

            return contact;
        }


        //private int KeepLogFile(out string filename)
        //{
        //    // Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt";
        //    filename = "";
        //    Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);
        //    int ret_val = 0;

        //    if (reg == null)
        //    {
        //        reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
        //        reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
        //        reg.SetValue("CreateLogs", 0);

        //    }

        //    try
        //    {

        //        string ss = reg.GetValue("CreateLogs").ToString();
        //        int.TryParse(ss, out ret_val);
        //        filename = reg.GetValue("LogFileName").ToString();

        //    }
        //    catch (Exception error)
        //    {



        //    }
        //    reg.Close();
        //    return ret_val;

        //}

        public int PendingTasksCount { get; set; }

        public DateTime? FirstPendingTaskDate { get; set; }


        private async System.Threading.Tasks.Task RefreshTasks()
        {
            SignInUser = (Application.Current as App).SignedInUser.UserName;

            var result = await GetCallerTask();

            SignedIn = true;

            var callerTasks = result.Tasks;

            PendingTasksCount = result.TotalPendingTasks;
            FirstPendingTaskDate = result.FirstPendingTaskDate;

            //var loadedIds = CallerTasks.Select(y => y.Id).ToList();
            //var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();

            CallerTasks.Clear();
            CallerTasks.AddRange(result.Tasks);
            //CallerTasks.AddRange(newTasks);

            DataView = GetCallerTasksDataView();

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
        }

        private void ClearTasks()
        {
            CallerTasks.Clear();

            SignInUser = CallCRM_Maui.Properties.Resource.SignInMenuHeader;

            DataView = GetCallerTasksDataView();

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
        }

        private async void CallingTasksWindow_Loaded(object sender, EventArgs e)
        {
            (Application.Current as App).SignedInUserChanged += CallingTasksWindow_SignedInUserChanged;


            if ((Application.Current as App).SignedInUser?.UserID != null)
            {
                await RefreshTasks();
                //SignInUser = (Application.Current as App).SignedInUser.UserName;
                //var result = await this.GetCallerTask();
                //SignedIn = true;
                //var callerTasks = result.Tasks;

                //PendingTasksCount = result.TotalPendingTasks;
                //FirstPendingTaskDate = result.FirstPendingTaskDate;

                //var loadedIds = CallerTasks.Select(y => y.Id).ToList();
                //var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();
                //CallerTasks.AddRange(newTasks);

                //DataView = GetCallerTasksDataView();
                //PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                //PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));

            }

        }
        private async void CallingTasksWindow_SignedInUserChanged(Controllers.SignedInUserData user)
        {

            if ((Application.Current as App).SignedInUser?.UserID != null)
            {
                await RefreshTasks();
                //SignInUser = (Application.Current as App).SignedInUser.UserName;
                ////List<CallerTask> callerTasks = await this.GetCallerTask();
                //var result = await this.GetCallerTask();
                //SignedIn = true;
                //var callerTasks = result.Tasks;

                //var PendingTasksCount = result.TotalPendingTasks;
                //var FirstPendingTaskDate = result.FirstPendingTaskDate;

                //SignedIn = true;
                //var loadedIds = CallerTasks.Select(y => y.Id).ToList();
                //var newTasks = callerTasks.Where(x => !loadedIds.Contains(x.Id)).ToList();
                //CallerTasks.AddRange(newTasks);
                //DataView = GetCallerTasksDataView();
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
            }
            else
            {
                ClearTasks();
                //CallerTasks.Clear();
                //SignInUser = CallerIDClient.Properties.Resource.SignInMenuHeader;//"Sign In";
                //DataView = GetCallerTasksDataView();
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInUser)));
                //PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));

            }


        }

        private async void OnCallingTasksWindowClosed(object sender, EventArgs e)
        {
            try
            {
                var userId = (Application.Current as App)?.SignedInUser?.UserID;

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    using (var client = new HttpClient())
                    {
                        await client.GetAsync($"{SipClientSettings.Current.IPLocalServerForCalls}ReleaseTasks?userID={userId}");
                    }
                }
            }
            catch (Exception ex)
            {
                (App.Current as App).KeepLogFile(ex.ToString());
            }

            (Application.Current as App).SignedInUserChanged -= CallingTasksWindow_SignedInUserChanged;
            Loaded -= CallingTasksWindow_Loaded;
        }

        //private void OnCallingTasksWindowClosed(object sender, EventArgs e)
        //{
        //    (Application.Current as App).SignedInUserChanged -= CallingTasksWindow_SignedInUserChanged;
        //    Loaded -= CallingTasksWindow_Loaded;

        //}





        public DataView DataView { get; set; }



        public List<CallerTask> CallerTasks { get; } = new List<CallerTask>();
        public int SelectedTaskIndex { get; set; }
        public DelegateCommand SignInCommand { get; }

        public string SignInUser { get; set; } = CallCRM_Maui.Properties.Resource.SignInMenuHeader;//   "Sign In";

        public DelegateCommand CallNextCommand { get; }

        public bool SignedIn { get; private set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public DataView GetCallerTasksDataView()
        {
            // Create a DataTable to hold CallerTask data
            DataTable dataTable = new DataTable();



            var TypeProperties = typeof(CallerTask).GetProperties().Select(x => new PropertyColumnMappingData(x)).Where(x => !x.Ignore).ToList();

            //DataImportMetadata data = SipClientSettings.Current.GetDataImportMetadata(typeof(CallerTask).Name);


            // Define 8 columns based on CallerTask properties
            //dataTable.Columns.Add(Properties.Resource.ContactLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.DescriptionLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.IdentityLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.ImportDateLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.PhoneNumberLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.MobilePhoneLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.ExtraPhoneLabel, typeof(string));
            //dataTable.Columns.Add(Properties.Resource.TypeLabel, typeof(string));


            // Define 3 columns based on CallerTask properties
            dataTable.Columns.Add(Properties.Resource.DataLabel, typeof(string));
            dataTable.Columns.Add(Properties.Resource.DetailsLabel, typeof(string));
            dataTable.Columns.Add(Properties.Resource.PhoneNumberLabel, typeof(string));


            // Populate the DataTable with CallerTasks
            foreach (var task in CallerTasks)
            {
                //var dataRow = dataTable.Rows.Add(
                //    task.ContactName,
                //    task.Description,
                //    task.Identity,
                //     task.TaskDateText,
                //     task.Phone,
                //     task.MobilePhone,
                //     task.ExtraPhone,
                //     task.Type


                // );
                var dataRow = dataTable.Rows.Add(
                    $"{task.ContactName}{Environment.NewLine}{task.Description}{Environment.NewLine}{task.Identity}",
                    $"{task.Type}{Environment.NewLine}{task.TaskDateText}",
                    $"{task.Phone}{Environment.NewLine}{task.MobilePhone}{Environment.NewLine}{task.ExtraPhone}"
                    );

                task.tag = dataRow;


            }

            // Return a DataView for the DataTable
            return dataTable.DefaultView;
        }

        private DateTime? _selectedDate = DateTime.Today;

        public DateTime? SelectedDate
        {
            get => _selectedDate;
            set
            {
                if (_selectedDate == value)
                    return;
                _selectedDate = value;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedDate)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
                _ = RefreshTasksForDate();
            }
        }
        private async Task RefreshTasksForDate()
        {
            if ((Application.Current as App).SignedInUser?.UserID == null)
                return;

            var result = await GetCallerTask();

            PendingTasksCount = result.TotalPendingTasks;
            FirstPendingTaskDate = result.FirstPendingTaskDate;

            CallerTasks.Clear();
            CallerTasks.AddRange(result.Tasks);

            DataView = GetCallerTasksDataView();

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
        }

        public async Task<UserTasksResponse> GetCallerTask()
        {
            try
            {

                if ((Application.Current as App).SignedInUser.UserID == null)
                    return null;
                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}UserTasks?userID={(Application.Current as App).SignedInUser.UserID}&forDate={SelectedDate.ToString()}");
                //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}UserTasks?userID={(Application.Current as App).SignedInUser.UserID}");
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();
                var res = Newtonsoft.Json.JsonConvert.DeserializeObject<UserTasksResponse>(content);
                if (res == null)
                    //return new List<CallerTask>();
                    return new UserTasksResponse
                    {
                        Tasks = new List<CallerTask>()
                    };

                else
                    return res;
            }
            catch (Exception error)
            {

                //return new List<CallerTask>();
                return new UserTasksResponse
                {
                    Tasks = new List<CallerTask>()
                };

            }
        }
        public async void SignUp(string userName, string password)
        {
            var client = new HttpClient();
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignUp?username={userName}&password={password}");
            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SignUp?username={userName}&password={password}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            //string content = await response.Content.ReadAsStringAsync();
            //return Newtonsoft.Json.JsonConvert.DeserializeObject<bool>(content);

        }

        //public async Task<bool> SignOut(string userName)
        //{
        //    var client = new HttpClient();
        //    var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SignOut?username={userName}");
        //    var response = await client.SendAsync(request);
        //    response.EnsureSuccessStatusCode();

        //    string content = await response.Content.ReadAsStringAsync();
        //    return Newtonsoft.Json.JsonConvert.DeserializeObject<bool>(content);

        //}

        public async Task<List<CallerIDEntities.CallerTask>> TaskCompleted(int taskID, string callUID)
        {
            var client = new HttpClient();
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}TaskCompleted?taskID={taskID}&callUID={callUID}");
            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}TaskCompleted?taskID={taskID}&callUID={callUID}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();

            (App.Current as App).KeepLogFile($"TaskCompleted %%%%%%%%%%%%%%%=  {content}");
            return Newtonsoft.Json.JsonConvert.DeserializeObject<List<CallerTask>>(content);
        }

        public async Task<List<CallerIDEntities.CallerTask>> SkipTask(int taskID)
        {
            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}SkipTask?taskID={taskID}");
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}SkipTask?taskID={taskID}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            string content = await response.Content.ReadAsStringAsync();

            (App.Current as App).KeepLogFile($"SkipTask %%%%%%%%%%%%%%%% {content}");


            return Newtonsoft.Json.JsonConvert.DeserializeObject<List<CallerTask>>(content);
        }

        private async Task ReloadSelectedDateTasks()
        {
            var result = await GetCallerTask();

            PendingTasksCount = result.TotalPendingTasks;
            FirstPendingTaskDate = result.FirstPendingTaskDate;

            CallerTasks.Clear();
            CallerTasks.AddRange(result.Tasks);

            DataView = GetCallerTasksDataView();

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataView)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingTasksText)));
        }


    }
}
