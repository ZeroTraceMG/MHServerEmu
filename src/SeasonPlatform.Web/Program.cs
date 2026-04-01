using SeasonPlatform.Web.Configuration;
using SeasonPlatform.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PublicWebsiteOptions>(builder.Configuration.GetSection(PublicWebsiteOptions.SectionName));
builder.Services.AddRazorPages();
builder.Services.AddResponseCompression();
builder.Services.AddHealthChecks();
builder.Services.AddHttpClient<RegistrationApiClient>();
builder.Services.AddHttpClient<LeaderboardApiClient>();
builder.Services.AddHttpClient<SeasonsApiClient>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapRazorPages();

app.Run();
