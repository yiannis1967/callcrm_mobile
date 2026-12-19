using System;

using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
using System.Management;
using System.Security.Principal;
using System.DirectoryServices;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.ServiceModel.Channels;
using System.ServiceModel;
using System.Net;
using System.IO;
using System.Xml.Linq;
using System.Security.Cryptography;

using System.Security.Cryptography.X509Certificates;
using System.Net.Security;

using System.Net.Http;
using CommerceSuite;

namespace SoftwareLockNet
{

    /// <MetaDataID>{fa25689e-b530-4122-b293-ecbb19a4e408}</MetaDataID>
    [System.Runtime.InteropServices.Guid("A225AC73-8F96-47CE-82CE-2CB2D476FD48")]
    interface ILocker
    {
        bool IsLocked();
        bool UnLock(string unLockKey);
        string GetLockCode();

    };

    /// <MetaDataID>{490f5da8-33a7-4464-8c05-28dd2c8cb080}</MetaDataID>
    [System.Runtime.InteropServices.Guid("A89BEF12-80CB-4626-A70D-5F9B6E26769D"), ClassInterface(ClassInterfaceType.None), ComSourceInterfaces(typeof(ILocker))]

    public class Locker
    {
        public static List<Locker> AppsLocks = new List<Locker>();

        internal static Guid ProductGuid;
        static Locker _CurrentAppLocker;
        public static Locker CurrentAppLocker
        {
            get
            {
                return _CurrentAppLocker;
            }
            private set
            {
                _CurrentAppLocker = value;
            }
        }

        String Company;
        string Product;
        public string UnLockKey = " ";

        public readonly string AppID;

        static Locker()
        {
            System.Net.ServicePointManager.Expect100Continue = false;
            GetServerConnectionData();
        }
        public static List<Locker> AppLockers = new List<Locker>();

        public override string ToString()
        {
            return ApplicationName;
        }
        public String ApplicationName;
        public Locker(string company, string versionID, string appID, string applicationName, AppPolicyInfoService.NativeLock[] nativeLocks)
        {
            NativeLocks = nativeLocks;
            _VersionID = versionID;
            ApplicationName = applicationName;
            string lockID = "{A842D6E4-E648-4435-A017-205DA387171E}";
            AppID = appID;
            Company = company;

            LockID = lockID;
            CRCTool.Init(CRCTool.CRCCode.CRC32);




            UnLockKey = GetUnlockKey(appID, lockID);
            if (UnLockKey == null)
                UnLockKey = "";

            //regKey.SetKeyValue("Key",unLockKey);
            //	regKey.Close();

        }
        public AppPolicyInfoService.NativeLock[] NativeLocks;
        public bool IsRent;
        public Locker(string company, string versionID, string appID, string applicationName, bool isRent, AppPolicyInfoService.NativeLock[] nativeLocks)
        {
            NativeLocks = nativeLocks;
            _VersionID = versionID;
            IsRent = isRent;
            ApplicationName = applicationName;
            string lockID = "{A842D6E4-E648-4435-A017-205DA387171E}";
            AppID = appID;
            Company = company;

            LockID = lockID;
            CRCTool.Init(CRCTool.CRCCode.CRC32);

            AppLockers.Add(this);


            UnLockKey = GetUnlockKey(appID, lockID);
            if (UnLockKey == null)
                UnLockKey = "";
        }

        public static string GetUnlockKey(string appID, string lockID)
        {
            CommerceSuite.AppRegistryKey key = CommerceSuite.AppRegistry.OpenSubKey(@"SOFTWARE\" + appID + @"\" + lockID);

            if (key == null)
                return "";
            else
                return key.GetValue("UnlockKey") as string;

            return "";
        }

        public static void SetCurrentLock(string appID, string lockID)
        {
            CommerceSuite.AppRegistryKey key = CommerceSuite.AppRegistry.OpenSubKey(@"SOFTWARE\" + appID);
            if (key == null)
                key = CommerceSuite.AppRegistry.CreateSubKey(@"SOFTWARE\" + appID);
            key.SetValue("CurrentVersion", lockID);
        }
        //AppPolicyInfoService  https://arionapplicationsstore.azurewebsites.net/AppPolicyInfo.svc
        //AppRegistrationService https://arionapplicationsstore.azurewebsites.net/AppRegistration.svc

        //ArionAppStore https://arionapplicationsstore.azurewebsites.net///ResourceGroupManager.svc

        public static string GetCurrentLock(string appID)
        {
            CommerceSuite.AppRegistryKey key = CommerceSuite.AppRegistry.OpenSubKey(@"SOFTWARE\" + appID);
            if (key == null)
                key = CommerceSuite.AppRegistry.CreateSubKey(@"SOFTWARE\" + appID);
            string lockID = key.GetValue("CurrentVersion") as string;
            return lockID;
        }


        private void SetUnlockKey(string appID, string lockID, string unLockKey)
        {
            CommerceSuite.AppRegistryKey key = CommerceSuite.AppRegistry.OpenSubKey(@"SOFTWARE\" + appID + @"\" + lockID);

            if (key == null)
                key = CommerceSuite.AppRegistry.CreateSubKey(@"SOFTWARE\" + appID + @"\" + lockID);
            key.SetValue("UnlockKey", unLockKey);

        }
        public bool UnLock(string unLockKey)
        {

            if (!OldLock)
            {
                if (unLockKey != null && unLockKey.Trim().Length > 0)
                    SetUnlockKey(AppID, LockID, unLockKey);
            }
            UnLockKey = unLockKey;

            string ProductSerialNumber = GetLockCode();
            int length = ProductSerialNumber.Length;
            int Num = 0;
            string StrNum = LockID;
            while (length > 1)
            {
                Num = 0;
                for (int i = 0; i != length; i++)
                {
                    try
                    {
                        Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
                    }
                    catch (System.Exception Error)
                    {

                    }
                }

                StrNum = Num.ToString();

                //TempProdNum=StrNum;
                length = StrNum.Length;
            }
            if (Num > ProductSerialNumber.Length - 1)
                Num = Num - ProductSerialNumber.Length;
            BuildLockKey(ref ProductSerialNumber, Num, OldLock);
            if (ProductSerialNumber.Trim().ToLower() == unLockKey.Trim().ToLower())
            {

                SetCurrentLock(ProductGuid.ToString(), VersionID);

                CurrentAppLocker = this;

                return true;
            }
            return false;
        }
        ArionAppStore.IResourceGroupManager _ResourceGroupManager;
        public ArionAppStore.IResourceGroupManager ResourceGroupManager
        {

            get
            {
                if (_ResourceGroupManager == null)
                {
                    //string serverURL = ServerURL;
                    //serverURL = "http://localhost/";

                    CustomBinding customBinding = new CustomBinding();
                    customBinding.SendTimeout = TimeSpan.FromSeconds(120);
                    customBinding.ReceiveTimeout = TimeSpan.FromSeconds(120);

                    customBinding.Elements.Add(new BinaryMessageEncodingBindingElement());

                    BasicHttpBinding binding = new BasicHttpBinding();
                    binding.MaxReceivedMessageSize = 13107200;
                    //System.Windows.Forms.MessageBox.Show(ServerURL + "ResourceGroupManager.svc");
                    EndpointAddress endpointAddress = new EndpointAddress(ServerURL + "ResourceGroupManager.svc");
                    _ResourceGroupManager = new ArionAppStore.ResourceGroupManagerClient(binding, endpointAddress);
                }
                return _ResourceGroupManager;

            }
        }


        public bool IsExpired;


        public bool IsLocked()
        {
            //   return false;
            try
            {
                string serialNumber = GetLockCode();
                string deviceID = GetWebDeviceID();
                string regnum = AppRegistrationService.GetRegistrationNumberAsync(serialNumber, deviceID, AppID).GetAwaiter().GetResult();
                UnLockKey = regnum;
                if (regnum == "Expired")
                    IsExpired = true;

                return !UnLock(regnum);
            }
            catch (Exception error)
            {
                if (IsRent)
                    return true;
            }

            return !UnLock(UnLockKey);

        }
        CRCTool CRCTool = new CRCTool();

        public bool OldLock = false;

        public static string GetDeviceID()
        {
            // vvv 
#if DEBUG
            if (ProductGuid == new Guid("{E1C81254-0ECE-4418-8AF3-5183C39C2469}"))
            {
                //return "30303030303030303030303030303030303834332D313033302D343031312D393833352D363134382D353333342D3236303834332D313033302D343031312D393833352D363134382D353333342D3236"; // antico
                //return "424645424642464630303033303641392F4335305A375A312F434E3732323030333838303231302F4335305A375A313845333130373833304530363031333634373738"; // chronas
                //return "424645424642464630303033303641392F4A464B515931322F434E3732323030343548303149362F4A464B51593132313833353432383034353435"; // sotiris
                //return "424645424642464630303032303641372F3256395346354A2F434E373232303032354C30304F372F3256395346354A3033333433324235443433333532303830323738"; // munchies
                //return "App{E1C81254-0ECE-4418-8AF3-5183C39C2469}";
                //return "42464542464246463030303330364333435A4335333231573947435A433533323157394735303032364237373833303545374442"; // Vergos
                //return "42464542464246463030303330364333494E56414C4944533452363133323535303032364237363834323741423737"; // papadimitriou
                //return "42464542464246463030303330364333435A4335303231375248435A43353032313752483833323630373041304330383030343830353337"; // Munchies Chalandri
                //return "42464542464246463030303330364333494E56414C4944533442323433363241413030303030303030303030353036"; // Burger Bar Volos
                //return "42464542464246463030303330364333435A4334333234304450435A433433323430445035303032364237333830433130373742"; // Urban Kitchen
                //return "424645424642464630303033303643332F333530594242322F434E373031363335424F303246382F33353059424232313931303242383034333530"; // Protomastoras
                //return "42464542464246463030303330364333435A4334333032475633435A433433303247563335303032364237363834323742424535"; // Romano
                //return "424645424642464630303033303641392F315450444E5A312F434E3732323030334135303147372F315450444E5A31533134544E534146333532383233"; // Number 1
                //return "42464542464246463030303330364333494E56414C4944533442323434323235303032364237333830433130373635"; //Tsakris
                //return "42464542464246463030303330364333533453333933343335303032364237333831304234443236"; // Yiayiades
                //return "42464542464246463030303330364333533457303137323435303032364237333831313742313734"; // Number server
                //return "42464542464246463030304130363533504A4A474B30474359455934493634434531313132503652414345345F324530305F314131375F453537332E"; // Serres Kaliteros
                //return "42464542464246463030303130363741435A43313032434E5256435A43313032434E525639564D5734445344";// Meridian Menu editor Number 1
                //return "4246454246424646303030343036453359414E595559414E59554C414D4C4343433231323430343031"; // doplhins
                //return "42464542464246463030303330364333435A4335313235394E53435A4335313235394E5335303032364237333831424345434630"; //mio gusto
                //return "42464542464246463030303330364333435A43353135314A5353435A43353135314A535335303032364237333831313741393735"; //Colosseo e-food
                return "424645424642464630303039303645392F364B4251534D322F434E50453130303739523043484F2F364B4251534D3235303032364237363836354641333042232"; // akonidis


            }
            if (ProductGuid == new Guid("{d32aa321-93ec-4d01-80b3-eb596a26c947}"))
            {
                return "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E"; // info@kteonet.gr
            }

            return "30303030303030303030303030303030303835362D383333312D333038312D323539332D303234392D333830302D3739303835362D383333312D333038312D323539332D303234392D333830302D3739"; // efood server

#endif
            //return "42464542464246463030303130364535434E463934323143365A434E463934323143365A35564A3141424144";
            //return "424645424642464630303033303643332E435748484A33322E434E3730313633343951303044512E435748484A3332573459304C434145";
            return GetComputerSid().ToString();
        }

        public static string GetWebDeviceID()
        {
            // vvv 
#if DEBUG
            if (ProductGuid == new Guid("{E1C81254-0ECE-4418-8AF3-5183C39C2469}"))
            {

                //return "30303030303030303030303030303030303834332D313033302D343031312D393833352D363134382D353333342D3236303834332D313033302D343031312D393833352D363134382D353333342D3236";// antico
                //return "424645424642464630303033303641392F4335305A375A312F434E3732323030333838303231302F4335305A375A313845333130373833304530363031333634373738"; // chronas
                //return "App{E1C81254-0ECE-4418-8AF3-5183C39C2469}";
                //return "424645424642464630303033303641392F4A464B515931322F434E3732323030343548303149362F4A464B51593132313833353432383034353435"; // sotiris
                //return "424645424642464630303032303641372F3256395346354A2F434E373232303032354C30304F372F3256395346354A3033333433324235443433333532303830323738"; // munchies
                //return "42464542464246463030303330364333435A4335333231573947435A433533323157394735303032364237373833303545374442"; // vergos
                //return "42464542464246463030303330364333494E56414C4944533452363133323535303032364237363834323741423737"; // papadimitriou
                //return "42464542464246463030303330364333435A4335303231375248435A43353032313752483833323630373041304330383030343830353337"; // Munchies Chalandri
                //return "42464542464246463030303330364333494E56414C4944533442323433363241413030303030303030303030353036"; // Burger Bar Volos
                //return "42464542464246463030303330364333435A4334333234304450435A433433323430445035303032364237333830433130373742"; // Urban Kitchen
                //return "424645424642464630303033303643332F333530594242322F434E373031363335424F303246382F33353059424232313931303242383034333530"; // Protomastoras
                //return "42464542464246463030303330364333435A4334333032475633435A433433303247563335303032364237363834323742424535"; // Romano
                //return "424645424642464630303033303641392F315450444E5A312F434E3732323030334135303147372F315450444E5A31533134544E534146333532383233"; // Number 1
                //return "42464542464246463030303330364333494E56414C4944533442323434323235303032364237333830433130373635"; //Tsakris
                //return "42464542464246463030303330364333533453333933343335303032364237333831304234443236"; // Yiayiades
                //return "42464542464246463030303330364333533457303137323435303032364237333831313742313734"; // Number one server
                //return "42464542464246463030304130363533504A4A474B30474359455934493634434531313132503652414345345F324530305F314131375F453537332E"; // Serres Kaliteros
                //return "42464542464246463030303130363741435A43313032434E5256435A43313032434E525639564D5734445344";// Meridian Menu editor Number 1
                //return "4246454246424646303030343036453359414E595559414E59554C414D4C4343433231323430343031"; // doplhins
                //return "42464542464246463030303330364333435A4335313235394E53435A4335313235394E5335303032364237333831424345434630"; //mio gusto
                //return "42464542464246463030303330364333435A43353135314A5353435A43353135314A535335303032364237333831313741393735";// colosseo
                return "424645424642464630303039303645392F364B4251534D322F434E50453130303739523043484F2F364B4251534D3235303032364237363836354641333042232"; // akonidis
            }
            if (ProductGuid == new Guid("{d32aa321-93ec-4d01-80b3-eb596a26c947}"))
            {
                return "424645424642464630303039303645415047554A4530464D564339424B504D584C393237345A4D44453832335F384641365F424635335F303030315F303031425F343434415F343432325F343145322E"; // info@kteonet.gr
            }
            return "30303030303030303030303030303030303835362D383333312D333038312D323539332D303234392D333830302D3739303835362D383333312D333038312D323539332D303234392D333830302D3739"; // efood server
#endif
            //return "42464542464246463030303130364535434E463934323143365A434E463934323143365A35564A3141424144";
            //return "424645424642464630303033303643332E435748484A33322E434E3730313633343951303044512E435748484A3332573459304C434145";
            return GetComputerSid().ToString().Replace("-", "");
        }

        public static string GetComputerSid()
        {
            if (!string.IsNullOrWhiteSpace(DeviceID))
                return DeviceID;

            string deviceID = null;
            string hId = null;
            ManagementObjectCollection mbsList = null;
            ManagementObjectSearcher mbs = null;
            try
            {
                mbs = new ManagementObjectSearcher("Select * From Win32_processor");
                mbsList = mbs.Get();
                foreach (ManagementBaseObject o in mbsList)
                {
                    ManagementObject mo = (ManagementObject)o;

                    hId = BitConverter.ToString(Encoding.UTF8.GetBytes(mo["ProcessorID"].ToString().Trim()));
                    deviceID += hId;
                    //deviceID += "Win32_processor " + hId;
                    Console.WriteLine(hId);
                }
            }
            catch (Exception error)
            {
            }
            try
            {
                mbs = new ManagementObjectSearcher("Select * From Win32_BaseBoard");
                mbsList = mbs.Get();
                foreach (ManagementBaseObject o in mbsList)
                {
                    ManagementObject mo = (ManagementObject)o;

                    hId = BitConverter.ToString(Encoding.UTF8.GetBytes(mo["SerialNumber"].ToString().Trim()));
                    deviceID += hId;
                    //deviceID += "Win32_BaseBoard " + hId;
                    Console.WriteLine(hId);
                }
            }
            catch (Exception error)
            {
            }
            try
            {
                mbs = new ManagementObjectSearcher("Select * From Win32_BIOS");
                mbsList = mbs.Get();
                foreach (ManagementBaseObject o in mbsList)
                {
                    ManagementObject mo = (ManagementObject)o;
                    hId = BitConverter.ToString(Encoding.UTF8.GetBytes(mo["SerialNumber"].ToString().Trim()));
                    //deviceID += "Win32_BIOS " + hId;
                    deviceID += hId;
                    Console.WriteLine(hId);
                }
            }
            catch (Exception error)
            {
            }
            //Win32_DiskDrive::SerialNumber
            try
            {
                string osDiskSerialNumber = GetHardSerial();
                //deviceID += "Win32_DiskDrive " + osDiskSerialNumber;
                deviceID += osDiskSerialNumber;
            }
            catch (Exception error)
            {
            }
            deviceID = deviceID.Replace("-", "");
            DeviceID = deviceID;
            //MessageBox.Show("DeviceID = " + deviceID);
            return deviceID;
        }

        static string DeviceID;

        public static string GetHardSerial()
        {
            ManagementObjectSearcher Finder = new ManagementObjectSearcher("Select * from Win32_OperatingSystem");
            string Name = "";
            string SerialNumber = "";
            foreach (ManagementObject OS in Finder.Get()) Name = OS["Name"].ToString();

            //Name = "Microsoft Windows XP Professional|C:\WINDOWS|\Device\Harddisk0\Partition1"

            int ind = Name.IndexOf("Harddisk") + 8;
            int HardIndex = Convert.ToInt16(Name.Substring(ind, 1));
            Finder = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive WHERE Index=" + HardIndex);
            foreach (ManagementObject HardDisks in Finder.Get())
                foreach (ManagementObject HardDisk in HardDisks.GetRelated("Win32_PhysicalMedia"))
                    SerialNumber = BitConverter.ToString(Encoding.UTF8.GetBytes(HardDisk["SerialNumber"].ToString().Trim()));

            return SerialNumber;
        }

        //public static SecurityIdentifier GetComputerSid()
        //{
        //    // if (Windows.Foundation.Metadata.ApiInformation.IsTypePresent("Windows.System.Profile.HardwareIdentification"))

        //    var token = Windows.System.Profile.HardwareIdentification.GetPackageSpecificToken(null);
        //    //var hardwareId = token.Id;

        //    //Windows.Storage.Streams.DataReader dataReader = new Windows.Storage.Streams.DataReader(null);
        //    //Windows.Storage.Streams.DataReader.FromBuffer(hardwareId);
        //    ////System.IO.StreamReader.
        //    //    var dataReader = Windows.Storage.Streams.DataReader.FromBuffer(hardwareId);

        //    //    byte[] bytes = new byte[hardwareId.Length];
        //    //    dataReader.ReadBytes(bytes);

        //    //    return BitConverter.ToString(bytes).Replace("-", "");

        //  //  string fff = UniqueMachineId();

        //    return new SecurityIdentifier((byte[])new DirectoryEntry(string.Format("WinNT://{0},Computer", Environment.MachineName)).Children.Cast<DirectoryEntry>().First().InvokeGet("objectSID"), 0).AccountDomainSid;
        //}

        static string UniqueMachineId()
        {
            StringBuilder builder = new StringBuilder();

            String query = "SELECT * FROM Win32_BIOS";
            ManagementObjectSearcher searcher = new ManagementObjectSearcher(query);
            //  This should only find one
            foreach (ManagementObject item in searcher.Get())
            {
                Object obj = item["Manufacturer"];
                builder.Append(Convert.ToString(obj));
                builder.Append(':');
                obj = item["SerialNumber"];
                builder.Append(Convert.ToString(obj));
            }

            return builder.ToString();
        }


        public string GetLockCode()
        {
            string productSerialNumber = GetDeviceID();// OpenNETCF.WindowsCE.DeviceManagement.GetDeviceGuid();
            byte[] SerNumAsByte = System.Text.Encoding.ASCII.GetBytes(productSerialNumber);
            byte[] LockIDAsByte = System.Text.Encoding.ASCII.GetBytes(LockID);

            SerNumAsByte[1] = LockIDAsByte[1];
            SerNumAsByte[6] = LockIDAsByte[8];
            SerNumAsByte[12] = LockIDAsByte[17];
            SerNumAsByte[18] = LockIDAsByte[29];

            ulong KeyNum = CRCTool.crctablefast(SerNumAsByte);
            productSerialNumber = KeyNum.ToString();
            while (productSerialNumber.Length < 10)
                productSerialNumber = "0" + productSerialNumber;


            int length = productSerialNumber.Length;
            int Num = 0;
            string StrNum = LockID;
            while (length > 1)
            {
                Num = 0;
                for (int i = 0; i != length; i++)
                {
                    try
                    {
                        if (StrNum.Substring(i, 1) != "{" &&
                            StrNum.Substring(i, 1) != "}" &&
                            StrNum.Substring(i, 1) != "-")
                        {
                            Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
                        }
                    }
                    catch (System.Exception Error)
                    {

                    }
                }
                StrNum = Num.ToString();
                length = StrNum.Length;
            }

            if (Num > productSerialNumber.Length - 1)
                Num = Num - productSerialNumber.Length;
            BuildLockKey(ref productSerialNumber, Num, OldLock);
            return productSerialNumber;

        }


        //public string GetLockCode()
        //{

        //    //string ProductSerialNumber="2E05F0DF-2749-4727-B92F-B09D5A069468";
        //    string ProductSerialNumber=OpenNETCF.WindowsCE.DeviceManagement.GetDeviceID();
        //    //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);



        //    byte[] SerNumAsByte=System.Text.Encoding.ASCII.GetBytes(ProductSerialNumber);
        //    byte[] LockIDAsByte=System.Text.Encoding.ASCII.GetBytes(LockID);

        //    SerNumAsByte[1]=LockIDAsByte[1];
        //    SerNumAsByte[6]=LockIDAsByte[8];
        //    SerNumAsByte[12]=LockIDAsByte[17];
        //    SerNumAsByte[18]=LockIDAsByte[29];

        //    ulong KeyNum=CRCTool.crctablefast(SerNumAsByte);
        //    //ulong KeyNum=CRCTool.crctablefast(System.Text.Encoding.ASCII.GetBytes(OpenNETCF.WinAPI.Core.GetDeviceID()));
        //    ProductSerialNumber=KeyNum.ToString();
        //    while(ProductSerialNumber.Length<10)
        //        ProductSerialNumber="0"+ProductSerialNumber;


        //    int length=ProductSerialNumber.Length;
        //    int Num=0;
        //    string StrNum=LockID;
        //    while(length>1)
        //    {
        //        Num=0;
        //        for(int i=0;i!=length;i++)
        //        {
        //            try
        //            {
        //                Num+=System.Convert.ToInt32(StrNum.Substring(i,1),16);
        //            }
        //            catch(System.Exception Error)
        //            {

        //            }
        //        }

        //        StrNum=Num.ToString();

        //        //TempProdNum=StrNum;
        //        length=StrNum.Length;
        //    }

        //    if(Num>ProductSerialNumber.Length-1)
        //        Num=Num-ProductSerialNumber.Length;


        //    //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);

        //    BuildLockKey(ref ProductSerialNumber,Num,OldLock);
        //    //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);



        //    return ProductSerialNumber;

        //}


        string _VersionID;
        public string VersionID
        {
            get
            {
                return _VersionID;
            }
            set
            {
                _VersionID = value;
            }
        }

        string _LockID;
        public string LockID
        {
            get
            {
                return _LockID;
            }
            set
            {
                _LockID = value;
            }
        }

        public static void GetServerConnectionData()
        {
            try
            {
                ServicePointManager.ServerCertificateValidationCallback += ValidateRemoteCertificate;
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2

                string xml;

                try
                {
                    HttpClient client = new HttpClient();

                    xml = client.GetStringAsync("https://www.arion.gr/arionapps/AppRegistrationServer.xml").Result;
                }
                catch
                {
                    HttpClient client = new HttpClient();

                    xml = client.GetStringAsync("https://asfameazure.blob.core.windows.net/applications/arionapps/AppRegistrationServer.xml").Result;
                }

                if (string.IsNullOrWhiteSpace(xml))
                    return;

                int firstTag = xml.IndexOf('<');
                if (firstTag >= 0)
                    xml = xml.Substring(firstTag);

                XDocument document = XDocument.Parse(CorrectXml(xml));

                XElement mobileRegistration = document.Root?.Element("MobileRegistration");

                if (mobileRegistration == null)
                    return;

                _ServerURL = mobileRegistration.Attribute("ServiceUrl")?.Value;

                _RegistraitionPage =
                    mobileRegistration.Attribute("RegistraitionPage")?.Value;

                _MeridianMenuServerURL =
                    mobileRegistration.Attribute("MeridianMenusManager")?.Value;

                MeridianDevicesServerUrl =
                    mobileRegistration.Attribute("MeridianDevicesServer")?.Value;

                ArionApplicationServerUrl =
                    mobileRegistration.Attribute("ArionApplicationServer")?.Value;

#if DEBUG
                _MeridianMenuServerURL = "http://localhost/DevicesServer/MeridianMenus.svc";

                //ArionApplicationServerUrl =                //    "http://localhost:5000/api/";

                //MeridianDevicesServerUrl =                //    "http://localhost/DevicesServer/MeridianMessageServer.svc";
#endif
            }
            catch (Exception ex)
            {
                // Log if desired
                // MessageBox.Show(ex.Message);
            }
        }

        //        public static void GetServerConnectionData()
        //        {

        //            try
        //            {
        //                //MessageBox.Show("Mpika");
        //                WebResponse myResponse = null;
        //                string meridianMenuServiceUrl = null;
        //                ServicePointManager.ServerCertificateValidationCallback += ValidateRemoteCertificate;
        //                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; //TLS 1.2

        //                try
        //                {
        //                    System.Uri targetUri = new System.Uri("https://www.arion.gr/arionapps/AppRegistrationServer.xml");
        //                    //HttpWebRequest request = (HttpWebRequest)HttpWebRequest.Create(targetUri);
        //                    //try
        //                    //{
        //                    //    myResponse = request.GetResponse();
        //                    //}
        //                    //catch (Exception dddsf)
        //                    //{

        //                    //    throw;
        //                    //}
        //                    HttpClient client = new HttpClient();

        //                    try
        //                    {
        //                        var responseTask = client.GetAsync(targetUri);
        //                        responseTask.Wait();
        //                        var response = responseTask.Result;
        //                        response.EnsureSuccessStatusCode();

        //                        var streamTask = response.Content.ReadAsStreamAsync();
        //                        streamTask.Wait();

        //                        // using var stream = await response.Content.ReadAsStreamAsync();
        //                        // The stream is not used in the original code, so we do not need to assign it.
        //                    }
        //                    finally
        //                    {
        //                        client.Dispose();
        //                    }

        //                }
        //                catch (Exception error)
        //                {
        //                    System.Uri targetUri = new System.Uri("https://asfameazure.blob.core.windows.net/applications/arionapps/AppRegistrationServer.xml");
        //                    HttpWebRequest request = (HttpWebRequest)HttpWebRequest.Create(targetUri);

        //                    myResponse = request.GetResponse();

        //                }
        //                try
        //                {


        //                    using (StreamReader httpwebStreamReader = new StreamReader(myResponse.GetResponseStream(), System.Text.Encoding.GetEncoding("utf-8")))
        //                    {

        //                        Char[] read = new Char[20];

        //                        string xml = null;
        //                        // Read 256 charcters at a time.     
        //                        int count = httpwebStreamReader.Read(read, 0, 20);

        //                        while (count > 0)
        //                        {
        //                            // Dump the 256 characters on a string and display the string onto the console.
        //                            xml += new String(read, 0, count);
        //                            count = httpwebStreamReader.Read(read, 0, 20);
        //                        }

        //                        xml = xml.Substring(xml.IndexOf("<"), xml.Length - xml.IndexOf("<"));
        //                        XDocument document = XDocument.Parse(CorrectXml(xml));

        //                        _ServerURL = document.Root.Element("MobileRegistration").Attribute("ServiceUrl").Value;
        //                        _RegistraitionPage = document.Root.Element("MobileRegistration").Attribute("RegistraitionPage").Value;
        //                        try
        //                        {
        //                            _MeridianMenuServerURL = document.Root.Element("MobileRegistration").Attribute("MeridianMenusManager").Value;
        //                        }
        //                        catch (Exception error)
        //                        {
        //                        }

        //                        try
        //                        {

        //                            MeridianDevicesServerUrl = document.Root.Element("MobileRegistration").Attribute("MeridianDevicesServer").Value;
        //                        }
        //                        catch (Exception error)
        //                        {

        //                        }

        //                        ArionApplicationServerUrl = document.Root.Element("MobileRegistration").Attribute("ArionApplicationServer")?.Value;

        //                        //MessageBox.Show("Mpika 2");
        //                        //_MeridianMenuServerURL = "http://10.0.0.26/DevicesServer/MeridianMenus.svc";

        //#if _DEBUG
        //                        //_ServerURL = @"http://10.0.0.10/ArionApplicationsStore/";
        //                        //_ServerURL = @"http://localhost/ArionApplicationsStore/";
        //                        //_RegistraitionPage = @"http://10.0.0.10/ArionApplicationsStore/MobileAppRegistrationPage.aspx";
        //                        //_RegistraitionPage = @"http://localhost/ArionApplicationsStore/MobileAppRegistrationPage.aspx";

        //                        _MeridianMenuServerURL = "http://localhost/DevicesServer/MeridianMenus.svc";

        //                        //ArionApplicationServerUrl = "http://localhost:5000/api/";
        //                        //MeridianDevicesServerUrl = @"http://localhost/DevicesServer/MeridianMessageServer.svc";

        //                        //_MeridianMenuServerURL = "http://10.0.0.26/DevicesServer/MeridianMenus.svc";
        //#endif
        //                        //_ServerURL = @"http://10.0.0.26/ArionApplicationsStore/";
        //                        //_RegistraitionPage = @"http://10.0.0.26/ArionApplicationsStore/MobileAppRegistrationPage.aspx";
        //                        //_MeridianMenuServerURL = "http://10.0.0.26/DevicesServer/MeridianMenus.svc";
        //                        //MessageBox.Show(_ServerURL);

        //                    }
        //                }
        //                catch (Exception error)
        //                {
        //                    //MessageBox.Show("Error " + error.Message);
        //                }



        //                //create asynchronous tast and declare callback to get data stream
        //                //request.BeginGetResponse(new AsyncCallback(ReadServerConnectionDataWebRequestCallback), request);
        //            }
        //            catch (System.Exception error)
        //            {

        //            }

        //        }


        /// <summary>
        /// Certificate validation callback.
        /// </summary>
        private static bool ValidateRemoteCertificate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors error)
        {
            // If the certificate is a valid, signed certificate, return true.
            if (error == System.Net.Security.SslPolicyErrors.None)
            {
                return true;
            }

            Console.WriteLine("X509Certificate [{0}] Policy Error: '{1}'",
                cert.Subject,
                error.ToString());

            return false;
        }

        public static string CorrectXml(string xml)
        {
            if (xml == null)
                return xml;

            int pos = xml.IndexOf("&");

            while (pos != -1)
            {
                bool skipconvert = false;
                for (int i = 0; i < 10; i++)
                {
                    if (pos + i < xml.Length && xml[pos + i] == ';')
                        skipconvert = true;
                }
                if (!skipconvert)
                {
                    xml = xml.Remove(pos, 1);
                    xml = xml.Insert(pos, "&amp;");

                }
                pos = xml.IndexOf("&", pos + 1);
            }
            return xml;
        }

        public static string GetUnlockKey(string lockID, string ProductSerialNumber, bool OldLock)
        {

            byte[] LockIDAsByte = System.Text.Encoding.ASCII.GetBytes(lockID);


            int length = ProductSerialNumber.Length;
            int Num = 0;
            string StrNum = lockID;
            while (length > 1)
            {
                Num = 0;
                for (int i = 0; i != length; i++)
                {
                    try
                    {
                        Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
                    }
                    catch (System.Exception Error)
                    {

                    }
                }

                StrNum = Num.ToString();

                //TempProdNum=StrNum;
                length = StrNum.Length;
            }
            if (Num > ProductSerialNumber.Length - 1)
                Num = Num - ProductSerialNumber.Length;
            BuildLockKey(ref ProductSerialNumber, Num, OldLock);
            return ProductSerialNumber;
        }

        static void BuildLockKey(ref string lockKey, int StartPos, bool OldLock)
        {
            byte[] TempStr = System.Text.Encoding.ASCII.GetBytes(lockKey);
            int StrLength = TempStr.Length;
            for (short i = 0; i != StrLength; i++)
            {
                int pos = StartPos + i;
                byte ExchChar;
                int ExchPos1, ExchPos2;

                ExchPos1 = pos;
                ExchPos2 = ExchPos1 + 2;
                if (ExchPos2 > StrLength - 1)
                    ExchPos2 = ExchPos2 - StrLength;
                if (ExchPos1 > StrLength - 1)
                    ExchPos1 = ExchPos1 - StrLength;

                if (ExchPos2 > StrLength - 1)
                    ExchPos2 = ExchPos2 - StrLength;
                if (ExchPos1 > StrLength - 1)
                    ExchPos1 = ExchPos1 - StrLength;

                ExchChar = TempStr[ExchPos1];
                TempStr[ExchPos1] = TempStr[ExchPos2];
                TempStr[ExchPos2] = ExchChar;
            }
            if (!OldLock)
            {
                for (int i = 0; i < 10; i++)
                {
                    int cByte = (((int)TempStr[i]) - 0x30);
                    cByte = cByte - (i + 1);
                    if (cByte < 0)
                        cByte = 10 + cByte;
                    TempStr[i] = (byte)(cByte + 0x30);
                }
            }

            lockKey = System.Text.Encoding.ASCII.GetString(TempStr, 0, TempStr.Length);

        }



        static AppPolicyInfoService.IAppPolicyInfo _AppPolicyInfoService;
        static internal AppPolicyInfoService.IAppPolicyInfo AppPolicyInfoService
        {
            get
            {
                if (_AppPolicyInfoService == null)
                {
                    BasicHttpBinding binding = new BasicHttpBinding();
                    binding.MaxReceivedMessageSize = 13107200;
                    binding.SendTimeout = TimeSpan.FromSeconds(120);
                    binding.ReceiveTimeout = TimeSpan.FromSeconds(120);

                    EndpointAddress endpointAddress = new EndpointAddress(ServerURL + "AppPolicyInfo.svc");
                    _AppPolicyInfoService = new AppPolicyInfoService.AppPolicyInfoClient(binding, endpointAddress);
                    ////string serverURL = ServerURL;
                    //////serverURL = "http://localhost/";
                    //CustomBinding customBinding = new CustomBinding();
                    //customBinding.SendTimeout = TimeSpan.FromSeconds(120);
                    //customBinding.ReceiveTimeout = TimeSpan.FromSeconds(120);

                    //customBinding.Elements.Add(new BinaryMessageEncodingBindingElement());

                    //BasicHttpBinding binding = new BasicHttpBinding();
                    //binding.MaxReceivedMessageSize = 13107200;

                    //EndpointAddress endpointAddress = new EndpointAddress(ServerURL + "AppPolicyInfo.svc");
                    //_AppPolicyInfoService = new AppPolicyInfoService.AppPolicyInfoClient(binding, endpointAddress);
                }
                return _AppPolicyInfoService;
            }
        }

        AppRegistrationService.IAppRegistration _AppRegistrationService;
        internal AppRegistrationService.IAppRegistration AppRegistrationService
        {
            get
            {
                if (_AppRegistrationService == null)
                {
                    //string serverURL = ServerURL;
                    //serverURL = "http://localhost/";
                    CustomBinding customBinding = new CustomBinding();
                    customBinding.SendTimeout = TimeSpan.FromSeconds(120);
                    customBinding.ReceiveTimeout = TimeSpan.FromSeconds(120);

                    customBinding.Elements.Add(new BinaryMessageEncodingBindingElement());

                    BasicHttpBinding binding = new BasicHttpBinding();
                    binding.MaxReceivedMessageSize = 13107200;

                    EndpointAddress endpointAddress = new EndpointAddress(ServerURL + "AppRegistration.svc");
                    _AppRegistrationService = new AppRegistrationService.AppRegistrationClient(binding, endpointAddress);
                }
                return _AppRegistrationService;
            }
        }



        internal static string _ServerURL;
        public static string ServerURL
        {
            get
            {

                // _ServerURL = "http://localhost/ArionAppStore/AppRegistration.svc";
                return _ServerURL;
            }
        }

        public static string ArionApplicationServerUrl { get; private set; }

        internal static string _MeridianMenuServerURL;
        public static string MeridianMenuServerURL
        {
            get
            {

                // _ServerURL = "http://localhost/ArionAppStore/AppRegistration.svc";
                return _MeridianMenuServerURL;
            }
        }

        internal static string _RegistraitionPage;
        public static string RegistraitionPage
        {
            get
            {
                return _RegistraitionPage;
            }
        }

        public static string MeridianDevicesServerUrl { get; private set; }

        public static Locker GetUnlockedLocker()
        {
            if (AppLockers.Count == 0)
                return null;

            foreach (var locker in AppLockers)
            {
                bool isLocked = locker.IsLocked();
                if (!isLocked)
                    return locker;
            }
            return null;

        }

        public static void LoadAppsLocks(Guid productGuid)
        {
            // return;
            try
            {
                ProductGuid = productGuid;
                AppPolicyInfoService.AppInfo[] apps = null;
                apps = AppPolicyInfoService.GetAppVersionsAsync(productGuid).GetAwaiter().GetResult();
                AppLockers = (from appInfo in apps
                              select new Locker("ArionSoftware", appInfo.AppGuid, appInfo.AppID, appInfo.AppName, appInfo.Rent, appInfo.NativeLocks)).ToList();

                XDocument document = XDocument.Parse("<Main/>");
                document.Root.SetAttributeValue("ApplicationName", AppRegistry.ApplicationName);
                document.Root.SetAttributeValue("ProductGuid", productGuid.ToString());
                foreach (var appLock in AppLockers)
                {
                    var applicationLockElement = XElement.Parse("<ApplicationLock/>");
                    applicationLockElement.SetAttributeValue("VersionID", appLock.VersionID);
                    applicationLockElement.SetAttributeValue("AppID", appLock.AppID);
                    applicationLockElement.SetAttributeValue("ApplicationName", appLock.ApplicationName);
                    applicationLockElement.SetAttributeValue("IsRent", appLock.IsRent);


                    var nativeLocksElement = XElement.Parse("<NativeLocks/>");

                    foreach (var nativeLock in appLock.NativeLocks)
                    {
                        var nativeLockElement = XElement.Parse("<NativeLock/>");
                        nativeLockElement.SetAttributeValue("LockID", nativeLock.LockID);
                        nativeLockElement.SetAttributeValue("LockName", nativeLock.LockName);
                        nativeLocksElement.Add(nativeLockElement);
                    }
                    applicationLockElement.Add(nativeLocksElement);
                    document.Root.Add(applicationLockElement);
                }

                string appsFolder = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                appsFolder += "\\arionsoftware\\" + CommerceSuite.AppRegistry.ApplicationName;
                if (!System.IO.Directory.Exists(appsFolder))
                    System.IO.Directory.CreateDirectory(appsFolder);

                string path = appsFolder + string.Format("\\{0}.applocks.xml", CommerceSuite.AppRegistry.ApplicationName);
                document.Save(path);

                string versionID = GetCurrentLock(productGuid.ToString());
                foreach (Locker locker in AppLockers)
                {
                    if (locker.VersionID == versionID)
                    {
                        CurrentAppLocker = locker;
                        break;
                    }
                }
                if (CurrentAppLocker == null)
                    CurrentAppLocker = AppLockers[0];
            }
            catch (System.Exception error)
            {
                try
                {
                    string appsFolder = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    appsFolder += "\\arionsoftware\\" + CommerceSuite.AppRegistry.ApplicationName;

                    string path = appsFolder + string.Format("\\{0}.applocks.xml", CommerceSuite.AppRegistry.ApplicationName);
                    if (System.IO.File.Exists(path))
                    {
                        XDocument document = XDocument.Load(path);

                        AppLockers = (from appLockElement in document.Root.Elements()
                                      select new Locker("ArionSoftware", appLockElement.Attribute("VersionID").Value,
                                                         appLockElement.Attribute("AppID").Value,
                                                         appLockElement.Attribute("ApplicationName").Value,
                                                         bool.Parse(appLockElement.Attribute("IsRent").Value),
                                                         (from nativeLockElement in appLockElement.Element("NativeLocks").Elements()
                                                          select new AppPolicyInfoService.NativeLock() { LockID = nativeLockElement.Attribute("LockID").Value, LockName = nativeLockElement.Attribute("LockName").Value }).ToArray())).ToList();

                        string versionID = GetCurrentLock(productGuid.ToString());
                        foreach (Locker locker in AppLockers)
                        {
                            if (locker.VersionID == versionID)
                            {
                                CurrentAppLocker = locker;
                                break;
                            }
                        }


                    }
                }
                catch (Exception inError)
                {


                }


            }
        }



        static readonly string PasswordHash = "P@@Sw0rd";
        static readonly string SaltKey = "S@LT&KEY";
        static readonly string VIKey = "@1B2c3D4e5F6g7H8";

        public static string Encrypt(string plainText)
        {
            byte[] plainTextBytes = Encoding.UTF8.GetBytes(plainText);

            byte[] keyBytes = new Rfc2898DeriveBytes(PasswordHash, Encoding.ASCII.GetBytes(SaltKey)).GetBytes(256 / 8);
            var symmetricKey = new RijndaelManaged() { Mode = CipherMode.CBC, Padding = PaddingMode.Zeros };
            var encryptor = symmetricKey.CreateEncryptor(keyBytes, Encoding.ASCII.GetBytes(VIKey));

            byte[] cipherTextBytes;

            using (var memoryStream = new MemoryStream())
            {
                using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                {
                    cryptoStream.Write(plainTextBytes, 0, plainTextBytes.Length);
                    cryptoStream.FlushFinalBlock();
                    cipherTextBytes = memoryStream.ToArray();
                    cryptoStream.Close();
                }
                memoryStream.Close();
            }
            return Convert.ToBase64String(cipherTextBytes);
        }


        public static string Decrypt(string encryptedText)
        {
            byte[] cipherTextBytes = Convert.FromBase64String(encryptedText);
            byte[] keyBytes = new Rfc2898DeriveBytes(PasswordHash, Encoding.ASCII.GetBytes(SaltKey)).GetBytes(256 / 8);
            var symmetricKey = new RijndaelManaged() { Mode = CipherMode.CBC, Padding = PaddingMode.None };

            var decryptor = symmetricKey.CreateDecryptor(keyBytes, Encoding.ASCII.GetBytes(VIKey));
            var memoryStream = new MemoryStream(cipherTextBytes);
            var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read);
            byte[] plainTextBytes = new byte[cipherTextBytes.Length];

            int decryptedByteCount = cryptoStream.Read(plainTextBytes, 0, plainTextBytes.Length);
            memoryStream.Close();
            cryptoStream.Close();
            return Encoding.UTF8.GetString(plainTextBytes, 0, decryptedByteCount).TrimEnd("\0".ToCharArray());
        }



    }

    //public class Locker: ILocker
    //{

    //    public string UnLockKey = " ";
    //    string Company;
    //    string ProductID;
    //    string Version;
    //    DriveListEx m_list;

    //    public Locker(string lockID)
    //    {
    //        LockID = lockID;
    //    }
    //    public Locker(string company, string productID,string version )
    //    {



    //        Company = company;
    //        ProductID = productID;
    //        Version = version;
    //        //LockID = lockID;


    //        Microsoft.Win32.RegistryKey regKey = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"SOFTWARE\" + company + @"\" + productID + @"\" + version);
    //        if (regKey == null)
    //            regKey = Microsoft.Win32.Registry.ClassesRoot.CreateSubKey(@"SOFTWARE\" + Company + @"\" + ProductID + @"\" + Version);
    //        if (regKey != null)
    //        {
    //            try
    //            {
    //                UnLockKey = regKey.GetValue("Key") as string;
    //                //string tmpUnLockKey = PDARestaurantServer.UnlockKey;
    //                ////if (tmpUnLockKey == null || tmpUnLockKey.Trim().Length == 0)
    //                ////    PDARestaurantServer.UnlockKey = UnLockKey;

    //            }
    //            catch (System.Exception error)
    //            {

    //            }
    //            regKey.Close();
    //        }
    //       // UnLockKey = PDARestaurantServer.UnlockKey;
    //        if (UnLockKey == null)
    //            UnLockKey = "";

    //        //regKey.SetKeyValue("Key",unLockKey);
    //        //	regKey.Close();

    //    }
    //    public bool UnLock(string unLockKey)
    //    {


    //        try
    //        {
    //            Microsoft.Win32.RegistryKey regKey = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"SOFTWARE\" + Company + @"\" + ProductID + @"\" + Version, true);
    //            if (regKey == null)
    //                regKey = Microsoft.Win32.Registry.ClassesRoot.CreateSubKey(@"SOFTWARE\" + Company + @"\" + ProductID + @"\" + Version);
    //            UnLockKey = unLockKey;
    //            regKey.SetValue("Key", unLockKey);
    //            regKey.Close();


    //            unLockKey = unLockKey.Replace("-", "");


    //            SoftwareLocker.Locker.RetrieveSerialKey(ref unLockKey);
    //            SoftwareLocker.Locker.RetrieveSerialKey(ref unLockKey);
    //            SoftwareLocker.Locker.RetrieveSerialKey(ref unLockKey);
    //            unLockKey = unLockKey.ToLower();


    //            string productSerialNumber = unLockKey.Substring(0, 4);
    //            string CPUID = unLockKey.Substring(4, 4);
    //            string MotherBoardID = unLockKey.Substring(8, 4);
    //            List<string> diskIDS = new List<string>();
    //            int pos = 12;
    //            while (pos < unLockKey.Length)
    //            {
    //                diskIDS.Add(unLockKey.Substring(pos, 4));
    //                pos += 4;
    //            }


    //            string serialNumber = GetDeviceID().ToLower(); ;
    //            string orgProductSerialNumber = serialNumber.Substring(0, 4);
    //            string orgCPUID = serialNumber.Substring(4, 4);
    //            string orgMotherBoardID = serialNumber.Substring(8, 4);
    //            List<string> orgDiskIDS = new List<string>();
    //            pos = 12;
    //            while (pos < serialNumber.Length)
    //            {
    //                orgDiskIDS.Add(serialNumber.Substring(pos, 4));
    //                pos += 4;
    //            }


    //            int passNum = 0;
    //            if (orgProductSerialNumber != productSerialNumber)
    //                return false;

    //            if (orgCPUID == CPUID)
    //                passNum++;

    //            if (orgMotherBoardID == MotherBoardID)
    //                passNum++;

    //            foreach (string diskId in diskIDS)
    //            {
    //                if (orgDiskIDS.Contains(diskId))
    //                    passNum++;

    //            }

    //            if (passNum > 1)
    //                return true;
    //            else
    //                return false;


    //            int tt = 0;











    //            string ProductSerialNumber = GetLockCode();
    //            int length = ProductSerialNumber.Length;
    //            int Num = 0;
    //            string StrNum = LockID;
    //            while (length > 1)
    //            {
    //                Num = 0;
    //                for (int i = 0; i != length; i++)
    //                {
    //                    try
    //                    {
    //                        Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
    //                    }
    //                    catch (System.Exception Error)
    //                    {

    //                    }
    //                }

    //                StrNum = Num.ToString();

    //                //TempProdNum=StrNum;
    //                length = StrNum.Length;
    //            }
    //            if (Num > ProductSerialNumber.Length - 1)
    //                Num = Num - ProductSerialNumber.Length;
    //            BuildLockKey(ref ProductSerialNumber, OldLock);
    //            if (ProductSerialNumber.Trim().ToLower() == unLockKey.Trim().ToLower())
    //                return true;
    //        }
    //        catch (System.Exception error)
    //        {
    //        }
    //        return false;
    //    }

    //    public static bool IsLock(string serial, string unlockKey)
    //    {
    //        if(string.IsNullOrEmpty(serial.Trim()))
    //            return true;

    //        unlockKey = unlockKey.Replace("-", "");
    //        serial = serial.Replace("-", "");
    //        BuildLockKey(ref serial, false);
    //        return serial.ToLower() != unlockKey.ToLower();
    //    }
    //    public bool IsLocked()
    //    {
    //        return !UnLock(UnLockKey);
    //    }


    //    public bool OldLock = false;


    //    //private static Int32 METHOD_BUFFERED = 0;
    //    //private static Int32 FILE_ANY_ACCESS = 0;
    //    //private static Int32 FILE_DEVICE_HAL = 0x00000101;

    //    //private const Int32 ERROR_NOT_SUPPORTED = 0x32;
    //    //private const Int32 ERROR_INSUFFICIENT_BUFFER = 0x7A;


    //    //private static Int32 IOCTL_HAL_GET_DEVICEID = ((FILE_DEVICE_HAL) << 16) | ((FILE_ANY_ACCESS) << 14) | ((13) << 2) | (METHOD_BUFFERED);


    //    //[DllImport("coredll.dll", SetLastError = true)]
    //    //private static extern bool KernelIoControl(Int32 dwIoControlCode, IntPtr lpInBuf, Int32 nInBufSize, byte[] lpOutBuf, Int32 nOutBufSize, ref Int32 lpBytesReturned);


    //    static string CPUID = "";
    //    static string MotherBoardID = "";
    //    static List<string> diskIDS = new List<string>();
    //    CRCTool CRCTool = new CRCTool();

    //    public static SecurityIdentifier GetComputerSid()
    //    {
    //        return new SecurityIdentifier((byte[])new DirectoryEntry(string.Format("WinNT://{0},Computer", Environment.MachineName)).Children.Cast<DirectoryEntry>().First().InvokeGet("objectSID"), 0).AccountDomainSid;
    //    }

    //    public  string GetDeviceID()
    //    {


    //        return GetComputerSid().ToString();
    //        CRCTool.Init(CRCTool.CRCCode.CRC16);


    //        string productSerialNumber = CRCTool.crctablefast(System.Text.Encoding.Unicode.GetBytes(ProductID + Version)).ToString("X4");

    //        if (diskIDS.Count == 0)
    //        {
    //            DriveListEx m_list = new DriveListEx();
    //            m_list.Load();

    //            foreach (DriveInfoEx driveInfo in m_list)
    //                diskIDS.Add(CRCTool.crctablefast(System.Text.Encoding.Unicode.GetBytes(driveInfo.SerialNumber)).ToString("X4"));
    //        }
    //        ManagementObjectSearcher searcher =null;
    //        if (string.IsNullOrEmpty(CPUID))
    //        {
    //            searcher = new ManagementObjectSearcher("select * from Win32_Processor");
    //            foreach (ManagementObject share in searcher.Get())
    //            {
    //                CPUID = CRCTool.crctablefast(System.Text.Encoding.Unicode.GetBytes(share["Caption"].ToString())).ToString("X4");
    //                //System.Windows.Forms.MessageBox.Show(DeviceID);
    //                break;
    //            }
    //        }
    //        if (string.IsNullOrEmpty(MotherBoardID))
    //        {

    //            searcher = new ManagementObjectSearcher("select * from Win32_MotherboardDevice");
    //            foreach (ManagementObject share in searcher.Get())
    //            {

    //                string caption = share["Caption"].ToString();
    //                if (caption.IndexOf("Motherboard") != -1)
    //                {
    //                    MotherBoardID = CRCTool.crctablefast(System.Text.Encoding.Unicode.GetBytes(share["PNPDeviceID"].ToString())).ToString("X4");


    //                    //System.Windows.Forms.MessageBox.Show(DeviceID);
    //                    break;
    //                }
    //            }
    //        }
    //        productSerialNumber+=CPUID+MotherBoardID;
    //        foreach (string diskID in diskIDS)
    //            productSerialNumber += diskID;

    //        return productSerialNumber;
    //    }

    //    public string GetLockCode()
    //    {

    //        //string ProductSerialNumber="2E05F0DF-2749-4727-B92F-B09D5A069468";


    //        string ProductSerialNumber = GetDeviceID();// OpenNETCF.WindowsCE.DeviceManagement.GetDeviceGuid();
    //        //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);


    //        //return ProductSerialNumber;
    //        //byte[] SerNumAsByte = System.Text.Encoding.ASCII.GetBytes(ProductSerialNumber);
    //        //byte[] LockIDAsByte = System.Text.Encoding.ASCII.GetBytes(LockID);

    //        //SerNumAsByte[1] = LockIDAsByte[1];
    //        //SerNumAsByte[6] = LockIDAsByte[8];
    //        //SerNumAsByte[12] = LockIDAsByte[17];
    //        //SerNumAsByte[18] = LockIDAsByte[29];

    //        //ulong KeyNum = CRCTool.crctablefast(SerNumAsByte);
    //        //ulong KeyNum=CRCTool.crctablefast(System.Text.Encoding.ASCII.GetBytes(OpenNETCF.WinAPI.Core.GetDeviceID()));
    //        //ProductSerialNumber = KeyNum.ToString();
    //        //while (ProductSerialNumber.Length < 10)
    //        //    ProductSerialNumber = "0" + ProductSerialNumber;


    //        //int length = ProductSerialNumber.Length;
    //        //int Num = 0;
    //        //string StrNum = LockID;
    //        //while (length > 1)
    //        //{
    //        //    Num = 0;
    //        //    for (int i = 0; i != length; i++)
    //        //    {
    //        //        try
    //        //        {
    //        //            Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
    //        //        }
    //        //        catch (System.Exception Error)
    //        //        {

    //        //        }
    //        //    }

    //        //    StrNum = Num.ToString();

    //        //    //TempProdNum=StrNum;
    //        //    length = StrNum.Length;
    //        //}

    //        //if (Num > ProductSerialNumber.Length - 1)
    //        //    Num = Num - ProductSerialNumber.Length;

    //        int Num = 4;
    //        //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);

    //        BuildLockKey(ref ProductSerialNumber, OldLock);
    //        //System.Windows.Forms.MessageBox.Show(ProductSerialNumber);



    //        int pos=0;
    //        pos += 4;

    //        while (pos < ProductSerialNumber.Length)
    //        {
    //            ProductSerialNumber=ProductSerialNumber.Insert(pos, "-");
    //            pos += 5;
    //        }



    //        return ProductSerialNumber;

    //    }

    //    string _LockID;
    //    public string LockID
    //    {
    //        get
    //        {
    //            return _LockID;
    //        }
    //        set
    //        {
    //            _LockID = value;
    //        }
    //    }

    //    public string GetUnlockKey(string ProductSerialNumber)
    //    {

    //        ProductSerialNumber = ProductSerialNumber.Replace("-", "");

    //        //byte[] LockIDAsByte = System.Text.Encoding.ASCII.GetBytes(lockID);


    //        //int length = ProductSerialNumber.Length;
    //        //int Num = 0;
    //        //string StrNum = lockID;
    //        //while (length > 1)
    //        //{
    //        //    Num = 0;
    //        //    for (int i = 0; i != length; i++)
    //        //    {
    //        //        try
    //        //        {
    //        //            Num += System.Convert.ToInt32(StrNum.Substring(i, 1), 16);
    //        //        }
    //        //        catch (System.Exception Error)
    //        //        {

    //        //        }
    //        //    }

    //        //    StrNum = Num.ToString();

    //        //    //TempProdNum=StrNum;
    //        //    length = StrNum.Length;
    //        //}
    //        //if (Num > ProductSerialNumber.Length - 1)
    //        //    Num = Num - ProductSerialNumber.Length;
    //       int  Num = 4;
    //        BuildLockKey(ref ProductSerialNumber,  true);
    //        BuildLockKey(ref ProductSerialNumber, true);

    //           int pos=0;
    //        pos += 4;

    //        while (pos < ProductSerialNumber.Length)
    //        {
    //            ProductSerialNumber=ProductSerialNumber.Insert(pos, "-");
    //            pos += 5;
    //        }
    //        return ProductSerialNumber;
    //    }

    //    static void BuildLockKey(ref string LockKey,  bool OldLock)
    //    {
    //        int StartPos = 4;
    //        byte[] TempStr = System.Text.Encoding.ASCII.GetBytes(LockKey);
    //        int StrLength = TempStr.Length;
    //        for (short i = 0; i != StrLength; i++)
    //        {
    //            int pos = StartPos + i;
    //            byte ExchChar;
    //            int ExchPos1, ExchPos2;

    //            ExchPos1 = pos;
    //            ExchPos2 = ExchPos1 + 1;
    //            if (ExchPos2 > StrLength - 1)
    //                ExchPos2 = ExchPos2 - StrLength;
    //            if (ExchPos1 > StrLength - 1)
    //                ExchPos1 = ExchPos1 - StrLength;

    //            ExchChar = TempStr[ExchPos1];
    //            TempStr[ExchPos1] = TempStr[ExchPos2];
    //            TempStr[ExchPos2] = ExchChar;
    //        }





    //        //for (int i = 0; i < 10; i++)
    //        //{
    //        //    int cByte = (((int)TempStr[i]) - 0x30);
    //        //    cByte = cByte - (i + 1);
    //        //    if (cByte < 0)
    //        //        cByte = 10 + cByte;
    //        //    TempStr[i] = (byte)(cByte + 0x30);
    //        //}

    //        LockKey = System.Text.Encoding.ASCII.GetString(TempStr, 0, TempStr.Length);

    //        string newLockKey = "";
    //        foreach (char ch in LockKey)
    //        {
    //            string tmp = "";
    //            tmp += ch;
    //            int num = int.Parse(tmp, System.Globalization.NumberStyles.HexNumber);
    //            num -= 5;
    //            if (num < 0)
    //                num += 16;
    //            newLockKey += num.ToString("X");
    //        }
    //        LockKey = newLockKey;




    //        int tt = 0;

    //        //for (short i = 0; i != StrLength; i++)
    //        //{
    //        //    int pos = StartPos - i - 1;
    //        //    byte ExchChar;
    //        //    int ExchPos1, ExchPos2;

    //        //    ExchPos1 = pos;
    //        //    ExchPos2 = ExchPos1 + 2;
    //        //    if (ExchPos2 <0)
    //        //        ExchPos2 = ExchPos2 + StrLength;
    //        //    if (ExchPos1 < 0)
    //        //        ExchPos1 = ExchPos1 + StrLength;

    //        //    ExchChar = TempStr[ExchPos2];
    //        //    TempStr[ExchPos2] = TempStr[ExchPos1];
    //        //    TempStr[ExchPos1] = ExchChar;
    //        //}







    //    }




    //   public static void RetrieveSerialKey(ref string LockKey )
    //    {

    //        LockKey = LockKey.Replace("-", "");


    //        string oldLockKey = "";
    //        foreach (char ch in LockKey)
    //        {
    //            string tmp = "";
    //            tmp += ch;
    //            int num = int.Parse(tmp, System.Globalization.NumberStyles.HexNumber);
    //            num += 5;
    //            if (num > 15)
    //                num -= 16;
    //            oldLockKey += num.ToString("X");
    //        }
    //        LockKey = oldLockKey;
    //        int StartPos = 4;
    //        byte[] TempStr = System.Text.Encoding.ASCII.GetBytes(LockKey);
    //        int StrLength = TempStr.Length;

    //        //if (!OldLock)
    //        //{
    //        //    for (int i = 0; i < 10; i++)
    //        //    {
    //        //        int cByte = (((int)TempStr[i]) - 0x30);
    //        //        cByte = cByte - (i + 1);
    //        //        if (cByte < 0)
    //        //            cByte = 10 + cByte;
    //        //        TempStr[i] = (byte)(cByte + 0x30);
    //        //    }
    //        //}

    //        for (short i = 0; i != StrLength; i++)
    //        {
    //            int pos = StartPos - i - 1;
    //            byte ExchChar;
    //            int ExchPos1, ExchPos2;

    //            ExchPos1 = pos;
    //            ExchPos2 = ExchPos1 + 1;
    //            if (ExchPos2 < 0)
    //                ExchPos2 = ExchPos2 + StrLength;
    //            if (ExchPos1 < 0)
    //                ExchPos1 = ExchPos1 + StrLength;

    //            ExchChar = TempStr[ExchPos2];
    //            TempStr[ExchPos2] = TempStr[ExchPos1];
    //            TempStr[ExchPos1] = ExchChar;
    //        }





    //        LockKey = System.Text.Encoding.ASCII.GetString(TempStr, 0, TempStr.Length);

    //    }

    //}
}
