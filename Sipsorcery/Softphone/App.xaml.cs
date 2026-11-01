//-----------------------------------------------------------------------------
// Filename: App.xaml.cs
//
// Description: Application entry point. 
//
// Author(s):
// Aaron Clauson (aaron@sipsorcery.com)
// 
// History:
// 28 Mar 2012	Aaron Clauson	Created, Hobart, Australia.
//
// License: 
// BSD 3-Clause "New" or "Revised" License, see included LICENSE.md file.
//-----------------------------------------------------------------------------

using System;
using System.Linq;
using System.Windows;


namespace SIPSorcery.SoftPhone
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public TcpServer TcpServer { get; private set; }

        public App()
        {

        }

        protected async override void OnStartup(StartupEventArgs e)
        {

            //MySoftPhone = new MySoftPhone();
            //await MySoftPhone.Initialize();

            //MySoftPhone.MakeCall();
            base.OnStartup(e);

            // MessageBox.Show("Starting SoftPhone...");

            MainWindow = new SoftPhone();
            bool minimized = false;

            int? port = null;
            if (e.Args != null && e.Args.Any(x => x == "minimized"))
                minimized = true;


            if (e.Args != null && e.Args.Any(x => x?.ToLower().IndexOf("tcpport") == 0))
            {
                string portText = e.Args.Where(x => x?.ToLower().IndexOf("tcpport") == 0).FirstOrDefault();

                int pp = 0;
                if (int.TryParse(portText.Split('=')[1], out pp))
                    port = pp;

            }



            if (port == 0 || port == null)
            {
                port = 5060; // Default port for SIP.
            }
            if (e.Args?.FirstOrDefault() != "minimized")
                minimized = true;

            if (MainWindow != null)
            {
                //if ((MainWindow as SoftPhone).InitTask != null)
                {

                    TcpServer = new TcpServer();

                    TcpServer.StartServer(port);
                }


            }    // Start the Web API in a background thread



        }


    }
}
