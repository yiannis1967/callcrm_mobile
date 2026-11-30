using System.Collections.Generic;
using System.Linq;


namespace CallCRM_Maui
{
    public partial class AliasApprovalPage : ContentPage
    {
        public AliasApprovalPage()
        {
            InitializeComponent();
        }

        private async void Approve_Click(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private async void Cancel_Click(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
    //public partial class AliasApprovalDialog : Window
    //{
    //    private List<AliasApprovalRow> _rows;

    //    public AliasApprovalDialog(List<AliasCandidate> suggestions)
    //    {
    //        InitializeComponent();

    //        // Convert to rows with IsApproved flag
    //        _rows = suggestions
    //            .Select(s => new AliasApprovalRow
    //            {
    //                Alias = s.Alias,
    //                InspectionId = s.InspectionId,
    //                InspectionDescription = s.InspectionDescription,
    //                Frequency = s.Frequency,
    //                Confidence = s.Confidence,
    //                Evidence = s.Evidence,
    //                FromLLM = s.FromLLM,
    //                IsApproved = false
    //            })
    //            .ToList();

    //        GridAliases.ItemsSource = _rows;
    //    }

    //    /// <summary>
    //    /// Show dialog and return approved rows.
    //    /// </summary>
    //    public static List<AliasCandidate> ShowDialog(Window owner, List<AliasCandidate> suggestions)
    //    {
    //        if (suggestions == null || suggestions.Count == 0)
    //            return new List<AliasCandidate>();

    //        var win = new AliasApprovalDialog(suggestions)
    //        {
    //            Owner = owner
    //        };

    //        var result = win.ShowDialog();
    //        if (result != true)
    //            return new List<AliasCandidate>();

    //        return win._rows
    //            .Where(r => r.IsApproved)
    //            .Select(r => new AliasCandidate
    //            {
    //                InspectionId = r.InspectionId,
    //                InspectionDescription = r.InspectionDescription,
    //                Alias = r.Alias,
    //                Frequency = r.Frequency,
    //                Confidence = r.Confidence,
    //                Evidence = r.Evidence,
    //                FromLLM = r.FromLLM
    //            })
    //            .ToList();
    //    }

    //    private void Approve_Click(object sender, RoutedEventArgs e)
    //    {
    //        DialogResult = true;
    //        Close();
    //    }

    //    private void Cancel_Click(object sender, RoutedEventArgs e)
    //    {
    //        DialogResult = false;
    //        Close();
    //    }
    //}

    /// <summary>
    /// Wrapper class with checkbox for approval UI
    /// </summary>
    public sealed class AliasApprovalRow
    {
        public bool IsApproved { get; set; }
        public int InspectionId { get; set; }
        public string InspectionDescription { get; set; }
        public string Alias { get; set; }
        public int Frequency { get; set; }
        public double Confidence { get; set; }
        public string Evidence { get; set; }
        public bool FromLLM { get; set; }
    }
}