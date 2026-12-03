using System.Globalization;
using System.Text.Json;
using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Types;

var port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var configuredPort)
    ? configuredPort
    : 3001;

using var server = WireMockServer.Start(port);

server
    .Given(Request.Create().WithPath("/convert").UsingGet())
    .RespondWith(Response.Create().WithCallback(ConvertTemperature));

server
    .Given(Request.Create().WithPath("/convert").WithParam("celsius", "666").UsingGet())
    .RespondWith(Response.Create().WithDelay(TimeSpan.FromSeconds(5)).WithHeader("Content-Type", "application/json").WithStatusCode(503).WithBodyAsJson(new { error = "Service Unavailable" }));

server
    .Given(Request.Create().WithPath("/convert").UsingDelete())
    .RespondWith(Response.Create().WithCallback(request => CreateBadRequestResponse("DELETE is niet toegestaan op dit endpoint.")));

Console.WriteLine($"Fahrenheit mock draait op {server.Url}.");
Console.WriteLine("Stop met Ctrl+C.");

await Task.Delay(Timeout.InfiniteTimeSpan);

static IResponseMessage ConvertTemperature(IRequestMessage request)
{
    var query = ParseQuery(request.Url);
    var suppliedUnits = TemperatureData.Units.Where(query.ContainsKey).ToArray();

    if (suppliedUnits.Length != 1)
    {
        return CreateBadRequestResponse("Geef precies een temperatuur mee: kelvin, celsius of fahrenheit.");
    }

    var unit = suppliedUnits[0];
    var rawValues = query[unit];
    if (rawValues.Count != 1)
    {
        return CreateBadRequestResponse($"Gebruik maar een waarde voor {unit}.");
    }

    if (!double.TryParse(rawValues[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        || !double.IsFinite(value))
    {
        return CreateBadRequestResponse($"{unit} moet een geldig getal zijn.");
    }

    if (value < TemperatureData.AbsoluteZero[unit])
    {
        return CreateBadRequestResponse($"{unit} mag niet lager zijn dan het absolute nulpunt.");
    }

    if (value > 200000)
    {
        return CreateBadRequestResponse("Temperature must not exceed 200000 degrees.");
    }

    var celsius = unit switch
    {
        "kelvin" => value - 273.15,
        "fahrenheit" => (value - 32) * 5 / 9,
        _ => value
    };

    var response = CreateJsonResponse(200, new
    {
        kelvin = Round(celsius + 273.15),
        celsius = Round(celsius),
        fahrenheit = Round(celsius * 9 / 5 + 32)
    });

    return response;
}

static Dictionary<string, List<string>> ParseQuery(string url)
{
    var query = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    var queryStart = url.IndexOf('?', StringComparison.Ordinal);
    if (queryStart < 0)
    {
        return query;
    }

    foreach (var pair in url[(queryStart + 1)..].Split('&', StringSplitOptions.None))
    {
        var separator = pair.IndexOf('=');
        var key = Uri.UnescapeDataString((separator < 0 ? pair : pair[..separator]).Replace('+', ' '));
        var value = Uri.UnescapeDataString((separator < 0 ? string.Empty : pair[(separator + 1)..]).Replace('+', ' '));

        if (!query.TryGetValue(key, out var values))
        {
            values = [];
            query[key] = values;
        }

        values.Add(value);
    }

    return query;
}

static IResponseMessage CreateBadRequestResponse(string error) => CreateJsonResponse(400, new { error });

static IResponseMessage CreateJsonResponse(int statusCode, object body) => new ResponseMessage
{
    StatusCode = statusCode,
    Headers = new Dictionary<string, WireMockList<string>>
    {
        ["Content-Type"] = new WireMockList<string> { "application/json; charset=utf-8" }
    },
    BodyDestination = JsonSerializer.Serialize(body),
    BodyData = new WireMock.Util.BodyData
    {
        BodyAsJson = body,
        BodyAsString = JsonSerializer.Serialize(body),
        DetectedBodyType = BodyType.Json
    }
};

static double Round(double value) => Math.Round(value + double.Epsilon, 2, MidpointRounding.AwayFromZero);

static class TemperatureData
{
    public static readonly string[] Units = ["kelvin", "celsius", "fahrenheit"];

    public static readonly IReadOnlyDictionary<string, double> AbsoluteZero = new Dictionary<string, double>
    {
        ["kelvin"] = 0,
        ["celsius"] = -273.15,
        ["fahrenheit"] = -459.67
    };
}
