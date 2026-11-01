using Azure.Identity;
using Microsoft.Graph.Models;
using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    public class GraphHandler
    {
        public GraphServiceClient GraphClient
        { get; set; }
        public GraphHandler(string tenantID, string clientID, string clientSecret)
        {
            GraphClient = CreateGraphClient(tenantID, clientID, clientSecret);
        }

        public GraphServiceClient CreateGraphClient(string tenantID, string clientId, string clientSecret)
        {
            var options = new TokenCredentialOptions
            {
                AuthorityHost = AzureAuthorityHosts.AzurePublicCloud
            };
            var clientSecretCredential = new ClientSecretCredential(tenantID, clientId, clientSecret, options);
            var scopes = new[] { "https://graph.microsoft.com/.default" };
            return new GraphServiceClient(clientSecretCredential, scopes);

        }
        public async Task<User> GetUser(string userPrincipalName)
        {
            return await GraphClient.Users[userPrincipalName].GetAsync();
        }

    }
}
