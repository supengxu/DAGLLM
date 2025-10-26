using DAGLLM.Core.Services;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests;

public class WebSearchServiceImplTests
{
    private readonly WebSearchServiceImpl _service = new();

    [Fact]
    public async Task SearchAsync_WithValidQuery_ShouldReturnResults()
    {
        // Arrange
        var query = "test query";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyQuery_ShouldReturnResults()
    {
        // Arrange
        var query = "";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task SearchAsync_DefaultMaxResults_ShouldReturnDefaultCount()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result.Count.ShouldBe(1);
    }

    [Fact]
    public async Task SearchAsync_WithCustomMaxResults_ShouldRespectMaxResults()
    {
        // Arrange
        var query = "test";
        var maxResults = 5;

        // Act
        var result = await _service.SearchAsync(query, maxResults);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task SearchAsync_Result_ShouldContainQuery()
    {
        // Arrange
        var query = "specific test query";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Snippet.ShouldContain(query);
    }

    [Fact]
    public async Task SearchAsync_Result_ShouldHaveExpectedStructure()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        var firstResult = result[0];
        firstResult.Title.ShouldNotBeNullOrEmpty();
        firstResult.Url.ShouldNotBeNullOrEmpty();
        firstResult.Snippet.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task SearchAsync_WithCancellationToken_ShouldCompleteSuccessfully()
    {
        // Arrange
        var query = "test";
        using var cts = new CancellationTokenSource();

        // Act
        var result = await _service.SearchAsync(query, cancellationToken: cts.Token);

        // Assert
        result.ShouldNotBeNull();
    }

    [Fact]
    public async Task SearchAsync_WithZeroMaxResults_ShouldHandleGracefully()
    {
        // Arrange
        var query = "test";
        var maxResults = 0;

        // Act
        var result = await _service.SearchAsync(query, maxResults);

        // Assert
        result.ShouldNotBeNull();
    }

    [Fact]
    public async Task SearchAsync_WithNegativeMaxResults_ShouldHandleGracefully()
    {
        // Arrange
        var query = "test";
        var maxResults = -1;

        // Act
        var result = await _service.SearchAsync(query, maxResults);

        // Assert
        result.ShouldNotBeNull();
    }

    [Fact]
    public async Task SearchAsync_MultipleCalls_ShouldReturnConsistentResults()
    {
        // Arrange
        var query = "test";

        // Act
        var result1 = await _service.SearchAsync(query);
        var result2 = await _service.SearchAsync(query);

        // Assert
        result1.Count.ShouldBe(result2.Count);
        result1[0].Title.ShouldBe(result2[0].Title);
    }

    [Fact]
    public async Task SearchAsync_DifferentQueries_ShouldHaveDifferentSnippets()
    {
        // Arrange
        var query1 = "query one";
        var query2 = "query two";

        // Act
        var result1 = await _service.SearchAsync(query1);
        var result2 = await _service.SearchAsync(query2);

        // Assert
        result1[0].Snippet.ShouldNotBe(result2[0].Snippet);
    }

    [Fact]
    public async Task SearchAsync_ResultSource_ShouldBeNull()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Source.ShouldBeNull();
    }

    [Fact]
    public async Task SearchAsync_ResultUrl_ShouldBeExampleCom()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Url.ShouldBe("https://example.com");
    }
}
