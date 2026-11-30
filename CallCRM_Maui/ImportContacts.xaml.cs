using CallerIDEntities;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using Microsoft.Maui.Controls;
using System.Text;
using System.Threading.Tasks;

namespace CallCRM_Maui
{
    /// <summary>
    /// Interaction logic for ImportContacts.xaml
    /// </summary>
    public partial class ImportContacts : ContentPage, INotifyPropertyChanged
    {
        public ImportContacts()
        {
            InitializeComponent();
            //DataContext = this;
            BindingContext = this;
            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }
        }

        string _FileName;
        public string FileName
        {
            get
            {

                return _FileName;
            }
            set
            {
                _FileName = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FileName)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private async void ChooseFile_Click(object sender, EventArgs e)
        {
            var result = await FilePicker.Default.PickAsync();

            if (result == null)
                return;

            FileName = result.FullPath;

            var headers = new List<string>();

            using var workbook = new XLWorkbook(FileName);

            var worksheet = workbook.Worksheet(1);

            var firstRow = worksheet.FirstRowUsed();

            if (firstRow == null)
                return;

            foreach (var cell in firstRow.CellsUsed())
            {
                string value = cell.GetString().Trim();

                if (!string.IsNullOrWhiteSpace(value))
                    headers.Add(value);
            }

            ContactPhone.Items.Clear();
            ContactName.Items.Clear();
            ContactAddress.Items.Clear();
            ContactCompany.Items.Clear();
            ContactEmail.Items.Clear();

            foreach (var header in headers)
            {
                ContactPhone.Items.Add(header);
                ContactName.Items.Add(header);
                ContactAddress.Items.Add(header);
                ContactCompany.Items.Add(header);
                ContactEmail.Items.Add(header);
            }

        }
        private string GetValue(IXLWorksheet worksheet, int row, int column)
        {
            return worksheet.Cell(row, column).GetString().Trim();
        }

        private async void Import_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(FileName))
                return;

            using var workbook = new XLWorkbook(FileName);

            var worksheet = workbook.Worksheet(1);

            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
            var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;

            ExcelFormatClient.Clear();

            for (int col = 1; col <= lastColumn; col++)
            {
                string header = worksheet.Cell(1, col)
                    .GetString()
                    .Trim()
                    .ToLower();

                if (!string.IsNullOrWhiteSpace(header))
                {
                    ExcelFormatClient[header] = col;
                }
            }

            for (int row = 2; row <= lastRow; row++)
            {
                CallingPerson callingPerson = null;

                string contactPhone = "";
                string contactName = "";
                string contactEmail = "";
                string contactAddress = "";
                string contactCompany = "";

                try
                {
                    string selectedColumn =
                        ContactPhone.SelectedItem?.ToString()?.ToLower();

                    if (!string.IsNullOrEmpty(selectedColumn))
                    {
                        contactPhone =
                            GetValue(
                                worksheet,
                                row,
                                ExcelFormatClient[selectedColumn]);

                        callingPerson =
                            (from p in App.database.PhoneNumberSet
                             where p.Number == contactPhone
                             select p.CallingPerson)
                            .FirstOrDefault();
                    }
                }
                catch
                {
                    continue;
                }

                try
                {
                    string selectedColumn =
                        ContactName.SelectedItem?.ToString()?.ToLower();

                    if (!string.IsNullOrEmpty(selectedColumn))
                    {
                        contactName =
                            GetValue(
                                worksheet,
                                row,
                                ExcelFormatClient[selectedColumn]);

                        callingPerson =
                            (from cp in App.database.CallingPersonSet
                             where cp.Name == contactName
                             select cp)
                            .FirstOrDefault() ?? callingPerson;
                    }
                }
                catch
                {
                }

                try
                {
                    string selectedColumn =
                        ContactEmail.SelectedItem?.ToString()?.ToLower();

                    if (!string.IsNullOrEmpty(selectedColumn))
                    {
                        contactEmail =
                            GetValue(
                                worksheet,
                                row,
                                ExcelFormatClient[selectedColumn]);
                    }
                }
                catch
                {
                }

                try
                {
                    string selectedColumn =
                        ContactAddress.SelectedItem?.ToString()?.ToLower();

                    if (!string.IsNullOrEmpty(selectedColumn))
                    {
                        contactAddress =
                            GetValue(
                                worksheet,
                                row,
                                ExcelFormatClient[selectedColumn]);
                    }
                }
                catch
                {
                }

                try
                {
                    string selectedColumn =
                        ContactCompany.SelectedItem?.ToString()?.ToLower();

                    if (!string.IsNullOrEmpty(selectedColumn))
                    {
                        contactCompany =
                            GetValue(
                                worksheet,
                                row,
                                ExcelFormatClient[selectedColumn]);
                    }
                }
                catch
                {
                }

                if (callingPerson == null)
                    callingPerson = new CallingPerson();

                callingPerson.Name = contactName;
                callingPerson.Address = contactAddress;
                callingPerson.Email = contactEmail;
                callingPerson.Company = contactCompany;

                var number = callingPerson.PhoneNumbers
                    .FirstOrDefault(x => x.Number == contactPhone);

                if (number == null)
                {
                    number = new PhoneNumber
                    {
                        Number = contactPhone
                    };

                    callingPerson.PhoneNumbers.Add(number);
                }

                App.database.CallingPersonSet.AddOrUpdate(callingPerson);

                App.database.SaveChanges();
            }

            await DisplayAlert(
                "Information",
                "Contacts imported successfully.",
                "OK");

            await Navigation.PopAsync();
        }

        //private async void ChooseFile_Click(object sender, EventArgs e)
        //{
        //    //OpenFileDialog fd = new OpenFileDialog
        //    //{
        //    //    FileName = "*.xls*"
        //    //};
        //    //if (fd.ShowDialog() == System.Windows.Forms.DialogResult.Cancel)
        //    //    return;
        //    //FileName = fd.FileName;

        //    var result = await FilePicker.Default.PickAsync();
        //    if (result == null) return;

        //    FileName = result.FullPath;


        //    Microsoft.Office.Interop.Excel.Application xlApp = new Microsoft.Office.Interop.Excel.Application();
        //    Microsoft.Office.Interop.Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(fd.FileName);
        //    Microsoft.Office.Interop.Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
        //    Microsoft.Office.Interop.Excel.Range xlRange = xlWorksheet.UsedRange;
        //    int rowCount = xlRange.Rows.Count;
        //    int colCount = xlRange.Columns.Count;
        //    for (int i = 1; i <= rowCount; i++)
        //    {
        //        if (i == 1)
        //        {
        //            for (int j = 1; j <= colCount; j++)
        //            {

        //                string a = xlRange[i, j].Value2 as string;
        //                if (!string.IsNullOrWhiteSpace(a))
        //                {
        //                    try
        //                    {
        //                        ContactPhone.Items.Add(a);
        //                        ContactName.Items.Add(a);
        //                        ContactAddress.Items.Add(a);
        //                        ContactCompany.Items.Add(a);
        //                        ContactEmail.Items.Add(a);
        //                    }
        //                    catch (Exception)
        //                    {


        //                    }
        //                }
        //            }
        //        }
        //        break;
        //    }
        //    GC.Collect();
        //    GC.WaitForPendingFinalizers();

        //    //rule of thumb for releasing com objects:
        //    //  never use two dots, all COM objects must be referenced and released individually
        //    //  ex: [somthing].[something].[something] is bad

        //    //release com objects to fully kill excel process from running in the background
        //    Marshal.ReleaseComObject(xlRange);
        //    Marshal.ReleaseComObject(xlWorksheet);

        //    //close and release
        //    xlWorkbook.Close();
        //    Marshal.ReleaseComObject(xlWorkbook);

        //    //quit and release
        //    xlApp.Quit();
        //    Marshal.ReleaseComObject(xlApp);
        //}


        //private string GetValue(Microsoft.Office.Interop.Excel.Range xlRange, int colCount, int i, int cellNum)
        //{
        //    string ret_val = "";
        //    for (int j = 1; j <= colCount; j++)
        //    {
        //        if (j == cellNum) // ExcelFormatProducts[ExcelMapping["description"]]
        //        {
        //            ret_val = xlRange[i, j].Value2.ToString().Trim();//ExcelFormatProducts[ExcelMapping["description"]].ToString().Trim();
        //            break;

        //        }
        //    }
        //    return ret_val;
        //}


        private Dictionary<string, int> ExcelFormatClient = new Dictionary<string, int>();

        //private void Import_Click(object sender, RoutedEventArgs e)
        //{
        //    Microsoft.Office.Interop.Excel.Application xlApp = new Microsoft.Office.Interop.Excel.Application();
        //    Microsoft.Office.Interop.Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(FileName);
        //    Microsoft.Office.Interop.Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
        //    Microsoft.Office.Interop.Excel.Range xlRange = xlWorksheet.UsedRange;
        //    int rowCount = xlRange.Rows.Count;
        //    int colCount = xlRange.Columns.Count;

        //    for (int i = 1; i <= rowCount; i++)
        //    {
        //        if (i == 1)
        //        {
        //            for (int j = 1; j <= colCount; j++)
        //            {
        //                if (xlRange[i, j].Value2 == null)
        //                {
        //                    continue;
        //                }
        //                ExcelFormatClient[xlRange[i, j].Value2.ToString().Trim().ToLower()] = j;
        //            }
        //        }

        //        else
        //        {
        //            CallingPerson callingPerson = null;


        //            string Contact_Phone = "";
        //            try
        //            {
        //                string txt = ContactPhone.SelectedItem.ToString().ToLower();
        //                Contact_Phone = GetValue(xlRange, colCount, i, ExcelFormatClient[txt]);

        //                callingPerson = (from PhoneNumber in App.database.PhoneNumberSet
        //                                 where PhoneNumber.Number == Contact_Phone
        //                                 select PhoneNumber.CallingPerson).FirstOrDefault();
        //            }
        //            catch (Exception)
        //            {
        //                continue;

        //            }


        //            string Contact_Name = "";
        //            try
        //            {
        //                string txt = ContactName.SelectedItem.ToString().ToLower();
        //                Contact_Name = GetValue(xlRange, colCount, i, ExcelFormatClient[txt]);

        //                callingPerson = (from cp in App.database.CallingPersonSet
        //                                 where cp.Name == Contact_Name
        //                                 select cp).FirstOrDefault();
        //            }
        //            catch (Exception)
        //            {
        //                Contact_Name = "";

        //            }
        //            string Contact_Email = "";
        //            try
        //            {
        //                string txt = ContactEmail.SelectedItem.ToString().ToLower();
        //                Contact_Email = GetValue(xlRange, colCount, i, ExcelFormatClient[txt]);
        //            }
        //            catch (Exception)
        //            {
        //                Contact_Email = "";

        //            }

        //            string Contact_Address = "";
        //            try
        //            {
        //                string txt = ContactAddress.SelectedItem.ToString().ToLower();
        //                Contact_Address = GetValue(xlRange, colCount, i, ExcelFormatClient[txt]);
        //            }
        //            catch (Exception)
        //            {
        //                Contact_Address = "";

        //            }



        //            string Contact_Company = "";
        //            try
        //            {
        //                string txt = ContactCompany.SelectedItem.ToString().ToLower();
        //                Contact_Company = GetValue(xlRange, colCount, i, ExcelFormatClient[txt]);
        //            }
        //            catch (Exception)
        //            {
        //                Contact_Company = "";

        //            }


        //            if (callingPerson == null)
        //                callingPerson = new CallingPerson();
        //            callingPerson.Name = Contact_Name;
        //            callingPerson.Address = Contact_Address;
        //            callingPerson.Email = Contact_Email;




        //            PhoneNumber number = null;// { Number = Contact_Phone };

        //            try
        //            {
        //                number = (from PhoneNumber in callingPerson.PhoneNumbers
        //                          where PhoneNumber.Number == Contact_Phone
        //                          select PhoneNumber).FirstOrDefault();
        //            }
        //            catch (Exception error)
        //            {

        //                System.Windows.Forms.MessageBox.Show($"Contact_phone = {Contact_Phone}");
        //            }

        //            if (number == null)
        //                number = new PhoneNumber() { Number = Contact_Phone };
        //            callingPerson.PhoneNumbers.Add(number);
        //            callingPerson.Company = Contact_Company;
        //            App.database.CallingPersonSet.AddOrUpdate(callingPerson);
        //            App.database.SaveChanges();


        //            //    party.Update();

        //            //    if (!(party is Supplier))
        //            //    {
        //            //        Sale.AddClient(party as ORDERSERVERLib.Client);
        //            //    }
        //        }
        //    }

        //    GC.Collect();
        //    GC.WaitForPendingFinalizers();

        //    //rule of thumb for releasing com objects:
        //    //  never use two dots, all COM objects must be referenced and released individually
        //    //  ex: [somthing].[something].[something] is bad

        //    //release com objects to fully kill excel process from running in the background
        //    Marshal.ReleaseComObject(xlRange);
        //    Marshal.ReleaseComObject(xlWorksheet);

        //    //close and release
        //    xlWorkbook.Close();
        //    Marshal.ReleaseComObject(xlWorkbook);

        //    //quit and release
        //    xlApp.Quit();
        //    Marshal.ReleaseComObject(xlApp);


        //    this.Close();

        //}
    }
}
