using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CallerIDClient
{

    public delegate void IncomingCall(string lineID, string caller, string calledNumber);
    public delegate void EndCall(string lineID, string caller, string calledNumber); //(int ControlerID, string Caller, int TypeID, string Type, string CalledNumber)

    public class CallerIDLineDevice
    {

        public event IncomingCall IncomingCall;

        public event EndCall EndCall;

        private SerialPort port;

        public string LineID;
        public string LineDescription;
        public string ModemName;
        public string ComPort;
        List<string> ErrorsLog = new List<string>();


        public CallerIDLineDevice(string lineID, string lineDescription, string modemName, string comPort)
        {
            LineID = lineID;
            LineDescription = lineDescription;
            ModemName = modemName;
            ComPort = comPort;
            try
            {
                port = new SerialPort(ComPort, 9600, Parity.None, 8, StopBits.One);
            }
            catch (Exception error)
            {

                
            }
            //port.DataReceived += Port_DataReceived;
        }


        private void Port_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort sp = (SerialPort)sender;
            string text = sp.ReadExisting();
            //System.Windows.MessageBox.Show(text);
            string[] result = Regex.Split(text, "\r\n|\r|\n");

            string idPhoneLine = (from line in result
                                  where line.IndexOf("NMBR") == 0
                                  select line).FirstOrDefault();
            //System.Windows.MessageBox.Show(idPhoneLine);
            if (!string.IsNullOrEmpty(idPhoneLine))
            {
                string phone = idPhoneLine.Replace("NMBR", "");
                phone = phone.Replace("=", "");
                phone = phone.Trim();
                //System.Windows.MessageBox.Show("in " + phone);

                IncomingCall(LineID, phone, LineDescription);
            }
        }

        public void Start()
        {
            try
            {
                port.DataReceived += Port_DataReceived;
                port.Open();

                bool sds = port.IsOpen;

                port.Write("ATZ\r\n");
                port.Write("AT+VCID=1\r\n");

            }
            catch (Exception error)
            {
                Log(error.Message);
            }
        }

        private void Log(string message)
        {
            ErrorsLog.Add(message);
        }

        public void Stop()
        {
            try
            {

                port.Close();

            }
            catch (Exception error)
            {
                Log(error.Message);
            }
        }
    }
}
