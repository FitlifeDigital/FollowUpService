using FollowUpService.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddHttpClient<IMemberServiceClient, MemberServiceClient>(client =>
{
    var baseUrl = builder.Configuration["MemberService:BaseUrl"] ?? "http://localhost:5057";
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddSingleton<IFollowUpStore, InMemoryFollowUpStore>();
builder.Services.AddHostedService<MemberInactiveConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "FollowUpService API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();