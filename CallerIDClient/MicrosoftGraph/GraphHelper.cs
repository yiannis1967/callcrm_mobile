// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using Azure.Core;
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Me.SendMail;
using System.Threading.Tasks;
using CallerIDClient;
using System;
using System.Threading;

namespace MicrosoftGraph
{
    public class GraphHelper
    {
        // <UserAuthConfigSnippet>
        // Settings object
        private static SipClientSettings _settings;
        // User auth token credential
        private static DeviceCodeCredential _deviceCodeCredential;
        // Client configured with user authentication
        public static GraphServiceClient _userClient;

        public static void InitializeGraphForUserAuth(SipClientSettings settings, Func<DeviceCodeInfo, CancellationToken, Task> deviceCodePrompt)
        {
            _settings = settings;


            var options = new DeviceCodeCredentialOptions
            {
                ClientId = settings.ClientId,
                TenantId = settings.TenantId,
                DeviceCodeCallback = deviceCodePrompt,
            };
            string[] graphUserScopes = new string[] { "user.read", "mail.read", "mail.send", "Calendars.ReadWrite" };
            _deviceCodeCredential = new DeviceCodeCredential(options);

            _userClient = new GraphServiceClient(_deviceCodeCredential, graphUserScopes);


        }
        // </UserAuthConfigSnippet>

        // <GetUserTokenSnippet>
        public static async Task<string> GetUserTokenAsync()
        {
            // Ensure credential isn't null
            _ = _deviceCodeCredential ??
                throw new System.NullReferenceException("Graph has not been initialized for user auth");

            // Ensure scopes isn't null


            string[] graphUserScopes = new string[] { "user.read", "mail.read", "mail.send", "Calendars.ReadWrite" };
            // Request token with given scopes
            var context = new TokenRequestContext(graphUserScopes);
            var response = await _deviceCodeCredential.GetTokenAsync(context);
            return response.Token;
        }
        // </GetUserTokenSnippet>

        // <GetUserSnippet>
        public static Task<User> GetUserAsync()
        {
            // Ensure client isn't null
            _ = _userClient ??
                throw new System.NullReferenceException("Graph has not been initialized for user auth");

            return _userClient.Me.GetAsync((config) =>
            {
                // Only request specific properties
                config.QueryParameters.Select = new[] { "displayName", "mail", "userPrincipalName" };
            });
        }
        // </GetUserSnippet>

        // <GetInboxSnippet>
        public static Task<MessageCollectionResponse> GetInboxAsync()
        {
            // Ensure client isn't null
            _ = _userClient ??
                throw new System.NullReferenceException("Graph has not been initialized for user auth");

            return _userClient.Me
                // Only messages from Inbox folder
                .MailFolders["Inbox"]
                .Messages
                .GetAsync((config) =>
                {
                    // Only request specific properties
                    config.QueryParameters.Select = new[] { "from", "isRead", "receivedDateTime", "subject" };
                    // Get at most 25 results
                    config.QueryParameters.Top = 25;
                    // Sort by received time, newest first
                    config.QueryParameters.Orderby = new[] { "receivedDateTime DESC" };
                });
        }
        // </GetInboxSnippet>

        // <SendMailSnippet>
        public static async Task SendMailAsync(string subject, string body, string recipient)
        {
            // Ensure client isn't null
            _ = _userClient ??
                throw new System.NullReferenceException("Graph has not been initialized for user auth");

            // Create a new message
            var message = new Message
            {
                Subject = subject,
                Body = new ItemBody
                {
                    Content = body,
                    ContentType = BodyType.Text
                },
                ToRecipients = new System.Collections.Generic.List<Recipient>
            {
                new Recipient
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = recipient
                    }
                }
            }
            };

            // Send the message
            await _userClient.Me
                .SendMail
                .PostAsync(new SendMailPostRequestBody
                {
                    Message = message
                });
        }
        // </SendMailSnippet>

#pragma warning disable CS1998
        // <MakeGraphCallSnippet>
        // This function serves as a playground for testing Graph snippets
        // or other code
        public async static Task MakeGraphCallAsync()
        {



            var requestBody = new Event
            {
                Subject = "Let's go for lunch",
                Body = new ItemBody
                {
                    ContentType = BodyType.Html,
                    Content = "Does mid month work for you?",
                },
                Start = new DateTimeTimeZone
                {
                    DateTime = "2019-03-15T12:00:00",
                    TimeZone = "Pacific Standard Time",
                },
                End = new DateTimeTimeZone
                {
                    DateTime = "2019-03-15T14:00:00",
                    TimeZone = "Pacific Standard Time",
                },
                Location = new Location
                {
                    DisplayName = "Harry's Bar",
                },
                Attendees = new System.Collections.Generic.List<Attendee>
    {
        new Attendee
        {
            EmailAddress = new EmailAddress
            {
                Address = "adelev@contoso.com",
                Name = "Adele Vance",
            },
            Type = AttendeeType.Required,
        },
    },
                TransactionId = "7E163156-7762-4BEB-A1C6-729EA81755A7",
            };
            var a = await _userClient.Me.Calendars.GetAsync();
            // To initialize your GraphClient, see https://learn.microsoft.com/en-us/graph/sdks/create-client?from=snippets&tabs=csharp
            //var result = await _userClient.Me.Calendars["{calendar-id}"].Events.PostAsync(requestBody);



            // INSERT YOUR CODE HERE
        }
        // </MakeGraphCallSnippet>
    }

}