using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Timers;



namespace SoftwareLock
{



    [System.Runtime.InteropServices.Guid("BD906EC8-6736-41E0-99C0-8CE5545479B8")]
    [ComVisible(true)]
    public interface IDataLock
    {
        bool IsLocked();
    }

    /// <MetaDataID>{8e39e9b9-88c1-4272-953f-cc68ed66e607}</MetaDataID>
    [System.Runtime.InteropServices.Guid("0A502CB8-788D-4675-8E28-FC9626502248"), ClassInterface(ClassInterfaceType.None), ComSourceInterfaces(typeof(IDataLock))]
    [ComVisible(true)]
    public class DataLock : IDataLock
    {

        public static bool EnsureFirewallException()
        {

#if DEBUG
            if (SoftwareLock.Locker.GetDeviceID() != "30303030303030303030303030303030303834332D313033302D343031312D393833352D363134382D353333342D3236303834332D313033302D343031312D393833352D363134382D353333342D3236") // antico;
                return true;
#endif

            LoginForm loginForm = new LoginForm();
            string serialNumber = Locker.CurrentAppLocker.GetLockCode();
            string deviceID = Locker.GetWebDeviceID();
            string appID = Locker.CurrentAppLocker.AppID;

            var secure = loginForm.ResourceGroupManager.OpenResourceGroupAccess(serialNumber, deviceID, appID);

            //MessageBox.Show("ResourceGroupAccess "+ secure.ToString());

            var resourceGroup = loginForm.ResourceGroupManager.GetAssignedResourceGroups(serialNumber, deviceID, appID);
            PRESISTENTCOMLib.DBmanipulator dpManipulator = new PRESISTENTCOMLib.DBmanipulator();
            IDGenerator.ConnectionData connectionData = dpManipulator.Open("OrderServer") as IDGenerator.ConnectionData;
            string connectionString = connectionData.ConnectionString;
#if DEBUG
            //connectionString = "Data Source=Arion2017.database.windows.net;Initial Catalog=orderserver;Integrated Security=False;User ID=yiannisari1;Password=1Arionsapwd;Connect Timeout=350;Encrypt=True;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";
#endif
            if (connectionString.ToLower().IndexOf("sqlnet;") == 0)
                connectionString = connectionString.Substring("sqlnet;".Length);

            var cloudDataBase = new SqlConnectionStringBuilder(resourceGroup.CloudSQLConnectionString);
            var dataBaseRef = new SqlConnectionStringBuilder(connectionString);
            if (cloudDataBase.DataSource.ToLower() == dataBaseRef.DataSource.ToLower() && cloudDataBase.UserID.ToLower() == dataBaseRef.UserID.ToLower())
            {

                CloudServiceID = resourceGroup.AppID;
                SqlConnection connection = new SqlConnection(connectionString);
                try
                {
                    connection.Open();
                }
                catch (Exception error)
                {

                    if (secure == ArionAppStore.ResourceGroupAccess.SecureResourceGroup)
                    {

                        loginForm.ShowDialog();
                        MessageBox.Show(loginForm.CredentialID.ToString());
                        if (loginForm.CredentialID != Guid.Empty)
                        {
                            MessageBox.Show("1");

                            loginForm.ResourceGroupManager.OpenSecureResourceGroupAccess(loginForm.CredentialID, serialNumber, deviceID, appID);

                        }
                        else
                        {
                            return false;

                        }

                    }
                    else if (secure == ArionAppStore.ResourceGroupAccess.UnPaid)
                    {
                        string unpaid = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("5CAB826D-3011-40EE-8E76-78E9A0E7211E");//  There is a due amount
                        MessageBox.Show(unpaid);
                        TimePeriodLocker pTimer = new TimePeriodLocker();
                        pTimer.SetLock("{D9EFB322-22E6-4723-9A53-09F3C01B78C2}", 15);
                        SoftwareLock.AppLicense appLicense = new SoftwareLock.AppLicense();
                        appLicense.loginForm = loginForm;
                        appLicense.ShowDialog();
                        if (pTimer.IsLocked() != 0)
                            return false;
                        else
                            return true;
                    }
                }
            }

            return true;
        }

        static bool LockActive;
        static DateTime StartDate;
        static string CloudServiceID;

        static System.Timers.Timer aTimer;
        public static void GetDataLockInfos()
        {
            aTimer = new System.Timers.Timer();
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
            aTimer.Interval = 5000;
            aTimer.Enabled = true;


        }

        static bool InTimer = false;

        // Specify what you want to happen when the Elapsed event is raised.
        private static void OnTimedEvent(object source, ElapsedEventArgs e)
        {

            if (InTimer)
                return;
            try
            {
                InTimer = true;
                LoginForm loginForm = new LoginForm();
                string serialNumber = Locker.CurrentAppLocker.GetLockCode();
                string deviceID = Locker.GetWebDeviceID();


                try
                {
                    var groups = loginForm.ResourceGroupManager.GetResourceGroups(serialNumber, deviceID);

                    PRESISTENTCOMLib.DBmanipulator dpManipulator = new PRESISTENTCOMLib.DBmanipulator();

                    IDGenerator.ConnectionData connectionData = dpManipulator.Open("OrderServer") as IDGenerator.ConnectionData;
                    string connectionString = connectionData.ConnectionString;
#if DEBUG
                    connectionString = "Data Source=demoarion.database.windows.net;Initial Catalog=orderserver;Integrated Security=False;User ID=yiannisari1;Password=1Arionsapwd;Connect Timeout=350;Encrypt=True;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";
#endif
                    if (connectionString.ToLower().IndexOf("sqlnet;") == 0)
                        connectionString = connectionString.Substring("sqlnet;".Length);

                    var dataBaseRef = new SqlConnectionStringBuilder(connectionString);

                    foreach (var resourceGroup in groups)
                    {
                        var cloudDataBase = new SqlConnectionStringBuilder(resourceGroup.CloudSQLConnectionString);

                        if (cloudDataBase.DataSource.ToLower() == dataBaseRef.DataSource.ToLower() && cloudDataBase.UserID.ToLower() == dataBaseRef.UserID.ToLower())
                        {
                            StartDate = resourceGroup.ExpirationDate - TimeSpan.FromDays(31);
                            CloudServiceID = resourceGroup.AppID;
                            LockActive = true;

                            break;
                        }

                    }
                    aTimer.Enabled = false;
                }
                catch (Exception error)
                {
                }
            }
            catch (Exception error)
            {
            }
            finally
            {
                InTimer = false;
            }
        }
        public bool IsLocked()
        {
            if (!LockActive)
                return false;
            ORDERSERVERLib.SalesDepartment salesDepartment = (new ORDERSERVERLib.SalesDepartmentFactory() as PRESISTENTCOMLib.IPersistentSet).GetPsetItemCol().Item(1) as ORDERSERVERLib.SalesDepartment;

            Guid taxDocType = new Guid("00000000-0000-0000-C000-000000000046");

            var pCol = salesDepartment.GetTaxDocs(StartDate, System.DateTime.Now, 1, taxDocType);
            int taxDocsCount = pCol.Count();

            pCol = salesDepartment.GetTaxDocs(StartDate, System.DateTime.Now, 0, taxDocType);
            taxDocsCount += pCol.Count();
            string remainInvoices = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("91B9DAC8-412B-4EF7-85C6-495EBB353CD2");//  Remain Invoices 
            string noInvoices = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("51C03F1C-73D9-48ED-A502-7DC7E1A1582F");//  No invoices left to go
            //   taxDocsCount = 3000;
            if (CloudServiceID == "160")
            {

                if (taxDocsCount >= 3000)
                {
                    MessageBox.Show(string.Format(noInvoices, taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                    return true;
                }

                if (taxDocsCount > (3000 - (3000 * 0.05)))
                {

                    MessageBox.Show(string.Format(remainInvoices, 3000 - taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                }
                return false;

            }
            if (CloudServiceID == "161")
            {
                if (taxDocsCount >= 6000)
                {
                    MessageBox.Show(string.Format(noInvoices, taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                    return true;
                }
                if (taxDocsCount > (6000 - (6000 * 0.05)))
                {
                    string formTitle = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("1A2B7078-592D-4244-ADAD-2B7E2AEF51B4");//  Data mapping
                    MessageBox.Show(string.Format(remainInvoices, 6000 - taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                }
                return false;

            }
            if (CloudServiceID == "162")
            {
                if (taxDocsCount >= 9000)
                {
                    MessageBox.Show(string.Format(noInvoices, taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                    return true;
                }
                if (taxDocsCount > (9000 - (9000 * 0.05)))
                {
                    string formTitle = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("1A2B7078-592D-4244-ADAD-2B7E2AEF51B4");//  Data mapping
                    MessageBox.Show(string.Format(remainInvoices, 9000 - taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                }
                return false;

            }
            if (CloudServiceID == "163")
            {
                if (taxDocsCount >= 12000)
                {
                    MessageBox.Show(string.Format(noInvoices, taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                    return true;
                }
                if (taxDocsCount > (12000 - (12000 * 0.05)))
                {
                    string formTitle = new WinFormUserIterface.UserInterfaceTranslator().GetControlData("1A2B7078-592D-4244-ADAD-2B7E2AEF51B4");//  Data mapping
                    MessageBox.Show(string.Format(remainInvoices, 12000 - taxDocsCount, StartDate + TimeSpan.FromDays(31)));
                }
                return false;
            }

            return false;
        }




    }
}
