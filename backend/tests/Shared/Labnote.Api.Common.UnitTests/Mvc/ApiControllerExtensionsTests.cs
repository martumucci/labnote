using System.Text.Json;
using Labnote.Api.Common.Mvc;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Labnote.Api.Common.UnitTests.Mvc;

// Request and response bodies are (de)serialized here with the JSON options the controllers are given,
// read from a container that is only built, never hosted.
public class ApiControllerExtensionsTests
{
    private static JsonOptions ControllerJsonOptions()
    {
        var services = new ServiceCollection();
        services.AddApiControllers();

        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<JsonOptions>>().Value;
    }

    private static T? Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, ControllerJsonOptions().JsonSerializerOptions);

    [Fact]
    public void AddApiControllers_EnumNamesInRequestJson_AreBound()
    {
        var request = Deserialize<UpdateResearchTaskRequest>(
            """{ "title": "Run assay", "status": "InProgress", "category": "Experiment" }""");

        Assert.NotNull(request);
        Assert.Equal(ResearchTaskStatus.InProgress, request.Status);
        Assert.Equal(ResearchTaskCategory.Experiment, request.Category);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("\"2\"")]
    [InlineData("\"NotAStatus\"")]
    public void AddApiControllers_EnumInRequestJsonSentAsNumberOrUnknownName_IsRejected(string status)
    {
        var json = $$"""{ "title": "Run assay", "status": {{status}}, "category": "Experiment" }""";

        Assert.Throws<JsonException>(() => Deserialize<UpdateResearchTaskRequest>(json));
    }

    [Fact]
    public void AddApiControllers_EnumsInResponseJson_AreWrittenAsNames()
    {
        var response = new ResearchTaskResponse(
            Guid.NewGuid(),
            "Run assay",
            Description: null,
            ResearchTaskStatus.InProgress,
            ResearchTaskCategory.Experiment,
            DueDate: null,
            DateTimeOffset.UnixEpoch,
            UpdatedAt: null);

        var json = JsonSerializer.Serialize(response, ControllerJsonOptions().JsonSerializerOptions);

        using var document = JsonDocument.Parse(json);
        Assert.Equal("InProgress", document.RootElement.GetProperty("status").GetString());
        Assert.Equal("Experiment", document.RootElement.GetProperty("category").GetString());
    }

    [Fact]
    public void AddApiControllers_MalformedRequestJson_ParserMessagesAreNotSentToCaller()
    {
        Assert.False(ControllerJsonOptions().AllowInputFormatterExceptionMessages);
    }
}
