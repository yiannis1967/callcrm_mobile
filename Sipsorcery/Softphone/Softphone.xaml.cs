//-----------------------------------------------------------------------------
// Filename: Softphone.xaml.cs
//
// Description: The user interface for the softphone. 
//
// Author(s):
// Aaron Clauson (aaron@sipsorcery.com)
//  
// History:
// 11 Mar 2012	Aaron Clauson	Refactored, Hobart, Australia.
//
// License: 
// BSD 3-Clause "New" or "Revised" License, see included LICENSE.md file.
//-----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Asn1.X509;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;
using SIPSorcery.Sys;
using SIPSorceryMedia.Abstractions;
using SoftPhone;
using Windows.Media.Protection.PlayReady;
using WinRT;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace SIPSorcery.SoftPhone
{
    public partial class SoftPhone : Window, INotifyPropertyChanged
    {
        private const int SIP_CLIENT_COUNT = 1;                             // The number of SIP clients (simultaneous calls) that the UI can handle.
        private const int ZINDEX_TOP = 10;
        private const int REGISTRATION_EXPIRY = 180;

        private static ILogger logger = SIPSorcery.LogFactory.CreateLogger<SoftPhone>();

        private string m_sipUsername = SIPSoftPhoneState.SIPUsername;
        private string m_sipPassword = SIPSoftPhoneState.SIPPassword;
        private string m_sipServer = SIPSoftPhoneState.SIPServer;
        private string m_sipAuthUsername = SIPSoftPhoneState.SIPAuthUsername;
        private bool m_useAudioScope = SIPSoftPhoneState.UseAudioScope;

        private SIPTransportManager _sipTransportManager;
        //private List<SIPClient> _sipClients;
        private SoftphoneSTUNClient _stunClient;                    // STUN client to periodically check the public IP address.
        private SIPRegistrationUserAgent _sipRegistrationClient;    // Can be used to register with an external SIP provider if incoming calls are required.

#pragma warning disable CS0649
        private WriteableBitmap _client0WriteableBitmap;
        private WriteableBitmap _client1WriteableBitmap;

        public event PropertyChangedEventHandler PropertyChanged;

        public Task InitTask { get; private set; }
        public SIPClient SIPClient { get; private set; }
#pragma warning restore CS0649
        //private AudioScope.AudioScope _audioScope0;
        //private AudioScope.AudioScopeOpenGL _audioScopeGL0;
        //private AudioScope.AudioScope _audioScope1;
        //private AudioScope.AudioScopeOpenGL _audioScopeGL1;
        //private AudioScope.AudioScope _onHoldAudioScope;
        //private AudioScope.AudioScopeOpenGL _onHoldAudioScopeGL;

        public SoftPhone()
        {
            InitializeComponent();

            DataContext = this;

            //if(!m_useAudioScope)
            //{
            //    _audioScope0Border.Visibility = Visibility.Collapsed;
            //    //OpenGLDraw = "AudioScopeDraw0" OpenGLInitialized = "AudioScopeInitialized0"
            //    AudioScope0.IsEnabled = false;
            //    AudioScope0.Visibility = Visibility.Hidden;
            //}

            // Do some UI initialization.
            ResetToCallStartState(null);

            _sipTransportManager = new SIPTransportManager();
            _sipTransportManager.IncomingCall += SIPCallIncoming;

            //   InitTask = Initialize();

            // If a STUN server hostname has been specified start the STUN client to lookup and periodically 
            // update the public IP address of the host machine.
            if (!SIPSoftPhoneState.STUNServerHostname.IsNullOrBlank())
            {
                _stunClient = new SoftphoneSTUNClient(SIPSoftPhoneState.STUNServerHostname);
                _stunClient.PublicIPAddressDetected += (ip) =>
                {
                    SIPSoftPhoneState.PublicIPAddress = ip;
                };
                _stunClient.Run();
            }
        }


        string _TypedCallNumber;
        public string TypedCallNumber
        {
            get => _TypedCallNumber;
            set
            {
                _TypedCallNumber = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TypedCallNumber)));
            }
        }
        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {


        }


        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
        }

        /// <summary>
        /// Initialises the SIP clients and transport.
        /// </summary>
        private async Task Initialize()
        {




            await _sipTransportManager.InitialiseSIP();

            for (int i = 0; i < SIP_CLIENT_COUNT; i++)
            {
                var sipClient = new SIPClient(_sipTransportManager.SIPTransport);


                sipClient.CallAnswer += SIPCallAnswered;
                sipClient.CallEnded += EndOffCallStartState;
                sipClient.StatusMessage += (client, message) => { SetStatusText(m_signallingStatus, message); };
                sipClient.RemotePutOnHold += RemotePutOnHold;
                sipClient.RemoteTookOffHold += RemoteTookOffHold;
                SIPClient = sipClient;


            }

            string listeningEndPoints = null;

            foreach (var sipChannel in _sipTransportManager.SIPTransport.GetSIPChannels())
            {
                SIPEndPoint sipChannelEP = sipChannel.ListeningSIPEndPoint.CopyOf();
                sipChannelEP.ChannelID = null;
                listeningEndPoints += (listeningEndPoints == null) ? sipChannelEP.ToString() : $", {sipChannelEP}";
            }

            listeningEndPoint.Content = $"Listening on: {listeningEndPoints}";
            var contactUri = SIPURI.ParseSIPURI($"sip:{m_sipUsername}@{m_sipServer}");

            if (string.IsNullOrWhiteSpace(m_sipAuthUsername))
            {

                _sipRegistrationClient = new SIPRegistrationUserAgent(
                    _sipTransportManager.SIPTransport,
                    m_sipUsername,
                    m_sipPassword,
                    m_sipServer,
                    REGISTRATION_EXPIRY);

            }
            else
            {

                _sipRegistrationClient = new SIPRegistrationUserAgent(
             _sipTransportManager.SIPTransport,
              null,
              SIPURI.ParseSIPURI($"sip:{m_sipUsername}@{m_sipServer}"),
              m_sipAuthUsername,
              m_sipPassword,
              m_sipServer,
              m_sipServer,
              contactUri,
              REGISTRATION_EXPIRY, null,
              60,
              300,
              3,
              true);


            }

            _sipRegistrationClient.RegistrationFailed += (uri, resp, err) =>
            {

            };
            _sipRegistrationClient.RegistrationTemporaryFailure += (uri, resp, msg) =>
            {

            };
            _sipRegistrationClient.RegistrationRemoved += (uri, resp) =>
            {

            };
            _sipRegistrationClient.RegistrationSuccessful += (uri, resp) =>
            {

            };








            _sipRegistrationClient.Start();


        }

        /// <summary>
        /// Application closing, shutdown the SIP and STUN clients.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SIPClient?.Shutdown();

            _sipTransportManager.Shutdown();
            _stunClient?.Stop();
        }

        private void EndOffCallStartState(SIPClient sipClient)
        {
            //Close();
            StopCallRinging();
        }


        bool CallRinging;
        Task CallRingingTask;
        void StartCallRinging()
        {
            CallRingingTask = Task.Run(() =>
            {
                CallRinging = true;
                while (CallRinging)
                {

                    System.Windows.Media.MediaPlayer mediaPlayer = new System.Windows.Media.MediaPlayer();
                    string dir = AppDomain.CurrentDomain.BaseDirectory;
                    string fileName = @"\Ringtone.mp3";
                    mediaPlayer.Open(new Uri(dir + fileName));
                    mediaPlayer.Play();
                    //System.Media.SoundPlayer player = new System.Media.SoundPlayer();
                    //player.SoundLocation = @"f:\telephone-ring-01a.mp3";
                    //player.PlaySync();


                    System.Threading.Thread.Sleep(4000);
                }
            });
        }

        void StopCallRinging()

        {
            CallRinging = false;
            if (CallRingingTask != null && CallRingingTask.Status == TaskStatus.Running)
                CallRingingTask.Wait();
        }


        /// <summary>
        /// Reset the UI elements to their initial state at the end of a call.
        /// </summary>
        private void ResetToCallStartState(SIPClient sipClient)
        {
            Dispatcher.DoOnUIThread(() =>
            {
                m_callButton.Visibility = Visibility.Visible;
                m_cancelButton.Visibility = Visibility.Collapsed;
                m_byeButton.Visibility = Visibility.Collapsed;
                m_answerButton.Visibility = Visibility.Collapsed;
                m_rejectButton.Visibility = Visibility.Collapsed;
                m_redirectButton.Visibility = Visibility.Collapsed;
                m_transferButton.Visibility = Visibility.Collapsed;
                m_holdButton.Visibility = Visibility.Collapsed;
                m_offHoldButton.Visibility = Visibility.Collapsed;
                _client0Video.Visibility = Visibility.Collapsed;
                SetStatusText(m_signallingStatus, "Ready");

                //if (m_useAudioScope && _sipClients?.Count > 0 && sipClient == _sipClients[0] && sipClient.MediaSession != null)
                //{
                //    sipClient.MediaSession.OnAudioScopeSampleReady -= _audioScope0.ProcessSample;
                //}
            });
        }

        /// <summary>
        /// Checks if there is a client that can accept the call and if so sets up the UI
        /// to present the handling options to the user.
        /// </summary>
        private bool SIPCallIncoming(SIPRequest sipRequest)
        {


            try
            {
                string phone = sipRequest.Header.From.FromName;
                string callID = sipRequest.Header.CallId;

                Dictionary<string, string> messageDictionary = new Dictionary<string, string>();
                call_in_progress = true;
                messageDictionary["IncomingCall"] = true.ToString();
                messageDictionary["CallId"] = callID;

                messageDictionary["CallingPhone"] = phone; 
                var message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);
                byte[] response = Encoding.UTF8.GetBytes($"{message}");
                TcpServer.ActiveStream?.Write(response, 0, response.Length);


            }
            catch (Exception error)
            {

                throw;
            }
            SetStatusText(m_signallingStatus, $"Incoming call from {sipRequest.Header.From.FriendlyDescription()}.");

         
            



            if (!SIPClient.IsCallActive)
            {
                SIPClient.Accept(sipRequest);
                StartCallRinging();

                Dispatcher.DoOnUIThread(() =>
                {
                    m_callButton.Visibility = Visibility.Collapsed;
                    m_cancelButton.Visibility = Visibility.Collapsed;
                    m_byeButton.Visibility = Visibility.Collapsed;

                    m_answerButton.Visibility = Visibility.Visible;
                    m_rejectButton.Visibility = Visibility.Visible;
                    m_redirectButton.Visibility = Visibility.Visible;
                });

                return true;
            }
            else
            {
                return false;
            }
        }

        //private void SIPCallAnswered(SIPResponse sIPResponse)
        //{
        //    try
        //    {
        //        string tt = Newtonsoft.Json.JsonConvert.SerializeObject(sIPResponse);
        //    }
        //    catch (Exception error)
        //    {


        //    }

        //}
        bool call_in_progress = false;
        /// <summary>
        /// Set up the UI to present options for an established SIP call, i.e. hide the cancel 
        /// button and display they hangup button.
        /// </summary>
        //private async void SIPCallAnswered(SIPClient client)
        private bool SIPCallAnswered(SIPResponse sIPResponse)
        {
            Dictionary<string, string> messageDictionary = new Dictionary<string, string>();
            call_in_progress = true;
            messageDictionary["Answer"] = true.ToString();
            messageDictionary["CallId"] = sIPResponse.Header.CallId;
            var message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);
            byte[] response = Encoding.UTF8.GetBytes($"{message}");
            TcpServer.ActiveStream?.Write(response, 0, response.Length);




            try
            {
                string tt = Newtonsoft.Json.JsonConvert.SerializeObject(sIPResponse);
            }
            catch (Exception error)
            {
            }

            Dispatcher.DoOnUIThread(() =>
            {
                m_answerButton.Visibility = Visibility.Collapsed;
                m_rejectButton.Visibility = Visibility.Collapsed;
                m_redirectButton.Visibility = Visibility.Collapsed;
                m_callButton.Visibility = Visibility.Collapsed;
                m_cancelButton.Visibility = Visibility.Collapsed;
                m_byeButton.Visibility = Visibility.Visible;
                m_transferButton.Visibility = Visibility.Visible;
                m_holdButton.Visibility = Visibility.Visible;

                //m_call2ActionsGrid.IsEnabled = true;

                if (SIPClient.MediaSession.HasVideo)
                {
                    SIPClient.MediaSession.OnVideoSinkSample += (sample, width, height, stride, pixelFormat) => VideoSampleReady(sample, width, height, stride, pixelFormat, _client0WriteableBitmap, _client0Video);
                    _client0Video.Visibility = Visibility.Visible;
                }
            });
            return true;
        }





        private void SIPCallAnswered(SIPClient client)
        {


            Dispatcher.DoOnUIThread(() =>
            {
                m_answerButton.Visibility = Visibility.Collapsed;
                m_rejectButton.Visibility = Visibility.Collapsed;
                m_redirectButton.Visibility = Visibility.Collapsed;
                m_callButton.Visibility = Visibility.Collapsed;
                m_cancelButton.Visibility = Visibility.Collapsed;
                m_byeButton.Visibility = Visibility.Visible;
                m_transferButton.Visibility = Visibility.Visible;
                m_holdButton.Visibility = Visibility.Visible;

                //m_call2ActionsGrid.IsEnabled = true;

                if (SIPClient.MediaSession.HasVideo)
                {
                    SIPClient.MediaSession.OnVideoSinkSample += (sample, width, height, stride, pixelFormat) => VideoSampleReady(sample, width, height, stride, pixelFormat, _client0WriteableBitmap, _client0Video);
                    _client0Video.Visibility = Visibility.Visible;
                }
            });

        }

        /// <summary>
        /// The button to place an outgoing call.
        /// </summary>
        private async void CallButton_Click(object sender, RoutedEventArgs e)
        {
            string callDestination = null;

            callDestination = TypedCallNumber;// "6932204045";// m_uriEntryTextBox.Text;

            SetStatusText(m_signallingStatus, $"calling {callDestination}.");

            m_callButton.Visibility = Visibility.Collapsed;
            m_cancelButton.Visibility = Visibility.Visible;
            m_byeButton.Visibility = Visibility.Collapsed;

            // Start SIP call.
            await SIPClient.Call(callDestination);
        }

        /// <summary>
        /// The button to cancel an outgoing call.
        /// </summary>
        private void CancelButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {

            SIPClient.Cancel();
            ResetToCallStartState(SIPClient);
            m_callButton.Visibility = Visibility.Visible;
            m_cancelButton.Visibility = Visibility.Collapsed;
            m_byeButton.Visibility = Visibility.Collapsed;

        }

        /// <summary>
        /// The button to hang up an outgoing call.
        /// </summary>
        private void ByeButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {

            SIPClient.Hangup();
            StopCallRinging();
            ResetToCallStartState(SIPClient);
            m_callButton.Visibility = Visibility.Visible;
            m_cancelButton.Visibility = Visibility.Collapsed;
            m_byeButton.Visibility = Visibility.Collapsed;

        }

        /// <summary>
        /// The button to answer an incoming call.
        /// </summary>
        private async void AnswerButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            StopCallRinging();

            await AnswerCallAsync(SIPClient);
        }

        /// <summary>
        /// Answer an incoming call on the SipClient
        /// </summary>
        /// <param name="client"></param>
        /// <returns></returns>
        private async Task AnswerCallAsync(SIPClient client)
        {
            bool result = await client.Answer();

            if (result)
            {
                SIPCallAnswered(client);
            }
            else
            {
                ResetToCallStartState(client);
            }
        }



        /// <summary>
        /// The button to reject an incoming call.
        /// </summary>
        private void RejectButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            StopCallRinging();
            SIPClient.Reject();
            ResetToCallStartState(SIPClient);

        }

        /// <summary>
        /// The button to redirect an incoming call.
        /// </summary>
        private void RedirectButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var client = SIPClient;
            //client.Redirect(m_uriEntryTextBox.Text);

        }

        /// <summary>
        /// The button to send a blind transfer request to the remote call party.
        /// </summary>
        private async void BlindTransferButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var client = SIPClient;//


            EnterTransferToNumberWin transferToNumberWin = new EnterTransferToNumberWin();

            transferToNumberWin.Owner = this;
            transferToNumberWin.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (transferToNumberWin.ShowDialog() == true)
            {



                bool wasAccepted = await client.BlindTransfer($"sip:{transferToNumberWin.TypedCallNumber}@{SIPSoftPhoneState.SIPServer}");//.BlindTransfer("sip:6932204045@demopbx2.vpbx2.yuboto.com:5060");

                if (wasAccepted)
                {
                    //TODO: We need to the end the call

                    ResetToCallStartState(client);
                }
                else
                {
                    SetStatusText(m_signallingStatus, "The remote call party did not accept the transfer request.");
                }
            }
        }

        /// <summary>
        /// The button to initiate an attended transfer request between the two in active calls.
        /// </summary>
        private async void AttendedTransferButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            //bool wasAccepted = await _sipClients[1].AttendedTransfer(_sipClients[0].Dialogue);

            //if (!wasAccepted)
            //{
            //    SetStatusText(m_signallingStatus, "The remote call party did not accept the transfer request.");
            //}
        }

        /// <summary>
        /// The remote call party put us on hold.
        /// </summary>
        private void RemotePutOnHold(SIPClient sipClient)
        {
            // We can't put them on hold if they've already put us on hold.
            SetStatusText(m_signallingStatus, "Put on hold by remote party.");
            Dispatcher.DoOnUIThread(() =>
            {
                m_holdButton.Visibility = Visibility.Collapsed;
            });
        }

        /// <summary>
        /// The remote call party has taken us off hold.
        /// </summary>
        private void RemoteTookOffHold(SIPClient sipClient)
        {
            SetStatusText(m_signallingStatus, "Taken off hold by remote party.");

            Dispatcher.DoOnUIThread(() =>
            {
                m_holdButton.Visibility = Visibility.Visible;
            });
        }

        /// <summary>
        /// We are putting the remote call party on hold.
        /// </summary>
        private async void HoldButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            SIPClient client = SIPClient;// (sender == m_holdButton) ? _sipClients[0] : _sipClients[1];
            m_holdButton.Visibility = Visibility.Collapsed;
            m_offHoldButton.Visibility = Visibility.Visible;
            //client.PutOnHold(_onHoldAudioScopeGL);
            await client.PutOnHold();
            //_sipClients[0].MediaSession.OnHoldAudioScopeSampleReady += _onHoldAudioScope.ProcessSample;

        }

        /// <summary>
        /// We are taking the remote call party off hold.
        /// </summary>
        private void OffHoldButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            SIPClient client = SIPClient;

            m_holdButton.Visibility = Visibility.Visible;
            m_offHoldButton.Visibility = Visibility.Collapsed;
            //_sipClients[0].MediaSession.OnHoldAudioScopeSampleReady -= _onHoldAudioScope.ProcessSample;
            client.TakeOffHold();
        }

        /// <summary>
        /// Set the text on one of the status text blocks. Status messages are used to indicate how the call is
        /// progressing or events related to it.
        /// </summary>
        private void SetStatusText(TextBlock textBlock, string text)
        {
            logger.LogDebug(text);
            Dispatcher.DoOnUIThread(() =>
            {
                textBlock.Text = text;
            });
        }

        /// <summary>
        /// Called when the active SIP client has a bitmap representing the remote video stream
        /// ready.
        /// </summary>
        /// <param name="sample">The bitmap sample in pixel format BGR24.</param>
        /// <param name="width">The bitmap width.</param>
        /// <param name="height">The bitmap height.</param>
        /// <param name="stride">The bitmap stride.</param>
        private void VideoSampleReady(byte[] sample, uint width, uint height, int stride, VideoPixelFormatsEnum pixelFormat, WriteableBitmap wBmp, System.Windows.Controls.Image dst)
        {
            if (sample != null && sample.Length > 0)
            {
                this.Dispatcher.BeginInvoke(new Action(() =>
                {
                    var bmpPixelFormat = PixelFormats.Bgr24;
                    switch (pixelFormat)
                    {
                        case VideoPixelFormatsEnum.Bgr:
                            bmpPixelFormat = PixelFormats.Bgr24;
                            break;
                        case VideoPixelFormatsEnum.Bgra:
                            bmpPixelFormat = PixelFormats.Bgra32;
                            break;
                        case VideoPixelFormatsEnum.Rgb:
                            bmpPixelFormat = PixelFormats.Rgb24;
                            break;
                        default:
                            bmpPixelFormat = PixelFormats.Bgr24;
                            break;
                    }

                    if (wBmp == null || wBmp.Width != width || wBmp.Height != height)
                    {
                        wBmp = new WriteableBitmap(
                            (int)width,
                            (int)height,
                            96,
                            96,
                            bmpPixelFormat,
                            null);

                        dst.Source = wBmp;
                    }

                    // Reserve the back buffer for updates.
                    wBmp.Lock();

                    Marshal.Copy(sample, 0, wBmp.BackBuffer, sample.Length);

                    // Specify the area of the bitmap that changed.
                    wBmp.AddDirtyRect(new Int32Rect(0, 0, (int)width, (int)height));

                    // Release the back buffer and make it available for display.
                    wBmp.Unlock();
                }), System.Windows.Threading.DispatcherPriority.Normal);
            }
        }

        /// <summary>
        /// When on a call key pad presses will send a DTMF RTP event to the remote
        /// call party.
        /// </summary>
        /// <param name="sender">The button that was pressed.</param>
        /// <param name="e"></param>
        private async void KeyPadButton_Click(object sender, RoutedEventArgs e)
        {
            Button keyButton = sender as Button;

            char keyPressed = (GetChildLabels(keyButton).FirstOrDefault().Content as string).ToCharArray()[0];



            SIPClient client = GetActiveCall();

            if (client == null)
            {
                if (keyPressed >= 48 && keyPressed <= 57)
                {
                    TypedCallNumber = TypedCallNumber + keyPressed;

                }
                if (keyPressed == 'C')
                    TypedCallNumber = "";


                SetStatusText(m_signallingStatus, $"Key pressed {keyPressed} but no active SIP client to send DTMF to.");
            }
            else
            {
                SetStatusText(m_signallingStatus, $"Key pressed {keyPressed}.");

                if (keyPressed >= 48 && keyPressed <= 57)
                {
                    TypedCallNumber = TypedCallNumber + keyPressed;
                    await client.SendDTMF((byte)(keyPressed - 48));
                }
                else if (keyPressed == '*')
                {
                    await client.SendDTMF((byte)10);
                }
                else if (keyPressed == '#')
                {
                    await client.SendDTMF((byte)11);
                }
            }
        }

        /// <summary>
        /// Attempts to find the first active call not on hold.
        /// </summary>
        /// <returns>An active SIP call or null if one is not available.</returns>
        private SIPClient GetActiveCall()
        {
            if (SIPClient?.IsCallActive == true && !SIPClient?.IsOnHold == true)
                return SIPClient;
            else
                return null;
        }

        /// <summary>
        /// Clicking the video image will bring it to the front.
        /// </summary>
        private void OnClickVideo(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender == _client0Video)
            {
                Panel.SetZIndex(_client0Video, ZINDEX_TOP);
                Panel.SetZIndex(_client1Video, ZINDEX_TOP - 1);
            }
            else
            {
                Panel.SetZIndex(_client0Video, ZINDEX_TOP - 1);
                Panel.SetZIndex(_client1Video, ZINDEX_TOP);
            }
        }

        /// <summary>
        /// Toggles the appearance of the keypad.
        /// </summary>
        private void ToggleKeyPad(object sender, RoutedEventArgs e)
        {
            if (_keypadGrid.Visibility == Visibility.Hidden)
            {
                _keypadGrid.Visibility = Visibility.Visible;
            }
            else
            {
                _keypadGrid.Visibility = Visibility.Hidden;
            }
        }
        bool initialized_already = false;
        internal async Task DispatchMessage(string message)
        {

            //if (InitTask != null)
            //{
            //    await InitTask;
            //}
            Dictionary<string, string> messageDictionary = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(message); ;

            string command = messageDictionary["Command"];
            // Process the command and data
            switch (command)
            {
                case "call":
                    {
                        if (messageDictionary.ContainsKey("Number"))
                        {
                            string number = messageDictionary["Number"];
                            CallNumber(number);
                            call_in_progress = false;
                        }
                        else
                            this.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                Show();
                            }));

                        break;
                    }
                case "hangup":
                    {

                        StopCallRinging();
                        if (call_in_progress)
                            SIPClient?.Hangup();
                        else
                            SIPClient?.Cancel();
                        // Handle COMMAND2
                        call_in_progress = false;

                        break;
                    }
                case "transfer":
                    {
                        string number = messageDictionary["Number"];
                        SIPClient?.BlindTransfer($"sip:{number}@{SIPSoftPhoneState.SIPServer}");


                        break;
                    }
                case "init":
                    {
                        if (!initialized_already)
                        {



                            //_sipTransportManager.SIPTransport= messageDictionary[]
                            m_sipUsername = messageDictionary["SIPUsername"];
                            m_sipPassword = messageDictionary["SIPPassword"];
                            m_sipServer = messageDictionary["SIPServer"];
                            m_sipAuthUsername = messageDictionary["SIPAuthUsername"];

                            SIPSoftPhoneState.SIPUsername = m_sipUsername;
                            SIPSoftPhoneState.SIPPassword = m_sipPassword;
                            SIPSoftPhoneState.SIPServer = m_sipServer;
                            SIPSoftPhoneState.SIPAuthUsername = m_sipAuthUsername;

                            //SIPSoftPhoneState.SIPFromName = m_sipUsername;

                            await Initialize();
                        }

                        initialized_already = true;
                        break;
                    }


                // Add more cases for other commands
                default:
                    // Unknown command
                    break;
            }
        }

        private void SendBackBtn_Click(object sender, RoutedEventArgs e)
        {
            //AnswerButton_Click
            //Dictionary<string, string> messageDictionary = new Dictionary<string, string>();
            //messageDictionary["Answer"] = true.ToString();
            //var message = Newtonsoft.Json.JsonConvert.SerializeObject(messageDictionary);
            //byte[] response = Encoding.UTF8.GetBytes($"{message}");
            //TcpServer.ActiveStream?.Write(response, 0, response.Length);
            //Close();

        }


        private async Task CallNumber(string data)
        {
            this.Topmost = true;
            string callDestination = null;
            callDestination = data;// "6932204045";// m_uriEntryTextBox.Text;

            SetStatusText(m_signallingStatus, $"calling {callDestination}.");

            m_callButton.Visibility = Visibility.Collapsed;
            m_cancelButton.Visibility = Visibility.Visible;
            m_byeButton.Visibility = Visibility.Collapsed;



            // Start SIP call.
            await SIPClient.Call(callDestination);

        }

        public static List<Label> GetChildLabels(DependencyObject parent)
        {
            var labels = new List<Label>();
            if (parent == null) return labels;

            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is Label label)
                {
                    labels.Add(label);
                }
                labels.AddRange(GetChildLabels(child));
            }
            return labels;
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {


            var kc = new System.Windows.Input.KeyConverter();
            string chars = kc.ConvertToString(e.Key);


            if (chars.Length > 0 && (int)chars.Last() >= 48 && (int)chars.Last() <= 57)
            {
                int num = (int)chars.Last() - 48;
                TypedCallNumber = TypedCallNumber + num.ToString();

            }
        }




        //private void AudioScopeInitialized0(object sender, OpenGLEventArgs args)
        //{
        //    if (m_useAudioScope)
        //    {
        //        _audioScope0 = new AudioScope.AudioScope();
        //        _audioScope0.InitAudio(AudioScope.AudioSourceEnum.External);
        //        _audioScopeGL0 = new AudioScope.AudioScopeOpenGL(_audioScope0);
        //        _audioScopeGL0.Initialise(args.OpenGL);
        //    }
        //}

        //private void AudioScopeInitialized1(object sender, OpenGLEventArgs args)
        //{ }

        //private void AudioScopeDraw0(object sender, OpenGLEventArgs args)
        //{
        //    if (m_useAudioScope)
        //    {
        //        if (_sipClients?.Count > 0 && _sipClients[0].IsCallActive)
        //        {
        //            int width = Convert.ToInt32(this.AudioScope0.Width);
        //            int height = Convert.ToInt32(this.AudioScope0.Height);

        //            OpenGL gl = args.OpenGL;
        //            _audioScopeGL0.Draw(gl, width, height);
        //        }
        //    }
        //}

        //private void AudioScopeDraw1(object sender, OpenGLEventArgs args)
        //{ }

        //private void OnHoldAudioScopeInitialized(object sender, OpenGLEventArgs args)
        //{
        //    _onHoldAudioScope = new AudioScope.AudioScope();
        //    _onHoldAudioScope.InitAudio(AudioScope.AudioSourceEnum.External);
        //    //_onHoldAudioScope.InitAudio("media/Macroform_-_Simplicity.ulaw");
        //    _onHoldAudioScopeGL = new AudioScope.AudioScopeOpenGL(_onHoldAudioScope);
        //    _onHoldAudioScopeGL.Initialise(args.OpenGL);
        //    _onHoldAudioScope.Start();
        //}

        //private void OnHoldAudioScopeDraw(object sender, OpenGLEventArgs args)
        //{
        //    //if (_sipClients?.Count > 0 && _sipClients[0].IsOnHold)
        //    //{
        //    int width = Convert.ToInt32(this._onHoldAudioScopeControl.Width);
        //    int height = Convert.ToInt32(this._onHoldAudioScopeControl.Height);

        //    OpenGL gl = args.OpenGL;
        //    _onHoldAudioScopeGL.Draw(gl, width, height);
        //    //}
        //}
    }
}
