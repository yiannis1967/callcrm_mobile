using CallerIDEntities;
using CallerIDExtensions;

using Microsoft.Graph;
using Azure.Identity;
using Microsoft.Recognizers.Text;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using static System.Net.Mime.MediaTypeNames;


namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for Notes.xaml
    /// </summary>
    public partial class NotesPage : ContentPage, INotifyPropertyChanged
    {

        public NotesPage(CallerIDEntities.CallerTask callerTask, CallerIDEntities.CallingPerson contact, CallerData callerData)
        {
            InitializeComponent();


            CallerData = callerData;
            Contact = contact;
            CallerTask = callerTask;
            //this.WithCall = αnswered;

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }


            //MessageBox.Show($"WithCall = {WithCall.ToString()}");
            tagViewModels = new List<TagViewModel>();
            foreach (var tag in App.database.TagSet.ToList())
                tagViewModels.Add(new TagViewModel(tag, tagViewModels));

            Tags = tagViewModels;

            BindingContext = this;
            //MessageBox.Show("1");
            CommentsBox.Focus();


            //this.KeyDown += NotesDialog_KeyDown;
            //this.PreviewTextInput += NotesDialog_PreviewTextInput;

            Task.Run(async () =>
            {
                var cale = await (App.Current as App).GetCalendar();

            });

        }


        public CallerData CallerData { get; }

        CallingPerson Contact = null;
        //public NotesDialog(CallingPerson contact)
        //{
        //    Contact = contact;
        //}
        //public NotesDialog(bool? answered, CallingPerson contact)
        //{
        //    this.WithCall = answered;
        //    Contact = contact;
        //}

        public bool TaskBtnVisible
        {
            get
            {
                if (CallerTask != null)
                    return true;
                else
                    return false;

            }
        }

        //protected override void OnPreviewKeyDown(KeyEventArgs e)
        //{
        //    var selectedTag = FilteredTags.Where(x => x.IsSelected).FirstOrDefault();
        //    if (e.Key == Key.Enter && PopupFrame.IsOpen)
        //    {
        //        if (selectedTag != null)
        //            SelectedTag = selectedTag.Tag;
        //        else
        //        {
        //            if (FilterText.Length > 0)
        //                SelectedTag = newTag(FilterText);
        //        }

        //        PopupFrame.IsOpen = false;
        //        e.Handled = true;

        //    }
        //    if (e.Key == Key.Back && PopupFrame.IsOpen)
        //    {
        //        if (FilterText.Length > 0)
        //        {

        //            try
        //            {
        //                FilterText = _FilterText.Substring(0, _FilterText.Length - 1);   // Append the character to FilterText
        //            }
        //            catch (System.Exception error)
        //            {


        //            }
        //            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));
        //        }
        //        e.Handled = true;

        //    }
        //    if (e.Key == Key.Down && PopupFrame.IsOpen)
        //    {

        //        if (selectedTag == null)
        //            FilteredTags.FirstOrDefault()?.Selected();
        //        else
        //        {
        //            var index = FilteredTags.IndexOf(selectedTag);
        //            if (index + 1 < FilteredTags.Count)
        //            {
        //                FilteredTags[index + 1].Selected();
        //            }
        //        }

        //    }
        //    if (e.Key == Key.Up && PopupFrame.IsOpen)
        //    {
        //        selectedTag = FilteredTags.Where(x => x.IsSelected).FirstOrDefault();
        //        if (selectedTag != null)
        //        {
        //            var index = FilteredTags.IndexOf(selectedTag);
        //            if (index - 1 >= 0)
        //            {
        //                FilteredTags[index - 1].Selected();
        //            }

        //        }


        //    }


        //    base.OnPreviewKeyDown(e);
        //}

        private Tag newTag(string filterText)
        {
            if (filterText == null)
                return null;
            var tag = Tags?.Where(x => x.Name.ToLower() == filterText).FirstOrDefault();
            if (tag == null)
            {
                Tag newTag = new Tag() { Name = filterText };

                App.database.TagSet.Add(newTag);
                App.database.SaveChanges();
                tag = new TagViewModel(newTag, tagViewModels);
                Tags.Add(tag);
            }
            return tag.Tag;
        }

        //private void NotesDialog_KeyDown(object sender, KeyEventArgs e)
        //{



        //    if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        //    {
        //        if (e.Key == Key.D2)
        //        {
        //            TagsWindow tagsWindow = new TagsWindow();
        //            tagsWindow.Owner = this;
        //            tagsWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        //            e.Handled = true;
        //            foreach (var tag in Tags)
        //                tag.IsSelected = false;

        //            PopupFrame.IsVisible = true;
        //            FilterText = null;
        //            _SelectedTag = null;
        //            //tagsWindow.ShowDialog();
        //            //if (tagsWindow.DialogResult == true)
        //            //{
        //            //Task.Run(() =>
        //            //{
        //            //    System.Threading.Thread.Sleep(1000);
        //            //    Dispatcher.BeginInvoke((System.Action)(() =>
        //            //    {

        //            //        this.Tags=  App.database.TagSet.ToList();

        //            //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));


        //            //    }));
        //            //});
        //            //}
        //        }
        //    }

        //}
        CallerIDEntities.Tag _SelectedTag;
        //public CallerIDEntities.Tag SelectedTag
        //{
        //    get => _SelectedTag;
        //    set
        //    {
        //        if (_SelectedTag != value)
        //        {
        //            _SelectedTag = value;
        //            if (_SelectedTag != null)
        //            {
        //                int newCaret = CommentsBox.CaretIndex + ("@" + _SelectedTag.Name).Length;

        //                string comments = CommentsBox.Text;
        //                comments = comments.Insert(CommentsBox.CaretIndex, "@" + _SelectedTag.Name);
        //                CommentsBox.Text = comments;
        //                CommentsBox.CaretIndex = newCaret;
        //                PopupFrame.IsVisible = false;
        //                _FilterText = null;
        //                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));
        //            }
        //        }
        //    }
        //}

        public List<TagViewModel> FilteredTags
        {
            get
            {
                if (Tags == null)
                    Tags = new List<TagViewModel>();
                if (_FilterText == null)
                {
                    return Tags.Take(4).ToList();
                }
                else
                {
                    return Tags.ToList().Where(x => x.Name.ToLower().Contains(_FilterText.ToLower())).ToList();
                }
            }
        }


        //private void NotesDialog_PreviewTextInput(object sender, TextCompositionEventArgs e)
        //{
        //    if (PopupFrame.IsOpen)
        //    {

        //        e.Handled = true;
        //        char typedChar = e.Text[0]; // Get the first character from the input
        //        FilterText = _FilterText + typedChar;   // Append the character to FilterText
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));

        //        //Task.Run(() =>
        //        //{
        //        //    System.Threading.Thread.Sleep(1000);
        //        //    Dispatcher.BeginInvoke((System.Action)(() =>
        //        //    {

        //        //        this.Tags=  App.database.TagSet.ToList();

        //        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));


        //        //    }));
        //        //});
        //    }
        //}

        string _FilterText;
        public string FilterText
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_FilterText))
                    return "type search key word";
                else
                    return _FilterText;
            }
            set
            {
                _FilterText = value;

                FilterTextCtrl.Text = FilterText;
                FilterTextCtrl.Opacity = FilterTextOpacity;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilterText)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));

            }
        }

        public double FilterTextOpacity
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_FilterText))
                    return 0.7;
                else
                    return 1;
            }
        }



        string _callComments;
        public event PropertyChangedEventHandler PropertyChanged;
        public string callComments
        {
            get
            {
                return CommentsBox.Text;
            }
            set
            {
                CommentsBox.Text = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(callComments)));
            }

        }










        public CallerTask CallerTask { get; }

        private List<TagViewModel> tagViewModels;
        internal bool? WithCall;



        public List<TagViewModel> Tags { get; set; }
        public string SelectedTagName { get; private set; }

        //private void GetOutlookContacts()
        //{




        //    Microsoft.Office.Interop.Outlook.Items OutlookItems;
        //    Microsoft.Office.Interop.Outlook.Application outlookObj = new Microsoft.Office.Interop.Outlook.Application();
        //    MAPIFolder Folder_Contacts;
        //    Folder_Contacts = (MAPIFolder)outlookObj.Session.GetDefaultFolder(OlDefaultFolders.olFolderContacts);
        //    OutlookItems = Folder_Contacts.Items;
        //    MessageBox.Show("Wykryto kontaktów: " + OutlookItems.Count.ToString());

        //    for (int i = 0; i < OutlookItems.Count; i++)
        //    {
        //        Microsoft.Office.Interop.Outlook.ContactItem contact = (Microsoft.Office.Interop.Outlook.ContactItem)OutlookItems[i + 1];
        //        //sNazwa = contact.FullName;
        //        //sFirma = contact.CompanyName;
        //        //sAdress = contact.BusinessAddressStreet;
        //        //sMiejscowosc = contact.BusinessAddressPostalCode + " " + contact.BusinessAddressCity;
        //        //sEmail = contact.Email1Address;
        //        //dataGridView1.Rows.Add(sNazwa, sFirma, sAdress, sMiejscowosc, sEmail);




        //    }
        //}


        public static GraphServiceClient Create()
        {
            var scopes = new[] { "https://graph.micorsoft.com/.default" };
            var tenantId = "";
            var clientId = "";
            var clientSecret = "";

            var clientSecretCredential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            var graphClient = new GraphServiceClient(clientSecretCredential, scopes);

            return graphClient;
        }
        private readonly TaskCompletionSource<bool> _result = new();

        private async void Button_Click(object sender, EventArgs e)
        {

            //MessageBox.Show("here ok");
            //DialogResult = true;
            //Close();
            _result.TrySetResult(true);
            await Navigation.PopModalAsync();

        }

        private async void ClosePopup_Click(object sender, EventArgs e)
        {

        }

        int FindDateInString(string datestr, out int len, out string dateFound)
        {

            len = 0;
            dateFound = "";
            //string pattern = @"\b(?:\d{1,2}[-/]\d{1,2}[-/]\d{2,4}|\w+\s\d{1,2},\s\d{4})\b";

            string pattern = @"\b\d{1,2}[-/]\d{1,2}[-/]\d{2,4}\s+\d{1,2}:\d{2}(:\d{2})?\b";




            //MatchCollection matches = Regex.Matches(datestr, pattern);

            //foreach (Match match1 in matches)
            //{
            //    if (DateTime.TryParse(match1.Value, out DateTime dateTime))
            //    {
            //        Console.WriteLine($"DateTime found: {dateTime}");
            //        Console.WriteLine($"Original text: {match1.Value}");
            //        Console.WriteLine($"Position: {match1.Index}");
            //    }
            //}








            Match match = Regex.Match(datestr, pattern);

            if (match.Success)
            {
                App.KeepLogFile($"Date found: {match.Value}");
                App.KeepLogFile($"Position: {match.Index}");

                len = match.Length;
                dateFound = match.Value;
                return match.Index;
            }
            else
            {

                App.KeepLogFile("No date found in the string.");
            }

            return -1;
        }

        private void ExitButton_Clicked(object sender, EventArgs e)
        {
            Cancel_Clicked(sender, e);
        }
        private async void TaskButton_Clicked(object sender, EventArgs e)
        {
            if (WithCall == true || SipClientSettings.Current.NotesOnNonAnsweredCall == true)
            {
                var page = new DateSelectorWindow(CallerTask, Contact, DateTime.Now, CallerData);

                await Navigation.PushModalAsync(page);

                bool aa = await page.WaitForResultAsync();
                if (aa == true)
                {
                    int len = 0;
                    string dateFound = "";
                    // Use 'page' instead of 'dateSelectorWindow'
                    if (FindDateInString(CommentsBox.Text, out len, out dateFound) == -1)
                        CommentsBox.Text = page.SelectedDate.ToString();
                    else
                        CommentsBox.Text = CommentsBox.Text.Replace(dateFound, page.SelectedDate.ToString());
                    if (CallerTask != null)
                    {
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerTask?.Description;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerTask?.Identity;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerTask?.TaskDateText;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerTask?.Type;
                    }
                    else
                    {
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerData?.Description;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerData?.Identity;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerData?.TaskDateText;
                        CommentsBox.Text += Environment.NewLine;
                        CommentsBox.Text += CallerData?.Type;
                    }
                }
            }
        }

        private void CommentsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (PopupFrame.IsVisible)
            {

                if (!string.IsNullOrEmpty(e.NewTextValue))
                {
                    char typedChar = e.NewTextValue.Last(); // Use the last character typed
                    FilterText = _FilterText + typedChar;   // Append the character to FilterText
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));
                }
            }

        }
        public Task<bool> ResultTask => _tcs.Task;

        private readonly TaskCompletionSource<bool> _tcs = new();

        private async void Save_Clicked(object sender, EventArgs e)
        {
            _tcs.TrySetResult(true);
            await Navigation.PopModalAsync();
        }

        private async void Cancel_Clicked(object sender, EventArgs e)
        {
            _tcs.TrySetResult(false);
            await Navigation.PopModalAsync();
        }
    }


    public class TagViewModel : INotifyPropertyChanged
    {

        public TagViewModel(Tag tag, List<TagViewModel> tagViewModels)
        {
            Tag = tag;
            TagViewModels = tagViewModels;
        }
        List<TagViewModel> TagViewModels;

        public event PropertyChangedEventHandler PropertyChanged;

        public Tag Tag { get; set; }
        public string Name
        {
            get
            {
                return Tag.Name;
            }
            set
            {
                Tag.Name = value;
            }
        }

        bool _IsSelected;
        public bool IsSelected
        {
            get => _IsSelected;
            set
            {
                _IsSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        internal void Selected()
        {
            foreach (var tagVm in TagViewModels)
                tagVm.IsSelected = false;
            IsSelected = true;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FontWeight)));



        }

        public FontAttributes FontWeight
        {
            get
            {
                //if (IsSelected)
                //    return FontWeights.SemiBold;
                //return FontWeights.Normal;
                return IsSelected
            ? FontAttributes.Bold
            : FontAttributes.None;
            }
        }
    }
}
