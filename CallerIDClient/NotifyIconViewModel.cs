using CallerIDEntities;
using NotifyIconWpf;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

using System.Windows.Input;
using System.Windows.Threading;


namespace CallerIDClient
{
    /// <summary>
    /// Provides bindable properties and commands for the NotifyIcon. In this sample, the
    /// view model is assigned to the NotifyIcon in XAML. Alternatively, the startup routing
    /// in App.xaml.cs could have created this view model, and assigned it to the NotifyIcon.
    /// </summary>
    /// <MetaDataID>{c45146bf-4c4e-49db-b5ff-405d6cc38a36}</MetaDataID>
    public class NotifyIconViewModel : INotifyPropertyChanged
    {


        static public NotifyIconViewModel Current;


        System.Windows.Threading.DispatcherTimer dispatcherTimer = new System.Windows.Threading.DispatcherTimer();


        public NotifyIconViewModel()
        {
            dispatcherTimer.Tick += DispatcherTimer_Tick;
            dispatcherTimer.Interval = TimeSpan.FromSeconds(10);
            dispatcherTimer.Start();

            Current = this;
            ///Application.Current.MainWindow = App.MainWindow;
            //Application.Current.MainWindow.Show();
        }

        private async void DispatcherTimer_Tick(object sender, EventArgs e)
        {


            try
            {
                //if (await CallerIDServerProxy.IsConnected())
                if ((App.Current as App).ReadyToUse)
                {
                    _theIco = "/ic_callerid_logo_g.ico";
                }
                else
                    _theIco = "/ic_callerid_logo_r.ico";
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(theIco)));

            }
            catch (Exception ex)
            {

                Debug.WriteLine(ex.ToString()); 
                //MessageBox.Show(ex.ToString(), "DispatcherTimer_Tick Error");
            }        
        }

        public event PropertyChangedEventHandler PropertyChanged;



        string _theIco = "/ic_callerid_logo_r.ico";
        public string theIco
        {
            get
            {
                return _theIco;
            }
        }
        public string theNumber
        {
            get
            {
                return _theNumber;
            }
            set
            {
                _theNumber = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(theNumber)));
            }
        }

        public static SoftPhone _softPhone;

        public ICommand ShowWindowCommand => new DelegateCommand
        {
            CanExecuteFunc = () => true,
            CommandAction = (o) =>
            {
                if (_softPhone == null || !_softPhone.IsVisible)
                {
                    _softPhone = new SoftPhone();
                    _softPhone.Show();
                }
                else
                {
                    _softPhone.Activate();
                }
            }
        };

        /// Old code kept for reference
        /// <summary>
        /// Shows a window, if none is already open.
        /// </summary>
        //public ICommand ShowWindowCommand
        //{
        //    get
        //    {
        //        return new DelegateCommand
        //        {
        //            CanExecuteFunc = () => true,
        //            CommandAction = async (o) =>
        //            {

        //                try
        //                {
        //                    Application.Current.MainWindow = new SoftPhone();
        //                    Application.Current.MainWindow.Show();
        //                }
        //                catch (Exception error)
        //                {


        //                }

        //                //// _theIco = "/ic_callerid_logo_g.ico";
        //                //try
        //                //{
        //                //    Process[] processes = Process.GetProcessesByName("softphone");
        //                //    if (processes.Length == 0)
        //                //    {
        //                //        Process.Start(@"f:\CallerIDApp\Sipsorcery\Softphone\bin\Debug\net8.0-windows10.0.17763.0\SoftPhone.exe", "minimized");
        //                //        SoftPhone.SoftPhoneTcpClient = null;
        //                //        SoftPhone.SoftPhoneStream = null;
        //                //    }


        //                //    if (SoftPhone.SoftPhoneTcpClient == null || !SoftPhone.SoftPhoneTcpClient.Connected)
        //                //    {
        //                //        SoftPhone.SoftPhoneTcpClient = new TcpClient();
        //                //        await SoftPhone.SoftPhoneTcpClient.ConnectAsync("127.0.0.1", 5006); // Connect to the server
        //                //    }

        //                //    if (SoftPhone.SoftPhoneStream == null)
        //                //        SoftPhone.SoftPhoneStream = SoftPhone.SoftPhoneTcpClient.GetStream();


        //                //    Dictionary<string, string> messageDictionary = new Dictionary<string, string>();

        //                //    messageDictionary["Command"] = "call";

        //                //    string message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);

        //                //    byte[] data = Encoding.UTF8.GetBytes(message);

        //                //    // Send message to the server
        //                //    await SoftPhone.SoftPhoneStream.WriteAsync(data, 0, data.Length);
        //                //}
        //                //catch(Exception error)
        //                //{

        //                //}

        //            }
        //        };//
        //    }
        //}

        public ICommand SipSettingsCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (param) =>
                    {
                        // _theIco = "/ic_callerid_logo_g.ico";


                        Application.Current.MainWindow = new SipSettingsWindow();
                        Application.Current.MainWindow.Show();
                    }
                };
            }
        }


        public String SignInMenuHeader
        {
            get
            {
                if ((Application.Current as App).SignedInUser != null)
                    return Properties.Resource.SignOutMenuHeader;
                else
                    return Properties.Resource.SignInMenuHeader;
            }
        }

        public ICommand SignInCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = async (o) =>
                    {
                        // _theIco = "/ic_callerid_logo_g.ico";

                        if ((Application.Current as App).SignedInUser == null)
                            await (Application.Current as App).SignInUser();
                        else
                            await (Application.Current as App).SignOutUser();

                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInMenuHeader)));
                        //.MainWindow = new SipSettingsWindow();
                        //Application.Current.MainWindow.Show();
                    }
                };
            }
        }

        public void Refresh()
        {
            App.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SignInMenuHeader)));
            }));
        }


        public ICommand TasksCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (o) =>
                    {

                        try
                        {
                            //Application.Current.MainWindow = new TagsWindow();
                            var dataImport = new DataImport(typeof(CallerIDEntities.CallerTask));

                            dataImport.OnImportObjects = (List<object> objs) =>
                            {
                                try
                                {
                                    var tasks = objs.OfType<CallerTask>().ToList();

                      //              var badTasks = tasks
                      //.Select((t, idx) => new { Task = t, Index = idx + 1 })
                      //.Where(x => x.Task.DueDate == default(DateTime))
                      //.ToList();

                                    //MessageBox.Show($"Bad Tasks: {badTasks.Count}");


                 

                                    foreach (var task in tasks)
                                    {
                                        try
                                        {
                                            var entry  = App.database.CallerTask.Add(task);
                                        }
                                        catch (Exception ex)
                                        {

                                            MessageBox.Show(ex.ToString());

                                            if (ex.InnerException != null)
                                                MessageBox.Show(ex.InnerException.ToString());

                                            break; 
                                        }

                                    }

                                    App.database.SaveChanges();
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show(ex.ToString());
                                }

                                //App.database.CallerTask.AddRange(objs.OfType<CallerTask>());
                                //App.database.SaveChanges();
                            };

                            dataImport.ShowDialog();
                        }
                        catch (Exception error)
                        {

                            MessageBox.Show($"error = {error.Message}{Environment.NewLine} Stack trace  {error.StackTrace}");
                        }

                    }
                };
            }
        }

        public ICommand TagsCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (o) =>
                    {

                        //Application.Current.MainWindow = new TagsWindow();
                        var dataImport = new DataImport(typeof(CallerIDEntities.Tag));
                        Application.Current.MainWindow = dataImport;
                        dataImport.OnImportObjects = (List<object> objs) =>
                        {
                            App.database.TagSet.AddRange(objs.OfType<Tag>());
                            App.database.SaveChanges();
                        };
                        Application.Current.MainWindow.Show();
                    }
                };
            }
        }




        public ICommand StartCallingTaskCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (o) =>
                    {
                        Application.Current.MainWindow = new CallingTasksWindow();// App.database.CallerTask.ToList());
                        Application.Current.MainWindow.Show();
                    }
                };
            }
        }
        public string theToolTip
        {
            get
            {
                string lastCall = string.IsNullOrEmpty(theNumber) ? "—" : theNumber;
                return $"Last Call: {lastCall}\n{theSipStatus}";
            }
        }
        private string _theSipStatus = CallerIDClient.Properties.Resource.SipUnknownMessage;
        public string theSipStatus
        {
            get => _theSipStatus;
            set
            {
                _theSipStatus = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(theSipStatus)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(theToolTip)));
            }
        }
        public void UpdateIconGreen(bool green)
        {
            try
            {
                //var app = (App)Application.Current;

                // The icon is GREEN ONLY when BOTH subsystems are OK:
                // 1. SIP Online
                // 2. Internal server (ReadyToUse) Online
                //bool shouldBeGreen = app.SIPPhone.Online && app.ReadyToUse;

                _theIco = green
                    ? "/ic_callerid_logo_g.ico"
                    : "/ic_callerid_logo_r.ico";

                // Notify WPF to refresh the icon in the tray
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(theIco)));
            }
            catch
            {
                // fail silently – the tray icon is non‑critical UI
            }
        }

        public void ShowBubble(string title, string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    var app = (App)Application.Current;

                    app.BubbleIcon.BalloonTipTitle = title;
                    app.BubbleIcon.BalloonTipText = message;
                    app.BubbleIcon.BalloonTipIcon = System.Windows.Forms.ToolTipIcon.Info;

                    app.BubbleIcon.ShowBalloonTip(3000);
                }
                catch { }
            });
        }

        public ICommand CallsHistoryCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (o) =>
                    {
                        // _theIco = "/ic_callerid_logo_g.ico";


                        Application.Current.MainWindow = new CallsWindow();
                        Application.Current.MainWindow.Show();
                    }


                };
            }
        }

        public ICommand HangUpCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CanExecuteFunc = () => true,
                    CommandAction = (o) =>
                    {
                        // _theIco = "/ic_callerid_logo_g.ico";
                        // (Application.Current as CallerIDClient.App_1).SIPPhone.HangUp();
                    }
                };
            }
        }

        /// <summary>
        /// Hides the main window. This command is only enabled if a window is open.
        /// </summary>
        public ICommand HideWindowCommand
        {
            get
            {
                return new DelegateCommand
                {
                    CommandAction = (o) => Application.Current.MainWindow.Close(),
                    CanExecuteFunc = () => Application.Current.MainWindow != null
                };
            }
        }


        /// <summary>
        /// Shuts down the application.
        /// </summary>
        public ICommand ExitApplicationCommand
        {
            get
            {
                return new DelegateCommand { CommandAction = (param) => Application.Current.Shutdown() };
            }
        }

        string _theNumber;
    }


    /// <summary>
    /// Simplistic delegate command for the demo.
    /// </summary>
    /// <MetaDataID>{e2591986-a4b9-4100-b64a-44e4c7546745}</MetaDataID>
    public class DelegateCommand : ICommand
    {
        public Action<object> CommandAction { get; set; }
        public Func<bool> CanExecuteFunc { get; set; }

        public void Execute(object parameter)
        {
            CommandAction(parameter);
        }

        public bool CanExecute(object parameter)
        {
            return CanExecuteFunc == null || CanExecuteFunc();
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}
