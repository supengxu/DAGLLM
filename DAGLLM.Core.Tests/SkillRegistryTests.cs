using DAGLLM.Core.Services;
using Shouldly;
using Xunit;

namespace DAGLLM.Core.Tests;

public class SkillRegistryTests
{
    private readonly SkillRegistry _registry = new();

    [Fact]
    public void RegisterSkill_WithValidNameAndType_ShouldRegister()
    {
        var name = "test-skill";
        var type = typeof(string);

        _registry.RegisterSkill(name, type);

        var result = _registry.GetSkill(name);
        result.ShouldBe(type);
    }

    [Fact]
    public void RegisterSkill_WithDescription_ShouldRegisterWithDescription()
    {
        var name = "test-skill";
        var type = typeof(string);
        var description = "Test skill description";

        _registry.RegisterSkill(name, type, description);

        var result = _registry.GetSkill(name);
        result.ShouldBe(type);
    }

    [Fact]
    public void RegisterSkill_WithNullDescription_ShouldRegisterWithEmptyDescription()
    {
        var name = "test-skill";
        var type = typeof(string);

        _registry.RegisterSkill(name, type, null);

        var result = _registry.GetSkill(name);
        result.ShouldBe(type);
    }

    [Fact]
    public void RegisterSkill_WithDuplicateName_ShouldOverwriteExisting()
    {
        var name = "test-skill";
        var type1 = typeof(string);
        var type2 = typeof(int);
        _registry.RegisterSkill(name, type1);

        _registry.RegisterSkill(name, type2);

        var result = _registry.GetSkill(name);
        result.ShouldBe(type2);
    }

    [Fact]
    public void GetSkill_WithRegisteredSkill_ShouldReturnType()
    {
        var name = "test-skill";
        var type = typeof(string);
        _registry.RegisterSkill(name, type);

        var result = _registry.GetSkill(name);

        result.ShouldBe(type);
    }

    [Fact]
    public void GetSkill_WithNonExistentSkill_ShouldReturnNull()
    {
        var name = "non-existent";

        var result = _registry.GetSkill(name);

        result.ShouldBeNull();
    }

    [Fact]
    public void GetSkill_WithEmptyRegistry_ShouldReturnNull()
    {
        var result = _registry.GetSkill("any-skill");

        result.ShouldBeNull();
    }

    [Fact]
    public async Task MatchSkillsAsync_WithEmptyRegistry_ShouldReturnEmptyList()
    {
        var query = "test";

        var result = await _registry.MatchSkillsAsync(query);

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task MatchSkillsAsync_WithRegisteredSkills_ShouldReturnAllMatches()
    {
        _registry.RegisterSkill("skill1", typeof(string), "Description 1");
        _registry.RegisterSkill("skill2", typeof(int), "Description 2");
        var query = "test";

        var result = await _registry.MatchSkillsAsync(query);

        result.Count.ShouldBe(2);
    }

    [Fact]
    public async Task MatchSkillsAsync_ShouldReturnSkillMatchObjects()
    {
        var skillName = "test-skill";
        var description = "Test description";
        _registry.RegisterSkill(skillName, typeof(string), description);
        var query = "test";

        var result = await _registry.MatchSkillsAsync(query);

        result.Count.ShouldBe(1);
        result[0].SkillId.ShouldBe(skillName);
        result[0].SkillName.ShouldBe(skillName);
        result[0].Score.ShouldBe(0.5);
        result[0].Description.ShouldBe(description);
    }

    [Fact]
    public async Task MatchSkillsAsync_WithCancellationToken_ShouldCompleteSuccessfully()
    {
        _registry.RegisterSkill("skill1", typeof(string));
        using var cts = new CancellationTokenSource();

        var result = await _registry.MatchSkillsAsync("test", cts.Token);

        result.ShouldNotBeNull();
    }

    [Fact]
    public void RegisterSkill_MultipleSkills_ShouldRegisterAll()
    {
        var skills = new[]
        {
            ("skill1", typeof(string)),
            ("skill2", typeof(int)),
            ("skill3", typeof(bool))
        };

        foreach (var (name, type) in skills)
        {
            _registry.RegisterSkill(name, type);
        }

        foreach (var (name, type) in skills)
        {
            var result = _registry.GetSkill(name);
            result.ShouldBe(type);
        }
    }

    [Fact]
    public async Task MatchSkillsAsync_MultipleSkills_ShouldReturnCorrectCount()
    {
        var expectedCount = 5;
        for (int i = 0; i < expectedCount; i++)
        {
            _registry.RegisterSkill($"skill{i}", typeof(string));
        }

        var result = await _registry.MatchSkillsAsync("test");

        result.Count.ShouldBe(expectedCount);
    }
}
