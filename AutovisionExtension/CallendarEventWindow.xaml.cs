using Newtonsoft.Json;
using System;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using static AutovisionExtension.CalendarEventWindow;


namespace AutovisionExtension
{
    /// <summary>
    /// Interaction logic for CalendarEventWindow.xaml
    /// </summary>
    public partial class CalendarEventWindow : Window, INotifyPropertyChanged
    {
        public List<CheckKind> CheckKinds { get; private set; }
        public List<VehicleType> VehicleTypes { get; private set; }

        public List<Vehicle> Vehicles { get; set; }

        private CheckKind _selectedCheckKind;
        public CheckKind SelectedCheckKind
        {
            get => _selectedCheckKind;
            set
            {
                if (!Equals(_selectedCheckKind, value))
                {
                    _selectedCheckKind = value;
                    OnPropertyChanged(nameof(SelectedCheckKind));
                }
            }
        }

        private VehicleType _selectedVehicleType;
        public VehicleType SelectedVehicleType
        {
            get => _selectedVehicleType;
            set
            {
                if (!Equals(_selectedVehicleType, value))
                {
                    if (SelectedVehicle != null)
                        SelectedVehicle.oxhmatype = value.type;

                    _selectedVehicleType = value;
                    OnPropertyChanged(nameof(SelectedVehicleType));
                }
            }
        }


        private Vehicle _selectedVehicle;
        public Vehicle SelectedVehicle
        {
            get => _selectedVehicle;
            set
            {
                if (!Equals(_selectedVehicle, value))
                {
                    _selectedVehicle = value;

                    BrandName = value.brand;
                    ModelName = value.model;
                    var vehicleType = VehicleTypes.Where(x => x.type == value.oxhmatype).FirstOrDefault();
                    if (vehicleType != null)
                        SelectedVehicleType = vehicleType;
                    OnPropertyChanged(nameof(SelectedVehicle));
                }
            }
        }


        // Simple string properties bound to TextBoxes
        private string _dateSelected;
        public string DateSelected
        {
            get => _dateSelected;
            set => SetProperty(ref _dateSelected, value);
        }

        private string _plateNo;
        public string PlateNo
        {
            get => _plateNo;
            set => SetProperty(ref _plateNo, value);
        }

        private string _brandName;
        public string BrandName
        {
            get => _brandName;
            set
            {
                if (SelectedVehicle != null)
                    SelectedVehicle.brand = value;


                SetProperty(ref _brandName, value);
            }
        }

        private string _modelName;
        public string ModelName
        {
            get => _modelName;
            set
            {
                if (SelectedVehicle != null)
                    SelectedVehicle.model = value;
                SetProperty(ref _modelName, value);
            }
        }

        private string _cellPhone;
        public string CellPhone
        {
            get => _cellPhone;
            set => SetProperty(ref _cellPhone, value);
        }

        private string _firstName;
        public string FirstName
        {
            get => _firstName;
            set => SetProperty(ref _firstName, value);
        }

        private string _lastName;
        public string LastName
        {
            get => _lastName;
            set => SetProperty(ref _lastName, value);
        }

        private string _comments;
        public RantevouResponse KteoResponse;
        internal string rantevouid;

        public string Comments
        {
            get => _comments;
            set => SetProperty(ref _comments, value);
        }
        public DateTime AppoitmentDate { get; internal set; }

        public CalendarEventWindow()
        {
            InitializeComponent();

            CheckKinds = EmbeddedJsonLoader.LoadCheckKinds();
            VehicleTypes = EmbeddedJsonLoader.LoadVehicleTypes();
            SelectedVehicleType = VehicleTypes.FirstOrDefault();
            SelectedCheckKind = CheckKinds.Where(x => x.id == 0).FirstOrDefault();

            DataContext = this;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }





        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <MetaDataID>{2a34610c-d0bd-4df5-9651-febcd50ce9fa}</MetaDataID>
        public class CheckKind
        {
            public int id { get; set; }
            public string description { get; set; }
        }

        public class VehicleType
        {
            public string type { get; set; }
            public string description { get; set; }
        }

        /// <MetaDataID>{74d48c65-1808-4b39-b2f9-40240ec14fdd}</MetaDataID>
        public static class EmbeddedJsonLoader
        {
            public static List<CheckKind> LoadCheckKinds()
            {
                string json = Properties.Resource.checkKind;
                return Newtonsoft.Json.JsonConvert.DeserializeObject<List<CheckKind>>(json);
            }

            public static List<VehicleType> LoadVehicleTypes()
            {
                string json = Properties.Resource.vehicleType;
                return Newtonsoft.Json.JsonConvert.DeserializeObject<List<VehicleType>>(json);
            }
        }

        private async void OkButton_Click(object sender, RoutedEventArgs e)
        {

            if (SelectedVehicleType == null)
                return;

            if (SelectedVehicleType == null)
                return;

            if (string.IsNullOrWhiteSpace(PlateNo))
                return;

            KteoResponse = await CreateAppointment();
            //KteoResponse = new RantevouResponse() { status = "201", message = "Επιτυχία", rantevouid = "111" };
            if (KteoResponse.status == "201" || KteoResponse.status == "200")
            {
                MessageBox.Show(KteoResponse.message, "Επιτυχία", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();

            }
            else
            {
                MessageBox.Show($"{KteoResponse.message}", Properties.Resource.ErrorText, MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }


        public async Task<RantevouResponse> CreateAppointment()
        {
            DateTime now = DateTime.Now;

            // Μορφοποίηση για "dd/MM/yyyy"
            string dateselected = AppoitmentDate.ToString("dd/MM/yyyy");

            // Μορφοποίηση για "+00 HH:mm:ss"
            string timevalue = $"+00 {AppoitmentDate:HH:mm:ss}";


            var appointment = new RantevouData()
            {

                ikteoid = AutovisionPlugin.Settings.KTEOID,
                oxhmatype = SelectedVehicleType.type,
                dateselected = dateselected,
                timevalue = timevalue,
                plateno = SelectedVehicle.plate,
                brandname = SelectedVehicle.brand,
                modelname = SelectedVehicle.model,
                cellphone = CellPhone,
                firstname = FirstName,
                lastname = LastName,
                comments = Comments,
                checkind = SelectedCheckKind.id // Περιοδικός έλεγχος (προαιρετικό)
            };
            if (appointment.plateno == Properties.Resource.NoNumberPlate)
                appointment.plateno = "";

            var oldAppointment = await AutovisionPlugin.SearchForAppointment(appointment.plateno);

            if (oldAppointment.GetDate() < DateTime.Now.Date)
                oldAppointment = null;

            if (oldAppointment == null || oldAppointment.rantevouid == 0)
            {
                return await AutovisionPlugin.NewAppointment(appointment);
            }
            else
            {
                rantevouid = oldAppointment?.rantevouid.ToString();

                int rId = 0;
                int.TryParse(rantevouid, out rId);
                appointment.rantevouid = rId;
                return await AutovisionPlugin.UpdateAppointment(appointment);
            }


            //return new KteoResponse() { Status = "201", Message = "Η καταχώρηση Ραντεβού ολοκληρώθηκε επιτυχώς." };



            //var appointment = new KteoAppointment
            //{
            //    Ikteoid = AutovisionPlugin.Settings.KTEOID,
            //    Oxhmatype = SelectedVehicleType.type,
            //    Dateselected = dateselected,
            //    Timevalue = timevalue,
            //    Plateno = PlateNo,
            //    Brandname = BrandName,
            //    Modelname = ModelName,
            //    Cellphone = CellPhone,
            //    Firstname = FirstName,
            //    Lastname = LastName,
            //    Comments = Comments,
            //    Checkind = SelectedCheckKind.id.ToString() // Περιοδικός έλεγχος (προαιρετικό)
            //};

            //var json = JsonConvert.SerializeObject(appointment, Formatting.None);
            //var content = new StringContent(json, Encoding.UTF8, "application/json");

            //using (var client = new HttpClient())
            //    {
            //        var url = "https://rantevou.autovision.gr:10600/apex/rantevou/delta/appointment";

            //        try
            //        {
            //            var response = await client.PostAsync(url, content);
            //            var responseBody = await response.Content.ReadAsStringAsync();

            //            var result = JsonConvert.DeserializeObject<KteoResponse>(responseBody);
            //            return result;
            //            Console.WriteLine($"Status: {result?.Status}");
            //            Console.WriteLine($"Message: {result?.Message}");
            //        }
            //        catch (Exception ex)
            //        {

            //            return new KteoResponse() { Status = "error", Message = ex.Message };

            //        }
            //    }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedVehicle != null)
            {
                PopupPlateTextBox.Text = SelectedVehicle.plate;
                EditPlatePopup.IsOpen = true;
            }
        }

        private void newBtn_Click(object sender, RoutedEventArgs e)
        {

        }
    }
    /// <MetaDataID>{1de190d3-d12f-447f-b6df-6e528cbfbe91}</MetaDataID>
    public class KteoResponse
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }
    }
}
