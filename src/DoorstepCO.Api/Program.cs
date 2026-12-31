using System.Text.Json.Serialization;
using DoorstepCO.Api;
using DoorstepCO.Api.Batch;
using DoorstepCO.Api.Localities;
using DoorstepCO.Core;
using DoorstepCO.Core.Localities;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

var plates = new PlateDatabase(
    app.Configuration["Plates:Path"] ?? Path.Combine(AppContext.BaseDirectory, "Data", "placas.db"));

// Off by default: the list holds real customer addresses, so only the local launch profile turns it on.
var verifiedAddresses = app.Configuration.GetValue<bool>("VerifiedAddresses:Enabled")
    ? new VerifiedAddressStore(app.Configuration["VerifiedAddresses:Path"] ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DoorstepCO",
        "verified-addresses.csv"))
    : null;

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { Status = "ok" }))
    .WithName("GetHealth")
    .WithTags("Health");

app.MapPost("/normalize", (NormalizeRequest request) =>
        request.Address is null
            ? Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(NormalizeRequest.Address)] = ["The address is required."],
            })
            : Results.Ok(AddressValidator.Validate(request.Address)))
    .WithName("Normalize")
    .WithTags("Normalize")
    .Produces<ValidationResult>()
    .ProducesValidationProblem();

app.MapPost("/normalize/batch", (IFormFile file, CancellationToken cancellationToken) =>
        ProcessFile(file, () => NormalizeProcess.Instance, cancellationToken))
    .WithName("NormalizeBatch")
    .WithTags("Normalize")
    .WithDescription("Upload a .csv or .xlsx file with a DIRECCION column; returns the same file with "
        + "NORMALIZADA, CONFIANZA and PROBLEMAS columns appended.")
    .DisableAntiforgery()
    .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
    .ProducesProblem(StatusCodes.Status400BadRequest);

app.MapPost("/localities", (LocalityRequest request) => ApiErrors.Handle(() =>
    {
        var result = CreateReviewer().Review(request.Address, request.Locality);
        return Results.Ok(new LocalityResponse(
            result.Correction is { } correction ? LocalityNames.For(correction) : null, result.Alert));
    }))
    .WithName("ReviewLocality")
    .WithTags("Localities")
    .Produces<LocalityResponse>();

app.MapPost("/localities/batch", (IFormFile file, CancellationToken cancellationToken) =>
        ProcessFile(file, () => LocalityProcess.Create(CreateReviewer()), cancellationToken))
    .WithName("ReviewLocalitiesBatch")
    .WithTags("Localities")
    .WithDescription("Upload a .csv or .xlsx file with DIRECCION and, optionally, LOCALIDAD columns; returns the "
        + "same file with ARREGLO and ALERTAS columns appended, or LOCALIDAD and ALERTAS when LOCALIDAD was missing.")
    .DisableAntiforgery()
    .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
    .ProducesProblem(StatusCodes.Status400BadRequest);

app.MapGet("/features", () => Results.Ok(new { VerifiedAddresses = verifiedAddresses is not null }))
    .WithName("GetFeatures")
    .WithTags("Health");

if (verifiedAddresses is not null)
{
    app.MapVerifiedAddresses(verifiedAddresses);
}

app.Run();

LocalityReviewer CreateReviewer() =>
    new(
        plates.FindPlates,
        plates.FindBlocks,
        verifiedAddresses is null ? null : new VerifiedAddresses(verifiedAddresses.Load()));

static Task<IResult> ProcessFile(
    IFormFile file, Func<BatchProcess> createProcess, CancellationToken cancellationToken) =>
    ApiErrors.HandleAsync(async () =>
    {
        var content = await BatchFile.ReadUploadAsync(file, cancellationToken);
        var result = BatchFile.Process(file.FileName, content, createProcess());
        return Results.File(result.Content, result.ContentType, result.FileName);
    });

/// <summary>
/// Entry point of the API. Declared as a public partial class so integration tests can reference it.
/// </summary>
public partial class Program;
