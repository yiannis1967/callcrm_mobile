using System;

namespace SpeechTextTest
{
    using Microsoft.CognitiveServices.Speech;
    using Microsoft.CognitiveServices.Speech.Audio;
    using Microsoft.CognitiveServices.Speech.Transcription;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;

    class Program
    {
        // This example requires environment variables named "SPEECH_KEY" and "SPEECH_REGION"
        static string speechKey = "e16dce5bc6f1466fb5c8452ee3cecddf"; //Environment.GetEnvironmentVariable("SPEECH_KEY");
        static string speechRegion = "francecentral";// Environment.GetEnvironmentVariable("SPEECH_REGION");

        static void OutputSpeechRecognitionResult(SpeechRecognitionResult speechRecognitionResult)
        {
            switch (speechRecognitionResult.Reason)
            {
                case ResultReason.RecognizedSpeech:
                    Console.WriteLine($"RECOGNIZED: Text={speechRecognitionResult.Text}");
                    break;
                case ResultReason.NoMatch:
                    Console.WriteLine($"NOMATCH: Speech could not be recognized.");
                    break;
                case ResultReason.Canceled:
                    var cancellation = CancellationDetails.FromResult(speechRecognitionResult);
                    Console.WriteLine($"CANCELED: Reason={cancellation.Reason}");

                    if (cancellation.Reason == CancellationReason.Error)
                    {
                        Console.WriteLine($"CANCELED: ErrorCode={cancellation.ErrorCode}");
                        Console.WriteLine($"CANCELED: ErrorDetails={cancellation.ErrorDetails}");
                        Console.WriteLine($"CANCELED: Did you set the speech resource key and region values?");
                    }
                    break;
            }
        }

        //async static Task Main(string[] args)
        //{
        //    var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
        //    speechConfig.SpeechRecognitionLanguage = "el-GR";

        //    using var audioConfig = AudioConfig.FromWavFileInput(@"F:\SpeechTextTest\SpeechTextTest\Video-20240405_153812-Meeting-Recording.wav");
        //    using var speechRecognizer = new SpeechRecognizer(speechConfig, audioConfig);

        //    Console.WriteLine("Speak into your microphone.");
        //    string text = null;
        //    while (true)
        //    {
        //        var speechRecognitionResult = await speechRecognizer.RecognizeOnceAsync();
        //        text+=" "+speechRecognitionResult.Text;
        //        if (speechRecognitionResult.Reason==ResultReason.NoMatch)
        //            break;
        //    }
        //   // OutputSpeechRecognitionResult(speechRecognitionResult);


        //}


        static async Task Main(string[] args)
        {



            string audioFilePath = @"C:\Users\liakos\AppData\Local\arionsoftware\callcrm\30b3dfb0bac347f995383bff9aa02916.wav";
            string johnVoicPath = @"C:\Users\liakos\AppData\Local\arionsoftware\callcrm\john.wav";


            var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
            speechConfig.SpeechRecognitionLanguage = "el-GR";
            speechConfig.SetProperty("ConversationTranscription_SpeakerDiarizationEnabled", "true");

            var audioConfig = AudioConfig.FromWavFileInput(audioFilePath);
            var transcriber = new ConversationTranscriber(speechConfig, audioConfig);

            var transcriptResults = new List<ConversationTranscriptionResult>();

            transcriber.Transcribed += (s, e) =>
            {
                transcriptResults.Add(e.Result);
            };

            transcriber.Canceled += (s, e) =>
            {
                Console.WriteLine($"Canceled: {e.Reason}, {e.ErrorDetails}");
            };

            await transcriber.StartTranscribingAsync();
            Console.WriteLine("Transcribing...");
            await Task.Delay(TimeSpan.FromSeconds(30)); // ή όσο διαρκεί το αρχείο
            await transcriber.StopTranscribingAsync();
            Console.WriteLine("Transcription complete.");



            var grouped = GroupTranscriptBySpeakers(transcriptResults);

            foreach (var speaker in grouped.Keys)
            {
                Console.WriteLine($"\n--- {speaker} ---");
                foreach (var line in grouped[speaker])
                {
                    Console.WriteLine(line);
                }
            }

        }


        public static Dictionary<string, List<string>> GroupTranscriptBySpeakers(List<ConversationTranscriptionResult> results)
        {
            var speakerMap = new Dictionary<string, string>();
            var grouped = new Dictionary<string, List<string>>
    {
        { "Speaker A", new List<string>() },
        { "Speaker B", new List<string>() }
    };

            foreach (var result in results)
            {
                var rawId = result.SpeakerId ?? "Unknown";

                // Αν δεν έχουμε δει αυτόν τον ομιλητή, τον αντιστοιχούμε
                if (!speakerMap.ContainsKey(rawId))
                {
                    if (!speakerMap.ContainsValue("Speaker A"))
                        speakerMap[rawId] = "Speaker A";
                    else
                        speakerMap[rawId] = "Speaker B";
                }

                var label = speakerMap[rawId];
                grouped[label].Add(result.Text);
            }

            return grouped;
        }

    }
}
