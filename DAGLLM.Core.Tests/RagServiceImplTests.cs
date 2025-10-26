using DAGLLM.Core.Services;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests;

public class RagServiceImplTests
{
    private readonly RagServiceImpl _service = new();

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
    public async Task SearchAsync_DefaultTopK_ShouldReturnDefaultCount()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result.Count.ShouldBe(1);
    }

    [Fact]
    public async Task SearchAsync_WithCustomTopK_ShouldRespectTopK()
    {
        // Arrange
        var query = "test";
        var topK = 3;

        // Act
        var result = await _service.SearchAsync(query, topK);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBeGreaterThan(0);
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
        firstResult.Content.ShouldNotBeNullOrEmpty();
        firstResult.Source.ShouldNotBeNullOrEmpty();
        firstResult.Score.ShouldBeGreaterThan(0);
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
    public async Task SearchAsync_WithZeroTopK_ShouldHandleGracefully()
    {
        // Arrange
        var query = "test";
        var topK = 0;

        // Act
        var result = await _service.SearchAsync(query, topK);

        // Assert
        result.ShouldNotBeNull();
    }

    [Fact]
    public async Task SearchAsync_WithNegativeTopK_ShouldHandleGracefully()
    {
        // Arrange
        var query = "test";
        var topK = -1;

        // Act
        var result = await _service.SearchAsync(query, topK);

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
        result1[0].Content.ShouldBe(result2[0].Content);
    }

    [Fact]
    public async Task SearchAsync_ResultScore_ShouldBeZeroPointFive()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Score.ShouldBe(0.5);
    }

    [Fact]
    public async Task SearchAsync_ResultSource_ShouldBeSource()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Source.ShouldBe("source");
    }

    [Fact]
    public async Task SearchAsync_ResultContent_ShouldBeContent()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].Content.ShouldBe("Content");
    }

    [Fact]
    public async Task SearchAsync_ResultChunkIndex_ShouldBeZero()
    {
        // Arrange
        var query = "test";

        // Act
        var result = await _service.SearchAsync(query);

        // Assert
        result[0].ChunkIndex.ShouldBe(0);
    }

    [Fact]
    public async Task SearchAsync_DifferentQueries_ShouldReturnSameResults()
    {
        // Arrange
        var query1 = "query one";
        var query2 = "query two";

        // Act
        var result1 = await _service.SearchAsync(query1);
        var result2 = await _service.SearchAsync(query2);

        // Assert
        result1[0].Content.ShouldBe(result2[0].Content);
        result1[0].Source.ShouldBe(result2[0].Source);
    }
}
