using CallerIDClient;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;


namespace CallerIDClient
{

    public partial class ResolveUnknownWordsDialog : Window
    {
        public ResolveUnknownWordsDialog()
        {
            InitializeComponent();

            Loaded += (_, __) =>
            {
                if (DataContext is ResolveUnknownWordsDialogViewModel vm)
                {
                    vm.CloseRequested += (s, result) =>
                    {
                        try { this.DialogResult = result; } catch { }
                        this.Close();
                    };
                }
            };
        }
    }
}
    public class ResolveUnknownWordsDialogViewModel : INotifyPropertyChanged
    {
        public string UnknownWord { get; }

        public ObservableCollection<SuggestionItem> Suggestions { get; } = new ObservableCollection<SuggestionItem>();

        private bool _otherSelected;
        public bool OtherSelected
        {
            get => _otherSelected;
            set
            {
                if (_otherSelected == value) return;
                _otherSelected = value;
                OnPropertyChanged();
                // Optional: if OtherSelected toggles, you might want to clear selection in suggestions
                if (_otherSelected)
                {
                    foreach (var s in Suggestions) s.IsSelected = false;
                }
            }
        }

        private string _otherText;
        public string OtherText
        {
            get => _otherText;
            set
            {
                if (_otherText == value) return;
                _otherText = value;
                OnPropertyChanged();
            }
        }

        public string FinalSelection =>
            OtherSelected
                ? (OtherText ?? "").Trim()
                : Suggestions.FirstOrDefault(s => s.IsSelected)?.Text?.Trim();

        public ICommand ConfirmCommand { get; }
        public ICommand CancelCommand { get; }

        public ResolveUnknownWordsDialogViewModel(string word, System.Collections.Generic.IEnumerable<string> aiSuggestions)
        {
            UnknownWord = word ?? "";

            bool first = true;
            foreach (var suggestion in aiSuggestions ?? Enumerable.Empty<string>())
            {
                Suggestions.Add(new SuggestionItem
                {
                    Text = suggestion ?? "",
                    IsSelected = first   // first item is “recommended”
                });
                first = false;
            }

            ConfirmCommand = new DialogCommand(_ => Confirm(), _ => CanConfirm());
            CancelCommand = new DialogCommand(_ => Cancel());
        }

        private bool CanConfirm()
        {
            if (OtherSelected) return !string.IsNullOrWhiteSpace(OtherText);
            return Suggestions.Any(s => s.IsSelected);
        }

        private void Confirm()
        {
            // Close dialog with DialogResult=true
            CloseRequested?.Invoke(this, true);
        }

        private void Cancel()
        {
            // Close dialog with DialogResult=false
            CloseRequested?.Invoke(this, false);
        }

        // Simple way to signal the Window to close (Window listens to this event)
        public event System.Action<object, bool?> CloseRequested;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
