using Azure;
using Azure.AI.OpenAI;
using Microsoft.CognitiveServices.Speech;
using OpenAI.Chat;
using System;
using System.ClientModel.Primitives;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace OpenAiDemo
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public MainWindow()
        {
            InitializeComponent();

            DataContext=this;
            RunSpeechToText();

        }
        public string Response { get; set; }

        public string SystemChatMessage { get; set; }

        bool Listen = false;
        public String ButtonLabel { get => Listen ? "Stop listen" : "Listen"; }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void ListenBtn_Click(object sender, RoutedEventArgs e)
        {
            Listen=!Listen;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ButtonLabel)));
        }

        public async void RunSpeechToText()
        {

            azureClient = new(endpoint, new AzureKeyCredential(apiKey));
            ChatClient = azureClient.GetChatClient(deploymentName);

            requestOptions = new ChatCompletionOptions()
            {
                MaxOutputTokenCount = 13107,
                Temperature = 1.0f,
                TopP = 1.0f,
                FrequencyPenalty = 0.0f,
                PresencePenalty = 0.0f,

            };



            Task.Run(async () =>
            {

                var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
                speechConfig.SpeechRecognitionLanguage = "el-GR"; // Greek language

                using var speechRecognizer = new SpeechRecognizer(speechConfig);
                
                

                string fullText = "";

                while (true)
                {
                    if (!Listen)
                    {
                        System.Threading.Thread.Sleep(2000);
                        continue;
                    }
                    var result = await speechRecognizer.RecognizeOnceAsync();
                    if (result.Reason == ResultReason.RecognizedSpeech)
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                            {
                                RecognizedText( result.Text+Environment.NewLine);

                            }));
                    }
                    else if (result.Reason == ResultReason.NoMatch)
                    {
#if DEBUG
                        Console.WriteLine("No speech recognized.");
#endif
                    }
                }
            });
        }

        private void RecognizedText(string text)
        {
            this.Response+=text;


            //3 και 5 πίσω 12.Επόμενο 22, φούρνο 26 πίσω.
            List<ChatMessage> messages = new List<ChatMessage>()
            {
                new SystemChatMessage(SystemChatMessage),
                new UserChatMessage(text)

            };

            var response = ChatClient.CompleteChat(messages, requestOptions);
            this.Response+=response.Value.Content[0].Text+Environment.NewLine;


            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Response)));
        }

        static Uri endpoint = new Uri("https://arionaiagent.openai.azure.com/");
        static string deploymentName = "gpt-4.1";
        static string apiKey = "6hLogUQPyeFQdKORwDnDSLfXUiTQ45v5e7aDI9uwPDasTtAjFVV9JQQJ99BHAC5RqLJXJ3w3AAABACOGqoJ2";


        // This example requires environment variables named "SPEECH_KEY" and "SPEECH_REGION"
        static string speechKey = "e16dce5bc6f1466fb5c8452ee3cecddf"; //Environment.GetEnvironmentVariable("SPEECH_KEY");
        static string speechRegion = "francecentral";// Environment.GetEnvironmentVariable("SPEECH_REGION");
        private AzureOpenAIClient azureClient;
        private ChatClient ChatClient;
        private ChatCompletionOptions requestOptions;

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            myTextBox.ScrollToEnd();
        }
    }
}