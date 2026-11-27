using Arcanum.Client.Storage;
using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Tests.Client;

public class DraftMemoryTests
{
    private const string Key = "arcanum.newCharacter";

    private readonly FakeJsRuntime _js = new();
    private readonly DraftMemory _memory;

    public DraftMemoryTests() => _memory = new DraftMemory(_js);

    private static CharacterDraft HalfFilledDraft()
    {
        var draft = new CharacterDraft { Name = "Лира" };
        draft.ChooseClass("bard");
        draft.ChooseBackground(CharacterDraft.CustomBackgroundId);
        draft.Custom.Name = "Моряк";
        draft.ToggleCustomAbility(AbilityType.Charisma);
        draft.ToggleCustomSkill(Skill.Performance);
        draft.ChooseSpecies("elf");
        draft.ChooseLineage("drow");
        draft.ToggleLanguage("Эльфийский");
        draft.SetMethod(AbilityMethod.Rolled);
        draft.SetRoll(0, 17);
        draft.Assign(AbilityType.Charisma, 0);
        return draft;
    }

    [Fact]
    public async Task Draft_SurvivesClosingTheWizard()
    {
        await _memory.SetAsync(HalfFilledDraft());

        var restored = await new DraftMemory(_js).GetAsync();

        Assert.NotNull(restored);
        Assert.Equal("Лира", restored.Name);
        Assert.Equal("Бард", restored.Class!.Name);
        Assert.True(restored.IsCustomBackground);
        Assert.Equal("Моряк", restored.Custom.Name);
        Assert.Equal([AbilityType.Charisma], restored.Custom.Abilities);
        Assert.Equal([Skill.Performance], restored.Custom.Skills);
        Assert.Equal("Дроу", restored.Lineage!.Name);
        Assert.Equal(["Эльфийский"], restored.Languages);
        Assert.Equal(AbilityMethod.Rolled, restored.Method);
        Assert.Equal(17, restored.BaseScore(AbilityType.Charisma));
        Assert.Equal("характеристики предыстории: выберите ещё 2", restored.Missing(CreationStep.Background));
    }

    [Fact]
    public async Task NothingSaved_GivesNoDraft()
    {
        Assert.Null(await _memory.GetAsync());
    }

    [Fact]
    public async Task Clear_ForgetsDraft()
    {
        await _memory.SetAsync(HalfFilledDraft());

        await _memory.ClearAsync();

        Assert.Null(await _memory.GetAsync());
        Assert.False(_js.Storage.ContainsKey(Key));
    }

    [Theory]
    [InlineData("не JSON")]
    [InlineData("null")]
    [InlineData("""{"Assigned":[null,null]}""")]            // список характеристик короче шести
    [InlineData("""{"Bought":[8,8,8,8,8,8,8]}""")]
    [InlineData("""{"Languages":null}""")]
    [InlineData("""{"Custom":null}""")]
    public async Task BrokenRecord_GivesNoDraft(string stored)
    {
        _js.Storage[Key] = stored;

        Assert.Null(await _memory.GetAsync());
    }

    [Fact]
    public async Task EmptyObject_IsFreshDraft()
    {
        // Запись без полей читается как новый черновик: все списки получают значения по умолчанию.
        _js.Storage[Key] = "{}";

        var draft = await _memory.GetAsync();

        Assert.NotNull(draft);
        Assert.Equal("выберите класс", draft.Missing(CreationStep.Class));
    }

    [Fact]
    public async Task ForbiddenStorage_DoesNotBreakTheWizard()
    {
        _js.Fails = true;

        await _memory.SetAsync(HalfFilledDraft());
        await _memory.ClearAsync();

        Assert.Null(await _memory.GetAsync());
    }
}
