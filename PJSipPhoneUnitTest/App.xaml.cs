using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace PJSipPhoneUnitTest
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);


            try
            {
                using (var database = new CallerID_DB())
                {
                    var res = database.CallerTask.Take(5).ToArray();
                }
            }
            catch (Exception error)
            {

                //
            }
        }
    }
}
