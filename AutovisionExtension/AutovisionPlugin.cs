using CallerIDExtensions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

namespace AutovisionExtension
{
    /// <MetaDataID>{894eb652-3488-4014-af8a-0f8cddd730f4}</MetaDataID>
    public class AutovisionPlugin : CallerIDExtensions.ICallerIDPlugin
    {

        string BearerToken;
        public static Settings Settings;

        Dictionary<string, Task<CallerData>> GetCallerDataTasks = new Dictionary<string, Task<CallerData>>();
        public async Task<CallerData> GetCallerID(string phoneNumber)
        {
            try
            {
                Task<CallerData> getCallerDataTask = null;
                lock (GetCallerDataTasks)
                {
                    GetCallerDataTasks.TryGetValue(phoneNumber, out getCallerDataTask);
                }

                if (getCallerDataTask != null)
                {

                    var m_callerData = await getCallerDataTask;
                    return m_callerData;
                }
                else
                {
                    getCallerDataTask = MakeGetCallerIDRestApiCall(phoneNumber);
                    lock (GetCallerDataTasks)
                        GetCallerDataTasks[phoneNumber] = getCallerDataTask;

                    var m_callerData = await getCallerDataTask;
                    return m_callerData;

                }


            }
            catch (Exception error)
            {

                return new CallerData() { CallerDataTable = new DataTable(), Description = "Δεν βρέθηκε πελάτης." };
            }

        }


        public string GetSettingsProperty(string key)
        {
            return Settings.GetType().GetProperty(key)?.GetValue(Settings, null) as string;
        }

        async Task<CallerData> MakeGetCallerIDRestApiCall(string phoneNumber)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(BearerToken))
                    BearerToken = await GetBearerToken();
#if DEBUG
                //phoneNumber = "6944202022";
#endif
                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, $"https://rantevou.autovision.gr:10600/apex/rantevou/delta/get_card/{Settings.KTEOID}/{phoneNumber}");
                request.Headers.Add("Authorization", $"Bearer {BearerToken}");

                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync();
                if (json.Trim() == "NO_DATA_FOUND")
                    return new CallerData() { CallerDataTable = new DataTable(), Description = "Δεν βρέθηκε πελάτης." };

                //json = @"{
                //               ""name"": ""ΙΩΑΝΝΗΣ"",
                //               ""surname"": ""ΒΛΑΧΑΚΗΣ"",
                //               ""phone"": ""6944202022"",
                //               ""url"": ""https://rantevou.autovision.gr:10600/apex/f?p=111:14:&SESSION.::::P14_CUSTOMER_ID:293000284675"",
                //               ""vehicles"": [
                //                   {
                //                       ""plate"": ""ΗΖΒ5201"",
                //                       ""oxhmatype"": ""Επιβατικό"",
                //                       ""brand"": ""Ακαθόριστο"",
                //                       ""model"": ""Ακαθόριστο"",
                //                       ""kteo_expires_at"": ""23/11/2025"",
                //                       ""kek_expires_at"": ""22/11/2025""
                //                   },
                //                   {
                //                       ""plate"": ""ΗΚΤ2209"",
                //                       ""oxhmatype"": ""Επιβατικό"",
                //                       ""brand"": ""TOYOTA MOTOR EUROPE NV/SA"",
                //                       ""model"": ""TOYOTA AURIS"",
                //                       ""kteo_expires_at"": ""02/07/2026"",
                //                       ""kek_expires_at"": ""02/07/2025""
                //                   },
                //                   {
                //                       ""plate"": ""ΗΚΤ2210"",
                //                       ""oxhmatype"": ""Επιβατικό"",
                //                       ""brand"": ""TOYOTA"",
                //                       ""model"": ""TOYOTA YARIS"",
                //                       ""kteo_expires_at"": ""16/11/2025"",
                //                       ""kek_expires_at"": ""11/11/2025""
                //                   }
                //               ]
                //           }";
                var customer = Newtonsoft.Json.JsonConvert.DeserializeObject<Customer>(json, new Newtonsoft.Json.JsonSerializerSettings
                {
                    DateFormatString = "dd/MM/yyyy"
                });

                CallerData callerData = new CallerData()
                {
                    CallerDataUrl = customer.url,
                    CallerDataTable = ConvertToDataView(customer.vehicles),
                    CallerPhoneNumber = phoneNumber,
                    CallerInfoText = string.Format(Properties.Resource.CallerDataSummary, customer.vehicles.Count),
                    Tag = customer
                };
                return callerData;
            }
            catch (Exception error)
            {

                return new CallerData() { CallerDataTable = new DataTable(), Description = "Δεν βρέθηκε πελάτης." };
            }

        }
        static async Task<string> GetBearerToken()
        {

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Get, "https://rantevou.autovision.gr:10600/apex/rantevou/delta/get_bearer_token");
            request.Headers.Add("MY_API_KEY", Settings.ApiKey);
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<TokenResponse>(await response.Content.ReadAsStringAsync()).bearer_token;

        }

        public static bool IsGreekMobileNumber(string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber))
                return false;
            // Greek mobile number patterns
            var internationalPattern = @"^\+3069\d{8}$";
            var localPattern = @"^69\d{8}$";

            return Regex.IsMatch(phoneNumber, internationalPattern) || Regex.IsMatch(phoneNumber, localPattern);
        }

        internal static async Task<RantevouResponse> NewAppointment(RantevouData appointment)
        {

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "https://rantevou.autovision.gr:10600/apex/rantevou/delta/appointment");
            string token = await GetBearerToken();
            string dd = "Bearer FNWZFXHBX8TT2Y35R8YTG649SJWBEY";
            string b_token = $"Bearer {token}";
            request.Headers.Add("Authorization", b_token);
            var content = new StringContent(JsonConvert.SerializeObject(appointment), null, "application/json");
            request.Content = content;
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<RantevouResponse>(json);

        }

        internal static async Task<RantevouResponse> UpdateAppointment(RantevouData appointment)
        {

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "https://rantevou.autovision.gr:10600/apex/rantevou/delta/upd_appointment");

            string token = await GetBearerToken();
            string dd = "Bearer FNWZFXHBX8TT2Y35R8YTG649SJWBEY";
            string b_token = $"Bearer {token}";
            request.Headers.Add("Authorization", b_token);


            var content = new StringContent(JsonConvert.SerializeObject(appointment), null, "application/json");
            request.Content = content;
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            var responseData = JsonConvert.DeserializeObject<RantevouResponse>(json);
            return responseData;

        }



        internal static async Task<RantevouData> SearchForAppointment(string plate)
        {

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Get, $"https://rantevou.autovision.gr:10600/apex/rantevou/delta/get_appointment/293/{plate}");

            string token = await GetBearerToken();
            string dd = "Bearer FNWZFXHBX8TT2Y35R8YTG649SJWBEY";
            string b_token = $"Bearer {token}";
            request.Headers.Add("Authorization", b_token);


            //var content = new StringContent(JsonConvert.SerializeObject(appointment), null, "application/json");
            //request.Content = content;
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            var responseData = JsonConvert.DeserializeObject<RantevouData>(json);
            return responseData;

        }



        internal static async Task<RantevouResponse> DeleteAppointment(RantevouIdentity appointment)
        {

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "https://rantevou.autovision.gr:10600/apex/rantevou/delta/del_appointment");
            string token = await GetBearerToken();
            string dd = "Bearer FNWZFXHBX8TT2Y35R8YTG649SJWBEY";
            string b_token = $"Bearer {token}";
            request.Headers.Add("Authorization", b_token);

            var content = new StringContent(JsonConvert.SerializeObject(appointment), null, "application/json");
            request.Content = content;
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<RantevouResponse>(await response.Content.ReadAsStringAsync());

        }





        public async Task<bool> DeleteEvent(int eventID)
        {
            RantevouResponse KteoResponse = await DeleteAppointment(new RantevouIdentity() { ikteoid = AutovisionPlugin.Settings.KTEOID, rantevouid = eventID });


            if (KteoResponse.status == "201" || KteoResponse.status == "200")
            {

                return true;

            }
            else
            {
                MessageBox.Show($"{KteoResponse.message}", Properties.Resource.ErrorText, MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }




        }

        //bool ICallerIDPlugin.CreateEvent(Window ownerWindow, DateTime dateTime, ref string identity, string contactName, CallerData callerData, ref string eventID)
        //{
        //    throw new NotImplementedException();
        //}

        public  bool CreateEvent(Window ownerWindow, DateTime dateTime, ref string identity, string contactName, CallerData callerData, ref string eventID, ref DateTime actualDate)
        {

            if (!Settings.AutoVisionAppoitmentsEnable)
                return true;

            if (callerData.CallerDataTable == null)
            {
                var callerDataTask = GetCallerID(callerData.CallerPhoneNumber);

                if (callerDataTask.Wait(TimeSpan.FromSeconds(30)))
                {
                    callerData.CallerDataTable = callerDataTask.Result.CallerDataTable;
                    callerData.CallerDataUrl = callerDataTask.Result.CallerDataUrl;
                    callerData.CallerPhoneNumber = callerDataTask.Result.CallerPhoneNumber;
                    callerData.CallerInfoText = callerDataTask.Result.CallerInfoText;
                }
                else
                {

                    //MessageBox.Show("Cannot connect to Autovision server to retrieve vehicle data.", "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    MessageBox.Show(Properties.Resource.AutovisionServerConnectionError, Properties.Resource.ConnectionErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;

                }
            }

            var calendarEventWindow = new CalendarEventWindow();
            calendarEventWindow.rantevouid = eventID;
            string plateNo = identity;

            string pattern = @"\b([A-Z\u0391-\u03A9]{2,3}\s?\d{1,4})\b";

            var customer = callerData.GetCustomer();
            if(customer==null)
                customer = new Customer() { vehicles = new List<Vehicle>() };


            var vehicle = customer?.vehicles.Where(x => x.plate == plateNo).FirstOrDefault();

            if (vehicle == null)
            {
                vehicle = new Vehicle() { plate = Properties.Resource.NoNumberPlate, oxhmatype = "C" };
                customer.vehicles.Add(vehicle);

                if (plateNo!=null&& Regex.IsMatch(plateNo, pattern))
                    vehicle.plate = plateNo;
            }

            if (plateNo!=null&& Regex.IsMatch(plateNo, pattern))
            {
                var eventTask = Task<RantevouData>.Run(async () =>
                {
                    return await SearchForAppointment(plateNo);
                });
                eventTask.Wait();

                var appointment = eventTask.Result;

                if (appointment.GetDate() < DateTime.Now.Date)
                    appointment = null;

                if (appointment != null)
                {
                    eventID = appointment.rantevouid.ToString();

                    vehicle.checkKind = appointment.checkind;
                    vehicle.oxhmatype = appointment.oxhmatype;
                    vehicle.brand = appointment.brandname;
                    vehicle.model = appointment.modelname;

                }

            }

            if (identity == null)
                plateNo = Properties.Resource.NoNumberPlate;






            calendarEventWindow.Owner = ownerWindow;
            calendarEventWindow.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

            calendarEventWindow.Vehicles = customer.vehicles;
            calendarEventWindow.SelectedVehicle = vehicle;


            //var vehicleRaw = callerData.CallerDataTable.Rows.OfType<DataRow>().Where(r => r["Αρ. Κυκλοφορίας"]?.ToString() == plateNo).FirstOrDefault();
            calendarEventWindow.PlateNo = vehicle.plate;

            if (string.IsNullOrWhiteSpace(calendarEventWindow.PlateNo))
            {
                calendarEventWindow.PlateNo = Properties.Resource.NoNumberPlate;
            }
            calendarEventWindow.DateSelected = dateTime.ToString("dd/MM/yyyy HH:mm");
            calendarEventWindow.AppoitmentDate = dateTime;

            string modelName = vehicle.model;
            string brandName = vehicle.brand;


            calendarEventWindow.ModelName = modelName;
            calendarEventWindow.BrandName = brandName;
            var selectedVehicleType = calendarEventWindow.VehicleTypes.Where(x => x.type == vehicle.oxhmatype).FirstOrDefault();
            if (selectedVehicleType != null)
                calendarEventWindow.SelectedVehicleType = selectedVehicleType;


            var selectedCheckKind = calendarEventWindow.CheckKinds.Where(x => x.id == vehicle.checkKind).FirstOrDefault();
            if (selectedCheckKind != null)
                calendarEventWindow.SelectedCheckKind = selectedCheckKind;


            if (contactName != null)
            {
                calendarEventWindow.FirstName = contactName.Trim().Split(' ').FirstOrDefault();

                if (calendarEventWindow.FirstName != null)
                    calendarEventWindow.LastName = contactName.Trim().Substring(calendarEventWindow.FirstName.Length)?.Trim();

            }
            calendarEventWindow.CellPhone = callerData.CallerPhoneNumber;


            calendarEventWindow.ShowDialog();
            if (calendarEventWindow.DialogResult == true)
            {

                vehicle = calendarEventWindow.SelectedVehicle;
                identity = vehicle.plate;
                vehicle.oxhmatype = calendarEventWindow.SelectedVehicleType.type;
                vehicle.model = calendarEventWindow.ModelName;
                vehicle.brand = calendarEventWindow.BrandName;

                //callerData.TaskDateText
                //callerData.Type
                //callerData.Description
                callerData.Identity = calendarEventWindow.PlateNo; ;
                callerData.Type = calendarEventWindow.SelectedCheckKind?.description;
                callerData.TaskDateText = calendarEventWindow.DateSelected;
                callerData.Description = contactName;



                if (calendarEventWindow.SelectedCheckKind != null)
                    vehicle.checkKind = calendarEventWindow.SelectedCheckKind.id;

                //if (callerData.CallerDataTable == null)
                //{
                //    Vehicle vehicle = new Vehicle() { plate = identity, brand = calendarEventWindow.BrandName, model = calendarEventWindow.ModelName, oxhmatype = calendarEventWindow.SelectedVehicleType.type };
                //    callerData.CallerDataTable = ConvertToDataView(new List<Vehicle>() { vehicle });
                //}

                eventID = calendarEventWindow.KteoResponse?.rantevouid;
                actualDate = calendarEventWindow.AppoitmentDate;


            }
            else
                return false;


            return true;
        }
        public void Initialize(string settingsJson)
        {
            Settings = new Settings();
            if (!string.IsNullOrWhiteSpace(settingsJson))
            {
                try
                {
                    Settings = Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(settingsJson);
                }
                catch (Exception error)
                {
                }

            }

            // Δεν απαιτείται αρχικοποίηση για αυτήν την επέκταση.
        }
        public string ShowSettings(System.Windows.Window owner, string settingsJson)
        {



            var settimgs = new AutovisionExtensionSettings(settingsJson);
            settimgs.Owner = owner;
            settimgs.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
            settimgs.ShowDialog();
            string settingJson = settimgs.SettingsJson;

            Settings = new Settings();
            if (!string.IsNullOrWhiteSpace(settingsJson))
            {
                try
                {
                    Settings = Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(settingsJson);
                }
                catch (Exception error)
                {
                }

            }
            return settingJson;

        }
        /// <summary>
        /// Μετατρέπει μια λίστα οχημάτων σε DataView με ελληνικά ονόματα στηλών.
        /// </summary>
        public static DataTable ConvertToDataView(List<Vehicle> vehicles)
        {
            var table = new DataTable("Οχήματα");

            // Δημιουργία στηλών με περιγραφικά ελληνικά ονόματα
            table.Columns.Add("Αρ. Κυκλοφορίας");      // plate
            table.Columns.Add("Τύπος Οχήματος");       // oxhmatype
            table.Columns.Add("Μάρκα");                // brand
            table.Columns.Add("Μοντέλο");              // model
            table.Columns.Add("Λήξη ΚΤΕΟ");            // kteo_expires_at
            table.Columns.Add("Λήξη ΚΕΚ");             // kek_expires_at

            // Προσθήκη γραμμών
            foreach (var v in vehicles)
            {
                table.Rows.Add(
                    v.plate,
                    v.oxhmatype,
                    v.brand,
                    v.model,
                    v.kteo_expires_at,
                    v.kek_expires_at
                );
            }

            return table;
        }

    }

    /// <MetaDataID>{3910fd97-7bb5-47e2-bef0-49110329a5bc}</MetaDataID>
    public class TokenResponse
    {
        public string bearer_token { get; set; }
    }
}
