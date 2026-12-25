using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Data;
using TeamTasks.Api.Errors;
using TeamTasks.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<SubtaskService>();
builder.Services.AddScoped<TaskStatusService>();
builder.Services.AddScoped<TaskRules>();
builder.Services.AddScoped<WorkloadReportService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TeamCalendar>();

builder.Services.AddControllers(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        var messages = options.ModelBindingMessageProvider;
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"'{value}' geçerli bir değer değil.");
        messages.SetValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
    })
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ValidationProblem.Create)
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context => DefaultProblem.Describe(context.ProblemDetails));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Ekip Görev API'si", Version = "v1" });
    options.AddSecurityDefinition("userId", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = CurrentUserMiddleware.HeaderName,
        Description = "İsteği yapan kullanıcı: 1 Ayşe (yönetici), 2 Mehmet, 3 Zeynep, 4 Can"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("userId", document)] = []
    });
});

var app = builder.Build();

// Projeyi ilk kez çalıştıran kişi ayrıca bir veritabanı komutu çalıştırmasın.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (args.Contains("ornek-veri"))
    {
        await SampleData.AddAsync(db);
        Console.WriteLine($"{SampleData.TaskCount} örnek görev eklendi.");
        return;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    api => api.UseMiddleware<CurrentUserMiddleware>());

app.MapControllers();

app.Run();
