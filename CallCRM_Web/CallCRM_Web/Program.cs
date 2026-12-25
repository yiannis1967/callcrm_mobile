using CallCRM_Web.Components;
using CallCRM_Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add Blazor services
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Register CallCRM database
//var connectionString = builder.Configuration.GetConnectionString("CallCRM") ?? throw new InvalidOperationException("CallCRM connection string not found.");

var configurationService = new CallCRMConfigurationService(new HttpClient());

var config = await configurationService.LoadAsync("https://asfameazure.blob.core.windows.net/callcrm/clients/callcrm_azure_config.xml");
builder.Services.AddSingleton(config);

var sqlBuilder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
{
    DataSource = config.Database.Server,
    UserID = config.Database.User,
    Password = config.Database.Password,
    InitialCatalog = config.Database.Database,
    Encrypt = config.Database.Encrypt,
    TrustServerCertificate = config.Database.TrustServerCertificate,
    ConnectTimeout = 10
};

// Use SQL authentication for your existing local database.
sqlBuilder.IntegratedSecurity = false;
//sqlBuilder.UserID = config.Database.User;

//sqlBuilder.Password = builder.Configuration["CallCRM:SqlPassword"] ?? throw new InvalidOperationException("SQL password is not configured.");

var connectionString = sqlBuilder.ConnectionString;

builder.Services.AddDbContextFactory<CallCRMDbContext>(
    options =>
    {
        options.UseSqlServer(connectionString);
    });

builder.Services.AddSingleton<CallCRMConfigurationWriter>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    var connectionString = configuration["AzureStorage:ConnectionString"];

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Azure Storage connection string is missing.");
    }

    return new CallCRMConfigurationWriter(connectionString);
});

var app = builder.Build();

// Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();