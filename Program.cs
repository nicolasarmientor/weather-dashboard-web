using Newtonsoft.Json.Linq;
using DotNetEnv;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

Env.Load();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/weather", async (HttpContext context) =>
{
    var query = context.Request.Query;
    string city = query["city"].ToString().Trim();
    string state = query["state"].ToString().Trim();
    string country = query["country"].ToString().Trim();

    city = city.ToLower();
    state = state.ToLower();
    country = country.ToLower();

    string apiKey = Environment.GetEnvironmentVariable("OPEN_WEATHER_API_KEY");
    if (string.IsNullOrEmpty(apiKey))
        return Results.Problem("API key not found. Please set OPEN_WEATHER_API_KEY in your .env file.");

    string locationQuery = city;
    if (!string.IsNullOrWhiteSpace(state)) locationQuery += $",{state}";
    if (!string.IsNullOrWhiteSpace(country)) locationQuery += $",{country}";

    using HttpClient client = new();
    try
    {
        string geoUrl = $"http://api.openweathermap.org/geo/1.0/direct?q={locationQuery}&limit=1&appid={apiKey}";
        string geoResponse = await client.GetStringAsync(geoUrl);
        JArray geoData = JArray.Parse(geoResponse);

        if (geoData.Count == 0)
            return Results.BadRequest(new { error = "Location not found" });

        double lat = (double)geoData[0]["lat"];
        double lon = (double)geoData[0]["lon"];
        string countryFound = (string)geoData[0]["country"];

        string weatherUrl = $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={apiKey}&units=imperial";
        string weatherResponse = await client.GetStringAsync(weatherUrl);
        JObject weatherData = JObject.Parse(weatherResponse);

        TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;
        string formattedCity = textInfo.ToTitleCase(city.ToLower());
        string formattedDescription = textInfo.ToTitleCase(((string)weatherData["weather"][0]["description"]).ToLower());

        return Results.Ok(new
        {
            city = (string)geoData[0]["name"],
            country = countryFound.ToUpper(),
            formattedDescription,
            temp = (double)weatherData["main"]["temp"],
            feelsLike = (double)weatherData["main"]["feels_like"],
            humidity = (int)weatherData["main"]["humidity"],
            windSpeed = (double)weatherData["wind"]["speed"]
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.Run();