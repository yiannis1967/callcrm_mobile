using CallerIDEntities;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Migrations;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Resources;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for DataImport.xaml
    /// </summary>
    /// <MetaDataID>{43f057c7-882a-4bc0-8894-60d4bb63439c}</MetaDataID>
    public partial class DataImport : Window, INotifyPropertyChanged
    {
        public DataImport(Type importType)
        {

            InitializeComponent();


            //System.Windows.Forms. MessageBox.Show("Data Import Window Loaded");

            ImportType = importType;

            TypeProperties = importType.GetProperties().Select(x => new PropertyColumnMappingData(x)).Where(x => !x.Ignore).ToList();


            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }



            Loaded += DataImport_Loaded;
            Closed += OnDataImportClosed;

        }

        private async void DataImport_Loaded(object sender, RoutedEventArgs e)
        {
            var dataImportMetadata = await GetDataImportMetadata(ImportType.Name);


            if (dataImportMetadata != null)
            {
                foreach (var propMap in dataImportMetadata.TypeProperties.ToList())
                {
                    propMap.PropertyInfo = TypeProperties.Where(x => x.PropertyName == propMap.PropertyName).FirstOrDefault()?.PropertyInfo;
                }

                var propNames = dataImportMetadata.TypeProperties.Select(x => x.PropertyName).ToList();
                var newProperties = TypeProperties.Where(x => !propNames.Contains(x.PropertyName)).ToList();

                foreach (var prop in TypeProperties)
                {
                    var mapProperty = dataImportMetadata.TypeProperties.Where(x => x.PropertyName == prop.PropertyName).FirstOrDefault();

                    if (mapProperty != null)
                    {
                        mapProperty.Label = prop.Label;
                        mapProperty.ImageResourceName = prop.ImageResourceName;
                    }

                }
                TypeProperties = dataImportMetadata.TypeProperties.Where(x => TypeProperties.Any(y => y.PropertyName == x.PropertyName)).ToList();
                TypeProperties.AddRange(newProperties);

                DynamicProperties = dataImportMetadata.DynamicProperties;
                FileName = dataImportMetadata.ExcelFilePath;
                if (!string.IsNullOrEmpty(FileName) && File.Exists(FileName))
                    LoadExcelColumns();
            }
            this.DataContext = this;
        }

        private async Task<DataImportMetadata> GetDataImportMetadata(string name)
        {
            var client = new HttpClient();
            //var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.CallerIDServer}TypeMetaData?name={name}");

            var request = new HttpRequestMessage(HttpMethod.Get, $"{SipClientSettings.Current.IPLocalServerForCalls}TypeMetaData?name={name}");
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<DataImportMetadata>(content);


        }
        async void SetDataImportMetadata(string name, DataImportMetadata dataImportMetadata)
        {
            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Post, $"{SipClientSettings.Current.IPLocalServerForCalls}TypeMetaData?name=CallerTask");
            //var request = new HttpRequestMessage(HttpMethod.Post, $"{SipClientSettings.Current.CallerIDServer}TypeMetaData?name=CallerTask");

            var content = new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(dataImportMetadata), null, "application/json");
            request.Content = content;
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            (App.Current as App).KeepLogFile(await response.Content.ReadAsStringAsync());

        }

        public OnImportObjects OnImportObjects { get; set; }

        private void OnDataImportClosed(object sender, EventArgs e)
        {
            SetDataImportMetadata(ImportType.Name, DataImportMetadata);

        }

        DataImportMetadata _DataImportMetadata;
        public DataImportMetadata DataImportMetadata
        {
            get
            {
                return new DataImportMetadata()
                {
                    TypeProperties = TypeProperties,
                    DynamicProperties = DynamicProperties,
                    TypeAssemblyQualifiedName = ImportType.AssemblyQualifiedName,
                    ExcelFilePath = FileName
                };
            }
            set
            {
                if (ImportType.AssemblyQualifiedName != value.TypeAssemblyQualifiedName)
                {
                    throw new Exception("Invalid type");
                }

                TypeProperties = value.TypeProperties;
                DynamicProperties = value.DynamicProperties;
                FileName = value.ExcelFilePath;
                if (System.IO.File.Exists(FileName))
                    LoadExcelColumns();
            }
        }


        public Type ImportType { get; }
        public List<PropertyColumnMappingData> TypeProperties { get; set; } = new List<PropertyColumnMappingData>();

        public List<PropertyColumnMappingData> DynamicProperties { get; set; } = new List<PropertyColumnMappingData>();

        public List<PropertyColumnMappingData> Properties { get => TypeProperties.Union(DynamicProperties).ToList(); }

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




        public List<string> Columns { get; private set; } = new List<string>();

        public event PropertyChangedEventHandler PropertyChanged;


        private Dictionary<string, int> ExcelFormatClient = new Dictionary<string, int>();
        private void ChooseFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog fd = new OpenFileDialog
            {
                FileName = "*.xls*"
            };
            if (fd.ShowDialog() == System.Windows.Forms.DialogResult.Cancel)
                return;
            FileName = fd.FileName;
            LoadExcelColumns();
        }

        private void LoadExcelColumns()
        {


            try
            {
                using (var workbook = new XLWorkbook(FileName))
                {
                    var worksheet = workbook.Worksheet(1);

                    var firstRow = worksheet.FirstRowUsed();

                    foreach (var cell in firstRow.CellsUsed())
                    {
                        Columns.Add(cell.GetString());
                    }
                }
                foreach (var propertyData in Properties)
                {
                    propertyData.Columns = Columns;
                }

                using (var workbook = new XLWorkbook(FileName))
                {
                    var ws = workbook.Worksheet(1);

                    foreach (var row in ws.RowsUsed().Skip(1))
                    {
                        string name = row.Cell(1).GetString();
                        string phone = row.Cell(2).GetString();
                    }
                }
            }
            catch (Exception error)
            {

                System.Windows.Forms.MessageBox.Show($"{CallerIDClient.Properties.Resource.ErrorOpeningFileText} \"{error.Message}\"");
            }
            //try
            //{
            //    Microsoft.Office.Interop.Excel.Application xlApp = new Microsoft.Office.Interop.Excel.Application();
            //    Microsoft.Office.Interop.Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(FileName);
            //    Microsoft.Office.Interop.Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
            //    Microsoft.Office.Interop.Excel.Range xlRange = xlWorksheet.UsedRange;
            //    int rowCount = xlRange.Rows.Count;
            //    int colCount = xlRange.Columns.Count;
            //    Columns.Clear();
            //    for (int i = 1; i <= rowCount; i++)
            //    {
            //        if (i == 1)
            //        {
            //            for (int j = 1; j <= colCount; j++)
            //            {

            //                string columnName = xlRange[i, j].Value2 as string;
            //                if (!string.IsNullOrWhiteSpace(columnName))
            //                {
            //                    try
            //                    {
            //                        Columns.Add(columnName);
            //                    }
            //                    catch (Exception)
            //                    {


            //                    }
            //                }
            //            }
            //        }
            //        break;
            //    }


            //    foreach (var propertyData in Properties)
            //    {
            //        propertyData.Columns = Columns;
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
            //catch (Exception error)
            //{
            //    FileName = "";

            //}
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            List<object> importObjects = new List<object>();

            ExcelFormatClient.Clear();

            using (var workbook = new XLWorkbook(FileName))
            {
                var worksheet = workbook.Worksheet(1);

                var rows = worksheet.RowsUsed().ToList();

                if (!rows.Any())
                    return;

                // Header row
                var headerRow = rows.First();

                foreach (var cell in headerRow.CellsUsed())
                {
                    string columnName = cell.GetValue<string>();

                    if (!string.IsNullOrWhiteSpace(columnName))
                    {
                        ExcelFormatClient[columnName.Trim().ToLower()] = cell.Address.ColumnNumber;
                    }
                }
                int rowsCount = 0;
                // Data rows
                foreach (var row in rows.Skip(1))
                {
                    object importObject = ImportType.GetConstructor(Type.EmptyTypes).Invoke(null);

                    int totalNull = 0;
                    int totalCols = 0;



                    foreach (var propertyData in Properties)
                    {
                        if (!string.IsNullOrWhiteSpace(propertyData.ColumnName) && ExcelFormatClient.ContainsKey(propertyData.ColumnName.Trim().ToLower()))
                        {
                            int colIndex = ExcelFormatClient[propertyData.ColumnName.Trim().ToLower()];

                            var cell = row.Cell(colIndex);

                            object value;

                            switch (cell.DataType)
                            {
                                case XLDataType.Text:
                                    value = cell.GetString();
                                    break;

                                case XLDataType.Number:
                                    value = cell.GetDouble();
                                    break;

                                case XLDataType.DateTime:
                                    value = cell.GetDateTime();
                                    break;

                                case XLDataType.Boolean:
                                    value = cell.GetBoolean();
                                    break;

                                default:
                                    value = cell.GetString();
                                    break;
                            }

                            propertyData.Value = value;


                            //object value = row.Cell(colIndex).GetValue<string>();


                            propertyData.Value = value;

                            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                                totalNull++;

                            propertyData.SetPropertyValue(importObject);
                        }


                        totalCols++;
                    }

                    if (importObject is CallerTask task)
                    {
                        task.DueDate = task.TaskDate.Date;
                    }

                    if (totalCols != totalNull)
                    {
                        importObjects.Add(importObject);
                    }
                    rowsCount++;
                }
            }

            OnImportObjects?.Invoke(importObjects);

            Import.Content = CallerIDClient.Properties.Resource.ImportCompleted;
            Import.IsEnabled = false;
        }

        //private void Import_Click(object sender, RoutedEventArgs e)
        //{
        //    Microsoft.Office.Interop.Excel.Application xlApp = new Microsoft.Office.Interop.Excel.Application();
        //    Microsoft.Office.Interop.Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(FileName, UpdateLinks:0, ReadOnly:true, IgnoreReadOnlyRecommended:true);

        //    Microsoft.Office.Interop.Excel.Worksheet sheet =  xlWorkbook.Worksheets[1];

        //    Microsoft.Office.Interop.Excel.Range xlRange = sheet.UsedRange;
        //    int rowCount = xlRange.Rows.Count;
        //    int colCount = xlRange.Columns.Count;
        //    List<object> importObjects = new List<object>();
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


        //            object importObject = ImportType.GetConstructor(new Type[0]).Invoke(new object[0]);

        //            int totalNull = 0;
        //            int totalCols = 0;
        //            foreach (var propertyData in this.Properties)
        //            {
        //                if (!string.IsNullOrWhiteSpace(propertyData.ColumnName) && ExcelFormatClient.ContainsKey(propertyData.ColumnName.ToLower().Trim()))
        //                {

        //                    propertyData.Value = GetValue(xlRange, colCount, i, ExcelFormatClient[propertyData.ColumnName.ToLower().Trim()]);
        //                    if (propertyData.Value == null)
        //                        totalNull++;
        //                    propertyData.SetPropertyValue(importObject);
        //                }
        //                totalCols++;
        //            }
        //            if (totalCols != totalNull)
        //                importObjects.Add(importObject);

        //            //    party.Update();

        //            //    if (!(party is Supplier))
        //            //    {
        //            //        Sale.AddClient(party as ORDERSERVERLib.Client);
        //            //    }
        //        }
        //    }

        //    if (OnImportObjects != null)
        //    {
        //        OnImportObjects(importObjects);
        //    }



        //    GC.Collect();
        //    GC.WaitForPendingFinalizers();

        //    //rule of thumb for releasing com objects:
        //    //  never use two dots, all COM objects must be referenced and released individually
        //    //  ex: [somthing].[something].[something] is bad

        //    //release com objects to fully kill excel process from running in the background
        //    Marshal.ReleaseComObject(xlRange);
        //    Marshal.ReleaseComObject(sheet);

        //    //close and release
        //    xlWorkbook.Close();
        //    Marshal.ReleaseComObject(xlWorkbook);

        //    //quit and release
        //    xlApp.Quit();
        //    Marshal.ReleaseComObject(xlApp);

        //    Import.Content = CallerIDClient.Properties.Resource.ImportCompleted;
        //    Import.IsEnabled = false;
        //    //Import.Background = new SolidColorBrush(Colors.Red);

        //}

        private object GetValue(Microsoft.Office.Interop.Excel.Range xlRange, int colCount, int i, int cellNum)
        {
            object ret_val = "";
            for (int j = 1; j <= colCount; j++)
            {
                if (j == cellNum) // ExcelFormatProducts[ExcelMapping["description"]]
                {
                    var dd = xlRange[i, j].Value2;
                    var dd1 = xlRange[i, j].Value;
                    ret_val = xlRange[i, j].Value;
                    break;

                }
            }
            return ret_val;
        }

        public string NewPropertyName { get; set; }

        private void AddProperty_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(NewPropertyName))
            {
                DynamicProperties.Add(new PropertyColumnMappingData() { PropertyName = NewPropertyName, Columns = this.Columns });
                DynamicProperties = DynamicProperties.ToList();
                NewPropertyName = null;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Properties)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NewPropertyName)));

            }
        }


    }




    public delegate void OnImportObjects(List<object> objs);

    /// <MetaDataID>{f9122019-4bd2-49f7-a36f-4fdccc2f3c6f}</MetaDataID>
    public class DataImportMetadata
    {

        public string ExcelFilePath { get; set; }
        public List<PropertyColumnMappingData> TypeProperties { get; set; }

        public List<PropertyColumnMappingData> DynamicProperties { get; set; }

        public string TypeAssemblyQualifiedName { get; set; }



    }
}

