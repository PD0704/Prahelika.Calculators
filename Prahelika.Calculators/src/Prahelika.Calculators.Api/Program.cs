using Prahelika.Calculators.Api;
using Prahelika.Calculators.Api.Endpoints;
using Prahelika.Calculators.Core.Basic;
using Prahelika.Calculators.Core.Dates;
using Prahelika.Calculators.Core.Finance;
using Prahelika.Calculators.Core.Programmer;
using Prahelika.Calculators.Core.Statistics;
using Prahelika.Calculators.Core.Units;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Describe numbers as plain numbers in the API description, so Swagger UI's form accepts them.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());   // enums as names ("First"), not numbers
});

// Lets errors be written in the standard problem-details format.
builder.Services.AddProblemDetails();

// By default, bad input in development throws an exception. Return a normal 400 instead,
// so development and production behave the same.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

builder.Services.AddOpenApi();                                          // builds the API description
builder.Services.AddSingleton<IBasicCalculator, BasicCalculator>();     // dependency injection
builder.Services.AddSingleton<IFinanceCalculator, FinanceCalculator>(); // dependency injection
builder.Services.AddSingleton<ISavingsCalculator, SavingsCalculator>();           // dependency injection
builder.Services.AddSingleton<IGstSplitCalculator, GstSplitCalculator>();         // dependency injection
builder.Services.AddSingleton<IIncomeTaxCalculator, IncomeTaxCalculator>();       // dependency injection
builder.Services.AddSingleton<ILoanPlanner, LoanPlanner>();                       // dependency injection
builder.Services.AddSingleton<IStatisticsCalculator, StatisticsCalculator>();     // dependency injection
builder.Services.AddSingleton<IUnitConverter, UnitConverter>();                   // dependency injection
builder.Services.AddSingleton<IDateCalculator, DateCalculator>();                 // dependency injection
builder.Services.AddSingleton<IProgrammerCalculator, ProgrammerCalculator>();     // dependency injection
builder.Services.AddSingleton(TimeProvider.System);                               // the clock: tests replace it with a fixed one
builder.Services.AddApiHardening(builder.Configuration);   // health check, forwarded headers, logging, rate limiting

var app = builder.Build();
app.UseApiHardening();
app.UseExceptionHandler();      // an unexpected crash becomes a 500 problem response, not a stack trace
app.UseStatusCodePages();       // empty error responses (400, 404, 405) become problem responses

app.MapOpenApi();                                                       // serves /openapi/v1.json
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Prahelika.Calculators API v1");
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapHealthChecks("/health").ExcludeFromDescription();   // for Render and uptime checks
app.MapBasicEndpoints();
app.MapScientificEndpoints();
app.MapFinanceEndpoints();
app.MapLoanEndpoints();
app.MapStatisticsEndpoints();
app.MapUnitEndpoints();
app.MapDateEndpoints();
app.MapProgrammerEndpoints();

app.Run();


// Makes the Program class visible to the integration tests project.
public partial class Program { }