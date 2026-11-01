using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ROOT.CIMV2.Win32;

namespace CallerIDClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
        }


        List<CallerIDLineDeviceVM> _CallerIDLines = new List<CallerIDLineDeviceVM>();

        public event PropertyChangedEventHandler PropertyChanged;

        public List<CallerIDLineDeviceVM> CallerIDLines
        {
            get
            {
                return _CallerIDLines;
            }
        }

        private void CallerIDABtn_Click(object sender, RoutedEventArgs e)
        {
            CallerIDServerProxy.SendCallData("DemoCall:2108822590");

            //if (CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections.Count > 0)
            //{
            //    foreach (var connection in CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections)
            //    {
            //        try
            //        {
            //               connection.SendMessage("2108822590");
            //        }
            //        catch (Exception error)
            //        {
            //        }
            //    }

            //}
        }

        public string DigitToOmmit { get => Tapi2CallerID.DigitToOmmit; set => Tapi2CallerID.DigitToOmmit = value; }

       
        private void CallerIDBBtn_Click(object sender, RoutedEventArgs e)
        {
            string phone = "DemoCall:2104171901";
            
            if (!string.IsNullOrWhiteSpace(DigitToOmmit))
            {
                int len = DigitToOmmit.Length;
                if (phone.Substring(0,len)==DigitToOmmit)
                {
                    phone = phone.Substring(len);
                }
            }


            CallerIDServerProxy.SendCallData(phone);

            //if (CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections.Count > 0)
            //{
            //    foreach (var connection in CallerIDServer.WebService.Handler.WebSocketMessagesHandler.connections)
            //    {
            //        try
            //        {
            //            connection.SendMessage("2104171901");
            //        }
            //        catch (Exception error)
            //        {
            //        }
            //    }

            //}
        }

        private void NewLine_Click(object sender, RoutedEventArgs e)
        {

            //_CallerIDLines.Add(new CallerIDLineDeviceVM(new CallerIDLineDevice(Guid.NewGuid().ToString("N"), "CallerID Line", "", "")));

            _CallerIDLines = _CallerIDLines.ToList();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallerIDLines)));

        }

        private void DeleteLine_Click(object sender, RoutedEventArgs e)
        {

        }
    }

    public class CallerIDLineDeviceVM: INotifyPropertyChanged
    {

        CallerIDLineDevice CallerIDLine;
        public CallerIDLineDeviceVM(CallerIDLineDevice callerIDLine)
        {
            CallerIDLine = callerIDLine;
            
        }


        public List<string> Modems
        {
            get
            {
                
                List<string> modems = new List<string>();



                foreach (POTSModem modem in POTSModem.GetInstances())
                {
                    modems.Add(modem.Name + " " + modem.AttachedTo);
                }
                return modems;
            }
        }

        // deprecated from us
        //string _Modem;
        //public string Modem
        //{
        //    get
        //    {
        //        if (IsTapiDevice)
        //            return "";

        //        if (string.IsNullOrEmpty(_Modem) && Modems.Count > SelectedModemIndex)
        //            _Modem = Modems[SelectedModemIndex];
        //        return _Modem;
        //    }

        //}

        // deprecated from us
        //string _TapiLine;
        //public string TapiLine
        //{
        //    get
        //    {
        //        if (!IsTapiDevice)
        //            return "";

        //        if (string.IsNullOrEmpty(_TapiLine) && TapiLines.Count > SelectedTapiLineIndex)
        //            _TapiLine = TapiLines[SelectedTapiLineIndex];
        //        return _TapiLine;
        //    }

        //}


        // Deprecated from us
        //int _SelectedModemIndex = 0;
        //public int SelectedModemIndex
        //{
        //    get
        //    {
        //        return _SelectedModemIndex;
        //    }
        //    set
        //    {
        //        _SelectedModemIndex = value;

        //        if (string.IsNullOrEmpty(_TapiLine) && TapiLines.Count > SelectedModemIndex)
        //            _TapiLine = TapiLines[SelectedModemIndex];

        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Modem)));
        //    }
        //}

        // deprecated from us
        //int _SelectedTapiLineIndex = 0;
        //public int SelectedTapiLineIndex
        //{
        //    get
        //    {
        //        return _SelectedTapiLineIndex;
        //    }
        //    set
        //    {
        //        _SelectedTapiLineIndex = value;

        //        if (string.IsNullOrEmpty(_TapiLine) && TapiLines.Count > SelectedTapiLineIndex)
        //            _TapiLine = TapiLines[SelectedTapiLineIndex];

        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TapiLine)));
        //    }
        //}

        // Deprecated from us
        //public List<string> TapiLines
        //{
        //    get
        //    {

        //        List<string> lines = new List<string>();


        //        foreach (var line in App.Tapi2CallerID.tapiManager.Lines)
        //            lines.Add(line.Name);
        //        return lines;
        //    }
        //}

        public string LineDescription
        {
            get
            {
                return CallerIDLine.LineDescription;
            }
            set
            {
                CallerIDLine.LineDescription = value;
            }
        }


        bool _IsTapiDevice;

        public event PropertyChangedEventHandler PropertyChanged;


        // deprecated from us
        //public bool IsTapiDevice
        //{
        //    get
        //    {
        //        return _IsTapiDevice;
        //    }
        //    set
        //    {
        //        _IsTapiDevice = value;

        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsModemDevice)));
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTapiDevice)));
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TapiLine)));
        //        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Modem)));
        //    }
        //}

        //public bool IsModemDevice
        //{
        //    get
        //    {
        //        return !_IsTapiDevice;
        //    }
        //    set
        //    {

        //    }
        //}





    }
}
