
using JulMar.Atapi;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;


namespace CallerIDClient
{

    //public delegate void IncomingCall(string ControlerID, string caller, string calledNumber);
    //public delegate void EndCall(string ControlerID, string caller, string calledNumber); //(int ControlerID, string Caller, int TypeID, string Type, string CalledNumber)

    /// <MetaDataID>{a1e0291a-1c4c-4575-8c2f-2cb64766f8bf}</MetaDataID>
    public class Tapi2CallerID
    {

        private SerialPort port;


        public event IncomingCall IncomingCall;

        public event IncomingCall EndCall;

        internal TapiManager tapiManager = new TapiManager("TapiCallMonitor.net");

        const int COLUMNS_CID = 1;
        const int COLUMNS_STATE = 2;
        const int COLUMNS_CALLER = 3;
        const int COLUMNS_CALLED = 4;

        public Tapi2CallerID()
        {
            //MessageBox.Show("Initializetapi3");


            Initializetapi();
            InitializeSerialPortCallerID();
        }


        List<CallerIDLineDevice> CallerIDLines = new List<CallerIDLineDevice>();
        CallerIDLineDevice CallerIDLineDevice;
        private void InitializeSerialPortCallerID()
        {


            foreach (ROOT.CIMV2.Win32.POTSModem modem in ROOT.CIMV2.Win32.POTSModem.GetInstances())
            {

                var callerIDLineDevice = new CallerIDLineDevice("", "", modem.Name, modem.AttachedTo);
                //MessageBox.Show("modem = " + modem.Name + "  " + modem.AttachedTo);
                CallerIDLines.Add(callerIDLineDevice);
                callerIDLineDevice.IncomingCall += CallerIDLineDevice_IncomingCall;
                callerIDLineDevice.Start();
            }

        }

        private void CallerIDLineDevice_IncomingCall(string lineID, string caller, string calledNumber)
        {
            //MessageBox.Show("IncomingCall call " + lineID + " - " + caller + " - " + calledNumber);

            string phone = caller;

            //MessageBox.Show("caller = " + phone + " - " + "Digit = "+ DigitToOmmit);
            if (!string.IsNullOrWhiteSpace(DigitToOmmit))
            {
                int len = DigitToOmmit.Length;
                if (phone.Substring(0, len) == DigitToOmmit)
                {
                    phone = phone.Substring(len);
                }
            }

            //MessageBox.Show("phone after = " + phone);

            CallerIDServerProxy.SendCallData(phone,false);


            //if (CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections.Count > 0)
            //{
            //    foreach (var connection in CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections)
            //    {
            //        try
            //        {
            //            connection.SendMessage(caller);
            //        }
            //        catch (Exception error)
            //        {
            //        }
            //    }

            //}
        }



        string tapiDeviceName = "LSI USB 2.0 Soft Modem";
        static public string DigitToOmmit
        {
            get
            {
                var appRegkey = CommerceSuite.AppRegistry.OpenSubKey(@"Software\ArionSoftware");
                if (appRegkey == null)
                    return "";
                else
                    return appRegkey.GetValue("DigitToOmmit") as string;
            }
            set
            {
                var appRegkey = CommerceSuite.AppRegistry.OpenSubKey(@"Software\ArionSoftware", true);
                if (appRegkey == null)
                    appRegkey = CommerceSuite.AppRegistry.CreateSubKey(@"Software\ArionSoftware");
                appRegkey.SetValue("DigitToOmmit", value);
            }
        }


        void Initializetapi()
        {
            try
            {
                if (tapiManager.Initialize() == false&&string.IsNullOrWhiteSpace(CallerIDClient.SipClientSettings.Current.SipServer))
                {
                    MessageBox.Show("No Tapi devices found.");
                    return;
                }


                //Microsoft.Win32.RegistryKey settinsKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\Commerce\Settings");
                //if (settinsKey == null)
                //    return;

                //tapiDeviceName = settinsKey.GetValue("TapiDeviceName") as string;
                //settinsKey.Close();
                if (string.IsNullOrEmpty(tapiDeviceName))
                    return;
                foreach (TapiLine line in tapiManager.Lines)
                {
                    try
                    {
                        if (line.Name == tapiDeviceName)
                        {

                            line.Open(MediaModes.All);
                            line.NewCall += OnNewCall;
                            line.CallInfoChanged += new EventHandler<CallInfoChangeEventArgs>(line_CallInfoChanged);
                            //line.Monitor();
                        }
                    }
                    catch (TapiException ex)
                    {

                    }
                }

            }
            catch (Exception e)
            {

            }
        }


        void line_CallInfoChanged(object sender, CallInfoChangeEventArgs e)
        {
            try
            {
                TapiCall call = e.Call;
                if (e.Change == CallInfoChangeTypes.CallerId)
                {

                    //if (_EventConsumer != null)
                    {
                        lock (Calls)
                        {
                            if (!Calls.ContainsKey(call.ToString()))
                            {
                                Calls[call.ToString()] = System.DateTime.Now;
                                string callerNumber = call.CallerId;
                                string calledNumber = call.CalledId;

                                IncomingCall.Invoke(tapiDeviceName, callerNumber, calledNumber);
                                //_EventConsumer.IncomingCall(0, callerNumber, 0, "", calledNumber);
                            }
                            else if ((System.DateTime.Now - Calls[call.ToString()]).TotalSeconds > 30)
                            {

                                Calls[call.ToString()] = System.DateTime.Now;
                                string callerNumber = call.CallerId;
                                string calledNumber = call.CalledId;
                                IncomingCall.Invoke(tapiDeviceName, callerNumber, calledNumber);
                                //_EventConsumer.IncomingCall(0, callerNumber, 0, "", calledNumber);
                            }

                        }
                    }

                }
            }
            catch (Exception error)
            {


            }
        }
        System.Collections.Generic.Dictionary<string, DateTime> Calls = new Dictionary<string, DateTime>();
        private void OnNewCall(object sender, NewCallEventArgs e)
        {
            //if (this.InvokeRequired)
            //{
            //    EventHandler<NewCallEventArgs> eh = OnNewCall;
            //    this.BeginInvoke(eh, new object[] { sender, e });
            //    return;
            //}

            try
            {
                TapiLine line = (TapiLine)sender;
                TapiCall call = e.Call;

                //if (_EventConsumer != null && !string.IsNullOrEmpty(call.CallerId))
                {

                    lock (Calls)
                    {
                        if (!Calls.ContainsKey(call.ToString()))
                        {
                            Calls[call.ToString()] = System.DateTime.Now;
                            string callerNumber = call.CallerId;
                            string calledNumber = call.CalledId;
                            IncomingCall.Invoke(tapiDeviceName, callerNumber, calledNumber);
                            //_EventConsumer.IncomingCall(0, callerNumber, 0, "", calledNumber);
                        }
                        else if ((System.DateTime.Now - Calls[call.ToString()]).TotalSeconds > 30)
                        {

                            Calls[call.ToString()] = System.DateTime.Now;
                            string callerNumber = call.CallerId;
                            string calledNumber = call.CalledId;
                            IncomingCall.Invoke(tapiDeviceName, callerNumber, calledNumber);
                            //_EventConsumer.IncomingCall(0, callerNumber, 0, "", calledNumber);
                        }

                    }


                }
            }
            catch (Exception error)
            {


            }



        }



    }

}
