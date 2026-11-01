using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.ServiceModel.Channels;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.Xml.Linq;

namespace CallerIDClient
{
    /// <MetaDataID>{24016263-dfe2-4d13-924b-34b561a8745f}</MetaDataID>
    public class CallerIDServerProxy
    {

        static List<string> Machines = new List<string>();

        static bool BreakAll;



        public static ParallelLoopResult FindServer()
        {

            List<IPAddress> ipAddresses = new List<IPAddress>();

            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    ipAddresses.Add(ip);
            }

            var addresses = new List<string>();
            foreach (IPAddress ip in ipAddresses)
            {
                string networkIP = string.Format("{0}.{1}.{2}.xx", ip.GetAddressBytes()[0], ip.GetAddressBytes()[1], ip.GetAddressBytes()[2]);

                int machinePart = ip.GetAddressBytes()[3];
                for (int i = 1; i < 255; i++)
                {
                    if (i != machinePart)
                    {

                        string mip = networkIP.Replace("xx", i.ToString());
                        addresses.Add(mip);
                    }
                }
            }

            var result = Parallel.ForEach(addresses, (machineIP, state) =>
              {
                  bool breakAll = false;
                  lock (Machines)
                  {
                      breakAll = BreakAll;
                  }
                  if (breakAll)
                      state.Break();

                  Ping p = new Ping();
                  var replay = p.Send(machineIP);
                  if (replay.Status == IPStatus.Success)
                  {
                      lock (Machines)
                      {
                          Machines.Add(machineIP);
                      }
                      //System.Diagnostics. Console.WriteLine("Finf ip : " + machineIP);


                      try
                      {
                          String callerIDServer = string.Format("http://{0}:8181/api/CallerIDServer", machineIP);
                          //if (machineIP == "10.0.0.25")
                          //{

                          //}
                          var response = client.GetAsync(callerIDServer).Result;

                          //if (machineIP == "10.0.0.25")
                          //{

                          //}
                          if (response.IsSuccessStatusCode)
                          {
                              //if (machineIP == "10.0.0.25")
                              //{

                              //}
                              var task = response.Content.ReadAsStringAsync();
                              if (task.Wait(1000))
                              {
                                  var responseDataString = task.Result;
                                  if (responseDataString == "\"OK\"")
                                  {

                                      lock (Machines)
                                      {
                                          CallerIDServer = machineIP;

                                          Save();
                                          state.Break();

                                      }
                                  }
                              }
                          }
                          //if (machineIP == "10.0.0.25")
                          //{

                          //}
                      }
                      catch (Exception error)
                      {
                          if (machineIP == "10.0.0.25")
                          {

                          }

                      }



                  }

              });




            return result;

            //Process netUtility = new Process();
            //netUtility.StartInfo.FileName = "net.exe";
            //netUtility.StartInfo.CreateNoWindow = true;
            //netUtility.StartInfo.Arguments = "view";
            //netUtility.StartInfo.RedirectStandardOutput = true;
            //netUtility.StartInfo.UseShellExecute = false;
            //netUtility.StartInfo.RedirectStandardError = true;
            //netUtility.Start();
            //StreamReader streamReader = new StreamReader(netUtility.StandardOutput.BaseStream, netUtility.StandardOutput.CurrentEncoding);
            //string line = "";
            //while ((line = streamReader.ReadLine()) != null)
            //{
            //    if (line.StartsWith("\\"))
            //    {
            //        string lanComputerName = line.Substring(2).Substring(0, line.Substring(2).IndexOf(" ")).ToUpper();
            //        if (lanComputerName != Environment.MachineName.ToUpper())
            //        {
            //            lanMachines.Add(lanComputerName);
            //        }
            //        else
            //        {
            //            lanMachines.Add(lanComputerName);
            //        }
            //    }
            //}
            //streamReader.Close();
            //netUtility.WaitForExit(2000);

            //return lanMachines;

        }

        internal async static Task<bool> IsConnected()
        {
            string callerIDServer = null;
            lock (Machines)
            {
                callerIDServer = CallerIDServerProxy.CallerIDServer;
            }
            if (string.IsNullOrWhiteSpace(callerIDServer))
                return false;
            else
            {
                try
                {
                    if (callerIDServer == "ServiceBus")
                        return true;

                    var response = client.GetAsync(string.Format("http://{0}:8181/api/CallerIDServer", callerIDServer)).Result;
                    if (response.IsSuccessStatusCode)
                    {

                        var task = response.Content.ReadAsStringAsync();
                        await task;
                        var responseDataString = task.Result;
                        if (responseDataString == "\"OK\"")
                        {

                            return true;
                        }
                    }
                }
                catch (Exception error)
                {


                }
                return false;
            }
        }


        internal static HttpClient client = new HttpClient();

        public static string AppConfigFolder
        {
            get
            {
                string appsFolder = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                appsFolder += "\\arionsoftware\\CallerIDClient";
                if (!System.IO.Directory.Exists(appsFolder))
                    System.IO.Directory.CreateDirectory(appsFolder);

                return appsFolder;
            }
        }

        static void Save()
        {

            var doc = XDocument.Parse("<Main/>");
            doc.Root.SetAttributeValue("CallerIDServer", CallerIDServer);
            doc.Save(AppConfigFolder + "\\config.xml");

        }

        static string CallerIDServer;
        public static void Start()
        {


            LoadCallerIDServer();

            //System.Windows.MessageBox.Show(CallerIDServer);

            CallerIDServer = "ServiceBus";

            if (!string.IsNullOrWhiteSpace(CallerIDServer))
            {

                try
                {
                    //String callerIDServer = CallerIDServer;
                    //CallerIDServer = null;
                    //var response = client.GetAsync(string.Format("http://{0}:8181/api/CallerIDServer", callerIDServer)).Result;
                    ////System.Windows.MessageBox.Show(response.ToString());
                    //if (response.IsSuccessStatusCode)
                    //{

                    //    var task = response.Content.ReadAsStringAsync();
                    //    if (task.Wait(1000))
                    //    {
                    //        var responseDataString = task.Result;
                    //        if (responseDataString == "\"OK\"")
                    //        {

                    //            lock (Machines)
                    //            {
                    //                CallerIDServer = callerIDServer;
                    //            }
                    //        }
                    //    }
                    //}

                }
                catch (Exception error)
                {

                }

            }
            else
            {
                CallerIDServer = null;
            }


            if (CallerIDServer == null)
            {
                //System.Windows.MessageBox.Show("CallerIDServer = null");

                Task.Run(() =>
                {


                    var parraleleresult = FindServer();

                    while (!parraleleresult.IsCompleted)
                    {
                        System.Threading.Thread.Sleep(500);
                        if (String.IsNullOrWhiteSpace(CallerIDServer))
                        {
                            parraleleresult = FindServer();
                        }
                    }



                    //while (string.IsNullOrEmpty(CallerIDServer))
                    //{
                    //    CallerIDServer = FindServer();
                    //    System.Threading.Thread.Sleep(400);
                    //}
                });
            }
        }

        private static void LoadCallerIDServer()
        {
            if (System.IO.File.Exists(AppConfigFolder + "\\config.xml"))
            {
                var doc = XDocument.Load(AppConfigFolder + "\\config.xml");

                CallerIDServer = doc.Root.Attribute("CallerIDServer").Value;
            }
        }

        static string FindAndServers()
        {

            //var parraleleresult = GetLanMachines();

            //while(!parraleleresult.IsCompleted)
            //{
            //    System.Threading.Thread.Sleep(500);
            //    if (String.IsNullOrWhiteSpace(CallerIDServer))
            //    {
            //        parraleleresult = GetLanMachines();
            //    }
            //    else
            //        return  CallerIDServer;
            //}


            //foreach (string server in candidateServers)
            //{
            //    try
            //    {
            //        var response = client.GetAsync(string.Format("http://{0}:8181/api/CallerIDServer", server)).Result;

            //        if (response.IsSuccessStatusCode)
            //        {
            //            var task = response.Content.ReadAsStringAsync();
            //            if (task.Wait(500))
            //            {
            //                var responseDataString = task.Result;
            //                if (responseDataString == "\"OK\"")
            //                    return server;
            //            }
            //        }
            //    }
            //    catch (Exception error)
            //    {


            //    }
            //}

            return "";

        }
 
        static public void SendCallData(string data,bool sipPhone=true)
        {
            try
            {
                NotifyIconViewModel.Current.theNumber = data;
                if(!sipPhone)
                (Application.Current as App).Tapi_IncomingCall(data);
            }
            catch (Exception)
            {


            }
            lock (Machines)
            {
                if (CallerIDServer != null)
                {

                    if (data.IndexOf("DemoCall:") == -1)
                        data = Environment.MachineName + ":" + data;


                    var orderRequestDoc = XDocument.Parse("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"100\"/></Message></PDAProperties>");
                    orderRequestDoc.Root.Element("Message").SetAttributeValue("caller", data);

                    Request request = new Request();
                    request.ServiceID = App.ServicBusID;// "AAAD820B-3904-4B15-9F98-92FA49588262";dc25c035-9138-4790-890a-dd24aece53c8
                    request.Details = orderRequestDoc.ToString(); ;
                    string reqstr = Newtonsoft.Json.JsonConvert.SerializeObject(request);

                    var content = new StringContent(reqstr, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(RestApiMessageServer, content).Result;

                    //var response = client.GetAsync(string.Format("http://{0}:8181/api/CallerIDServer?caller=", CallerIDServer) + data).Result;

                    try
                    {
                        if (response.IsSuccessStatusCode)
                        {
                            var task = response.Content.ReadAsStringAsync();
                            task.Wait();
                            var responseDataString = task.Result;
                        }
                    }
                    catch (Exception error)
                    {


                    }
                }
            }




        }



        static public async Task<string> GetCallData(string clientTelephone)
        {

            //lock (Machines)
            {
                if (CallerIDServer != null)
                {

                    //PDARestaurantServer.BeginProcessMessage(string.Format("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"70\"/><ClientTelephone ClientTelephone=\"{0}\"/><TableNumber TableNumber=\"\"/><TransferTableNumber TransferTableNumber=\"0\"/><CloseTable PrintBill=\"0\"/><BillPerItem BillPerItem=\"0\"/></Message></PDAProperties>", clientTelephone), new AsyncCallback(ProcessMessageCallBack), mAsyncState);
                    string xml = string.Format("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"70\"/><ClientTelephone ClientTelephone=\"{0}\"/><TableNumber TableNumber=\"\"/><TransferTableNumber TransferTableNumber=\"0\"/><CloseTable PrintBill=\"0\"/><BillPerItem BillPerItem=\"0\"/></Message></PDAProperties>", clientTelephone);
                    //var orderRequestDoc = XDocument.Parse("<PDAProperties><Message><PDAName PDAName=\"pdaUSER\"/><MessageCode MessageCode=\"100\"/></Message></PDAProperties>");
                    //orderRequestDoc.Root.Element("Message").SetAttributeValue("caller", data);

                    Request request = new Request();
                    request.ServiceID = App.ServicBusID;// "AAAD820B-3904-4B15-9F98-92FA49588262";
                    request.Details = xml;
                    string reqstr = Newtonsoft.Json.JsonConvert.SerializeObject(request);

                    var content = new StringContent(reqstr, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(RestApiMessageServer, content).Result;

                    //var response = client.GetAsync(string.Format("http://{0}:8181/api/CallerIDServer?caller=", CallerIDServer) + data).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var responseDataString = await response.Content.ReadAsStringAsync();

                        Response responseData = Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(responseDataString);
                        return responseData.Details;
                    }
                }
            }

            return "";


        }

        static string _RestApiMessageServer;
        internal static string RestApiMessageServer
        {
            get
            {
                if (_RestApiMessageServer == null)
                {
                    try
                    {
                        //XDocument doc = XDocument.Load("http://www.arion.gr/arionapps/AppRegistrationServer.xml");
                        XDocument doc = XDocument.Load("https://asfameazure.blob.core.windows.net/applications/arionapps/AppRegistrationServer.xml");



                        var meridianDevicesServerUri = doc.Root.Element("MobileRegistration").Attribute("MeridianDevicesServer").Value;

                        meridianDevicesServerUri = meridianDevicesServerUri.Substring(0, meridianDevicesServerUri.LastIndexOf("/"));
                        _RestApiMessageServer = meridianDevicesServerUri + "/api/MessageServer";
                    }
                    catch (Exception error)
                    {

                    }

#if DEBUG
                    //       _RestApiMessageServer = "http://10.0.0.14/DevicesServer/api/MessageServer";
                    _RestApiMessageServer = "http://localhost/DevicesServer/api/MessageServer";
#endif


                }

                return _RestApiMessageServer;
            }
        }

    }

    /// <MetaDataID>{45bcef27-8f4f-4287-a498-8a3d1cfbe30c}</MetaDataID>
    public class Request
    {
        public string ServiceID;
        public string Details { get; set; }
    }
    /// <MetaDataID>{69ba20fa-698e-45a0-a439-cf1572167820}</MetaDataID>
    public class Response
    {
        public string Details { get; set; }
    }
}
