using SupportRoadmap;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = "frontend"
});
builder.Services.AddControllers();
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "SupportRoadmap.Questionnaire";
    options.IdleTimeout = TimeSpan.FromDays(14);
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<QuestionnaireValidator>();
builder.Services.AddSingleton<InMemoryQuestionnaireRepository>();
builder.Services.AddSingleton<RoadmapRuleRepository>();
builder.Services.AddSingleton<RoadmapService>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSession();
app.MapControllers();
app.MapFallbackToFile("/questionnaire", "index.html");
app.MapFallbackToFile("/roadmap", "index.html");
app.Run();
