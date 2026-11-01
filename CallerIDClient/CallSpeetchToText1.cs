using Azure;
using Azure.AI.OpenAI;



using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using NAudio.Wave;
using Newtonsoft.Json;
using OpenAI;
using OpenAI.Chat;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    public class CallSpeechToText
    {
        static string speechKey = "e16dce5bc6f1466fb5c8452ee3cecddf"; //Environment.GetEnvironmentVariable("SPEECH_KEY");
        static string speechRegion = "francecentral";// Environment.GetEnvironmentVariable("SPEECH_REGION");
        public static async Task<(string text, string summary, bool success)> GetTextFromWavFile(string wavFile)
        {
            if (SoftwareLock.Locker.CurrentAppLocker != null)
            {
                using (var wavReader = new NAudio.Wave.WaveFileReader(wavFile))
                {
                    var remainTimeTask = SipClientSettings.GetSpeechRecognitionTime();
                    //remainTimeTask.Wait();
                    //await remainTimeTask;

                    int remainSeconds = 0;
                    remainSeconds = await remainTimeTask;

                    if (wavReader.TotalTime.TotalSeconds > remainSeconds)

                        return ($"{Properties.Resource.TimeExceedingText} {TimeSpan.FromSeconds(remainSeconds).TotalMinutes} {Properties.Resource.MinutesText}", "", false);

                }



                try
                {


                    var config = Microsoft.CognitiveServices.Speech.SpeechConfig.FromSubscription(speechKey, speechRegion);
                    config.SpeechRecognitionLanguage = "el-GR"; // Greek language
                    var audioInput = Microsoft.CognitiveServices.Speech.Audio.AudioConfig.FromWavFileInput(wavFile);

                    var recognizer = new Microsoft.CognitiveServices.Speech.SpeechRecognizer(config, audioInput);
                    var result = await recognizer.RecognizeOnceAsync();
                    if (result.Reason == Microsoft.CognitiveServices.Speech.ResultReason.RecognizedSpeech)
                    {
                        string text = result.Text;
                        var (summary, tokens) = await SummarizeTranscriptAsync(text, SipClientSettings.Current.SummaryAI);
                        //summTask.Wait();
                        //// Simple summary: first 10 words
                        //string summary = summTask.Result.summary;

                        string deviceID = SoftwareLock.Locker.GetWebDeviceID();
                        string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;

                        var speechRecognitionDataTask = ValidateSpeechRecognitionDataAsync(new SpeechRecognitionData()
                        {
                            SpeechRecognitionText = text,
                            SpeechRecognitionSummary = summary,
                            //UsedTimeInSeconds = (int)result.Duration.TotalSeconds
                            UsedTimeInSeconds = (int)new WaveFileReader(wavFile).TotalTime.TotalSeconds
                        }, deviceID, appID);
                        //speechRecognitionDataTask.Wait();
                        var speechRecognitionData = await speechRecognitionDataTask;


                        return (speechRecognitionData.SpeechRecognitionText, speechRecognitionData.SpeechRecognitionSummary, true);
                    }
                    else if (result.Reason == Microsoft.CognitiveServices.Speech.ResultReason.NoMatch)
                    {
                        return ($"{Properties.Resource.NoSpeechDetectedText}", "", false);
                    }
                    else if (result.Reason == Microsoft.CognitiveServices.Speech.ResultReason.Canceled)
                    {
                        var cancellation = Microsoft.CognitiveServices.Speech.CancellationDetails.FromResult(result);
                        return ($"CANCELED: Reason={cancellation.Reason}", "", false);
                    }
                    return ("Unknown error.", "", false);
                }
                catch (Exception ex)
                {
                    return ($"Exception: {ex.Message}", "", false);
                }
            }
            else
            {
                return ("Software is not activated.", "", false);
            }
        }



        public static async Task<(string text, string summary, double consumingTime, bool success)> GetTextSummary(string conversationText, double consumingTime)
        {


            if (SoftwareLock.Locker.CurrentAppLocker != null)
            {

                string text = conversationText;

                var (summary, tokens) = await SummarizeTranscriptAsync(text, SipClientSettings.Current.SummaryAI);
                //summTask.Wait();
                // Simple summary: first 10 words
                //string summary = summTask.Result.summary;
                //consumingTime += (summTask.Result.totalTokenCount / 200) * 60;
                consumingTime += (tokens / 200) * 60;

                string deviceID = SoftwareLock.Locker.GetWebDeviceID();
                string appID = SoftwareLock.Locker.CurrentAppLocker.AppID;

                var speechRecognitionDataTask = ValidateSpeechRecognitionDataAsync(new SpeechRecognitionData()
                {
                    SpeechRecognitionText = text,
                    SpeechRecognitionSummary = summary,
                    UsedTimeInSeconds = (int)consumingTime
                }, deviceID, appID);
                //speechRecognitionDataTask.Wait();
                var speechRecognitionData = await speechRecognitionDataTask;


                SipClientSettings.Current.SetSpeechTime(speechRecognitionData.RemainingSpeechRecognitionTime);



                return (speechRecognitionData.SpeechRecognitionText, speechRecognitionData.SpeechRecognitionSummary, consumingTime, true);
            }
            return (null, null, 0, false);
        }
        private static readonly HttpClient httpClient = new HttpClient();

        public static async Task<SpeechRecognitionData> ValidateSpeechRecognitionDataAsync(SpeechRecognitionData data, string deviceID, string appID)
        {


#if _DEBUG
            string url = $"http://localhost/ArionApplicationsStore/api/ArionAppActivation/ValidateSpeechRecognitionData?deviceID={deviceID}&appID={appID}";
#else
            string url = $"https://arionapplicationsstore.azurewebsites.net/api/ArionAppActivation/ValidateSpeechRecognitionData?deviceID={deviceID}&appID={appID}";
#endif


            //var _httpClient = new HttpClient();
            string json = JsonConvert.SerializeObject(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            string responseJson = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<SpeechRecognitionData>(responseJson);
        }



        static Uri endpoint = new Uri("https://arionaiagent.openai.azure.com/");
        static string deploymentName = "gpt4o-mini";
        static string apiKey = "6hLogUQPyeFQdKORwDnDSLfXUiTQ45v5e7aDI9uwPDasTtAjFVV9JQQJ99BHAC5RqLJXJ3w3AAABACOGqoJ2";


        public static async Task<(string summary, int totalTokenCount)>
          SummarizeTranscriptAsync(string input, string commandToAI)
        {
            if (string.IsNullOrWhiteSpace(input))
                return ("", 0);

            // This is the ONLY client available in v2.x for .NET Framework
            var client = new OpenAIClient(
                endpoint,
                new AzureKeyCredential(apiKey));

            // This is the correct options class for .NET Framework
            var options = new ChatCompletionsOptions
            {
                Temperature = 0.7f,
                MaxOutputTokenCount = 1024,
                TopP = 1.0f
            };

            // This is the only message format supported for .NET Framework
            options.Messages.Add(new ChatMessage("system", commandToAI));
            options.Messages.Add(new ChatMessage("user", input));

            // This is the only supported call for .NET Framework
            var response =
                await client.GetChatCompletionsAsync(deploymentName, options);

            string summary = response.Value.Choices[0].Message.Content;
            int tokens = response.Value.Usage.TotalTokens;

            return (summary, tokens);
        }





    }

    public class SpeechRecognitionData
    {
        public string SpeechRecognitionText { get; set; }
        public string SpeechRecognitionSummary { get; set; }
        public int UsedTimeInSeconds { get; set; }
        public int RemainingSpeechRecognitionTime { get; set; }
    }


}
