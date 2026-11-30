using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace CallCRM_Maui.Views
{
    /// <summary>
    /// Interaction logic for CallerDataWindow.xaml
    /// </summary>
    public partial class CallerDataPage : ContentPage
    {
        public object CallerDataTable { get; }
        public CallerDataPage(System.Data.DataTable callerData)
        {
            InitializeComponent();
            
            CallerDataTable= callerData;
            BindingContext = this;

            //CallerDataGrid.ItemsSource = callerData.DefaultView;
        }
    }
}
