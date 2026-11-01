using CallerIDEntities;
using Microsoft.Kiota.Abstractions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Text;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Image = System.Windows.Controls.Image;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for PropertyColumnMapping.xaml
    /// </summary>
    /// <MetaDataID>{03e57ca9-4709-4ea4-a6e3-67920f28d685}</MetaDataID>
    public partial class PropertyColumnMapping : UserControl
    {
        public PropertyColumnMapping()
        {
            InitializeComponent();

            if (!string.IsNullOrEmpty(SipClientSettings.Current.Culture))
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(SipClientSettings.Current.Culture);
            }
        }
        public static ResourceManager GetResourceManagerFromAssembly(Assembly assembly, string baseName)
        {
            return new ResourceManager(baseName, assembly);
        }
    }

    /// <MetaDataID>{f0757cea-f01e-4f4a-a9ce-b6502bce2187}</MetaDataID>
    public class PropertyColumnMappingData : INotifyPropertyChanged
    {

        public PropertyColumnMappingData()
        {
            IsMapped = false;
        }

        public PropertyColumnMappingData(PropertyInfo propertyInfo)
        {
            ImportData = propertyInfo.GetCustomAttribute<ImportDataAttribute>(true);
            PropertyName = propertyInfo.Name;
            PropertyInfo = propertyInfo;
            IsMapped = false;
            Ignore = ImportData?.Ignore == true;


            if (ImportData?.Label != null)
            {


                var resourceManager = PropertyColumnMapping.GetResourceManagerFromAssembly(propertyInfo.DeclaringType.Assembly, ImportData.Label.Substring(0, ImportData.Label.LastIndexOf('.')));
                Label = resourceManager.GetString(ImportData.Label.Split('.').Last());
            }
            else
                Label = PropertyName;


            ImageResourceName = ImportData?.ImageResourceName;
            if (!string.IsNullOrWhiteSpace(ImageResourceName))
                ImageSource = LoadImageFromResources(propertyInfo.DeclaringType.Assembly, ImageResourceName);

        }

        public bool Ignore;

        public event PropertyChangedEventHandler PropertyChanged;


        string _ImageResourceName;

        public string ImageResourceName
        {
            get => _ImageResourceName;
            set
            {

                _ImageResourceName = value;
                if (!string.IsNullOrWhiteSpace(_ImageResourceName))
                {
                    try
                    {
                        ImageSource = LoadImageFromResources(PropertyInfo.DeclaringType.Assembly, ImageResourceName);
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ImageSource)));
                    }
                    catch (Exception error)
                    {


                    }
                }


            }
        }

        public ImportDataAttribute ImportData { get; }
        public string PropertyName { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public PropertyInfo PropertyInfo { get; set; }
        public string ColumnName { get; set; }
        public bool IsMapped { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public BitmapImage ImageSource { get; set; } // Replace with your image name

        List<string> _Columns;
        [Newtonsoft.Json.JsonIgnore]
        public List<string> Columns
        {
            get => _Columns;

            internal set
            {
                _Columns = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Columns)));
            }
        }

        [Newtonsoft.Json.JsonIgnore]
        public string StringValue { get; internal set; }
        [Newtonsoft.Json.JsonIgnore]
        public object Value { get; internal set; }
        public object Label { get; set; }

        public static BitmapImage LoadImageFromResources(Assembly assembly, string resourceName)
        {




            Stream imageStream = assembly.GetManifestResourceStream(resourceName);
            if (imageStream != null)
            {
                imageStream.Position = 0;

                BitmapImage bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = imageStream;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                return bitmapImage;
            }

            return null; // Return null if the resource is not found or not an image
        }

        internal void SetPropertyValue(object importObject)
        {
            if (importObject == null || Value == null)
                return;

            try
            {
                if (PropertyInfo != null)
                {
                    Type targetType = Nullable.GetUnderlyingType(PropertyInfo.PropertyType) ?? PropertyInfo.PropertyType;

                    object convertedValue = Convert.ChangeType(Value, targetType);

                    //object convertedValue = Convert.ChangeType(Value, PropertyInfo.PropertyType);
                    if (convertedValue is DateTime)
                    {
                        DateTime yourDate = (DateTime)convertedValue;

                        DateTime safeDate = (yourDate < new DateTime(1753, 1, 1))
                            ? new DateTime(1753, 1, 1)
                            : yourDate;
                        convertedValue = safeDate;
                    }
                    PropertyInfo.SetValue(importObject, convertedValue);
                }
                else
                    (importObject as IDynamic).SetPropertyValue(PropertyName, Value);




            }
            catch (Exception ex)
            {
                // Handle conversion or assignment errors if necessary

                (App.Current as App).KeepLogFile($"Error setting property value: {ex.Message}");
            }
        }
    }



}
