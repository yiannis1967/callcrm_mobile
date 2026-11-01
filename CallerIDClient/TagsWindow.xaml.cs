using CallerIDEntities;
using GalaSoft.MvvmLight.Command;
using Microsoft.Graph.Models.Security;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// Interaction logic for TagsWindow.xaml
    /// </summary>
    public partial class TagsWindow : Window, INotifyPropertyChanged
    {
        public TagsWindow()
        {
            InitializeComponent();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }

            _Tags = new ObservableCollection<CallerIDEntities.Tag>(App.database.TagSet.ToList());
            FilteredTags = _Tags.ToList();

            AddTagCommand = new RelayCommand(() =>
            {
                CallerIDEntities.Tag tag = new CallerIDEntities.Tag();
                tag.Name = TagName;
                TagName = string.Empty;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TagName)));
                _Tags.Insert(0, tag);
                FilteredTags = _Tags.ToList();
                App.database.TagSet.Add(tag);
                App.database.SaveChanges();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tags)));
            });

            DataContext = this;
            Loaded += TagsWindow_Loaded;
        }

       CallerIDEntities.Tag _SelectedTag;
        public CallerIDEntities.Tag SelectedTag
        {
            get => _SelectedTag; set
            {

                _SelectedTag = value;
                if(_SelectedTag!=null)
                {
                    SelectedTagName = _SelectedTag.Name;
                    DialogResult = true;
                    Close();
                }
            }
        }
        private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Add your event handling logic here.  
            if (sender is TextBlock textBlock)
            {
                var tag = textBlock.DataContext as CallerIDEntities.Tag;
                if (tag != null)
                {
                    SelectedTagName = tag.Name;
                    DialogResult = true;
                    Close();

                }
            }
        }
        private void TagsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            SelectedTagName = null;
        }

        public String SelectedTagName;

        private void ListBoxItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBoxItem item && item.DataContext is CallerIDEntities.Tag tag)
            {
                SelectedTagName = (item.DataContext as CallerIDEntities.Tag).Name;
                DialogResult = true;
                Close();
            }
        }
        public ICommand AddTagCommand { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        ObservableCollection<CallerIDEntities.Tag> _Tags = new ObservableCollection<CallerIDEntities.Tag>();

        string _TagName;

        public List<CallerIDEntities.Tag> FilteredTags { get; private set; }

        public string TagName
        {
            get => _TagName; set
            {

                _TagName = value;
                FilteredTags = _Tags.ToList().Where(x => x.Name.ToLower().Contains(value.ToLower())).ToList();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilteredTags)));
            }
        }

        public ObservableCollection<CallerIDEntities.Tag> Tags
        {
            get
            {
                return _Tags;
            }
        }
    }
}
