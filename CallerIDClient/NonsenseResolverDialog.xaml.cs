using System;
using System.Collections.Generic;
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
    /// Interaction logic for NonsenseResolverDialog.xaml
    /// </summary>
    public partial class NonsenseResolverDialog : Window
    {
        public int SelectedInspectionId { get; private set; }
        public string SelectedInspectionName { get; private set; }

        public NonsenseResolverDialog(string word, object choices)
        {
            InitializeComponent();
            LabelWord.Text = $"Τι σημαίνει η λέξη: \"{word}\";";
            ListChoices.ItemsSource = (System.Collections.IEnumerable)choices;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            dynamic row = ListChoices.SelectedItem;
            if (row == null)
                return;

            SelectedInspectionId = row.Id;
            SelectedInspectionName = row.Name;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
