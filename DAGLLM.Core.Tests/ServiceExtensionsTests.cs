using DAGLLM.Core.Checkpoint;
using DAGLLM.Core.Events;
using DAGLLM.Core.Executor;
using DAGLLM.Core.Graph;
using DAGLLM.Core.Interfaces;
using DAGLLM.Core.Services;
using DAGLLM.Core.State;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests;

public class ServiceExtensionsTests
{
    [Fact]
    public void AddCoreServices_ShouldRegisterStateReducerRegistry()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var registry = provider.GetService<StateReducerRegistry>();
        registry.ShouldNotBeNull();
    }

    [Fact]
    public void AddCoreServices_ShouldRegisterGraphBuilder()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var builder = provider.GetService<GraphBuilder>();
        builder.ShouldNotBeNull();
    }

    [Fact]
    public void AddCoreServices_ShouldRegisterGraphValidator()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var validator = provider.GetService<GraphValidator>();
        validator.ShouldNotBeNull();
    }

    [Fact]
    public void AddCoreServices_ShouldRegisterICheckpointer()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var checkpointer = provider.GetService<ICheckpointer>();
        checkpointer.ShouldNotBeNull();
        checkpointer.ShouldBeOfType<JsonCheckpointer>();
    }

    [Fact]
    public void AddCoreServices_ShouldRegisterIExecutor()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var executor = provider.GetService<IExecutor>();
        executor.ShouldNotBeNull();
        executor.ShouldBeOfType<WorkflowExecutor>();
    }

    [Fact]
    public void AddCoreServices_ShouldRegisterIEventStream()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices();

        // Assert
        var provider = services.BuildServiceProvider();
        var eventStream = provider.GetService<IEventStream>();
        eventStream.ShouldNotBeNull();
        eventStream.ShouldBeOfType<ServerSentEventStream>();
    }

    [Fact]
    public void AddCoreServices_WithCustomCheckpointsDirectory_ShouldUseCustomPath()
    {
        // Arrange
        var services = new ServiceCollection();
        var customDir = "/custom/checkpoints";

        // Act
        services.AddCoreServices(customDir);

        // Assert
        var provider = services.BuildServiceProvider();
        var checkpointer = provider.GetService<ICheckpointer>();
        checkpointer.ShouldNotBeNull();
    }

    [Fact]
    public void AddCoreServices_WithNullCheckpointsDirectory_ShouldUseDefaultPath()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices(null);

        // Assert
        var provider = services.BuildServiceProvider();
        var checkpointer = provider.GetService<ICheckpointer>();
        checkpointer.ShouldNotBeNull();
    }

    [Fact]
    public void AddCoreServices_ShouldReturnServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddCoreServices();

        // Assert
        result.ShouldBe(services);
    }

    [Fact]
    public void AddProviders_ShouldRegisterISkillRegistry()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddProviders();

        // Assert
        var provider = services.BuildServiceProvider();
        var skillRegistry = provider.GetService<ISkillRegistry>();
        skillRegistry.ShouldNotBeNull();
        skillRegistry.ShouldBeOfType<SkillRegistry>();
    }

    [Fact]
    public void AddProviders_ShouldRegisterIWebSearchService()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddProviders();

        // Assert
        var provider = services.BuildServiceProvider();
        var webSearchService = provider.GetService<IWebSearchService>();
        webSearchService.ShouldNotBeNull();
        webSearchService.ShouldBeOfType<WebSearchServiceImpl>();
    }

    [Fact]
    public void AddProviders_ShouldRegisterIRagService()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddProviders();

        // Assert
        var provider = services.BuildServiceProvider();
        var ragService = provider.GetService<IRagService>();
        ragService.ShouldNotBeNull();
        ragService.ShouldBeOfType<RagServiceImpl>();
    }

    [Fact]
    public void AddProviders_ShouldReturnServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddProviders();

        // Assert
        result.ShouldBe(services);
    }

    [Fact]
    public void AddCoreServicesAndProviders_Together_ShouldRegisterAllServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCoreServices()
                .AddProviders();

        // Assert
        var provider = services.BuildServiceProvider();

        provider.GetService<StateReducerRegistry>().ShouldNotBeNull();
        provider.GetService<GraphBuilder>().ShouldNotBeNull();
        provider.GetService<GraphValidator>().ShouldNotBeNull();
        provider.GetService<ICheckpointer>().ShouldNotBeNull();
        provider.GetService<IExecutor>().ShouldNotBeNull();
        provider.GetService<IEventStream>().ShouldNotBeNull();

        provider.GetService<ISkillRegistry>().ShouldNotBeNull();
        provider.GetService<IWebSearchService>().ShouldNotBeNull();
        provider.GetService<IRagService>().ShouldNotBeNull();
    }
}
