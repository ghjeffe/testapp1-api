using System.Text.Json;
using LocalHelloApp.Models;

namespace LocalHelloApp.Tests;

public class GreetingResponseTests
{
    [Fact]
    public void SerializesMessageUsingApiJsonShape()
    {
        var response = new GreetingResponse("Hello, Ada!");
        var json = JsonSerializer.Serialize(
            response,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal("""{"message":"Hello, Ada!"}""", json);
    }
}
