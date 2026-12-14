using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class SelectScreenRulesTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PassivePerception_MatchesSrdExample()
    {
        // Пример из SRD 5.2: Мудрость 15 и владение Внимательностью дают 14.
        var character = new Character { Level = 1, SkillProficiencies = [Skill.Perception], Abilities = new Abilities { Wisdom = new() { Score = 15 } } };
        Assert.Equal(14, character.PassivePerception);

        character.SkillProficiencies.Clear();
        Assert.Equal(12, character.PassivePerception);
    }

    [Fact]
    public void Duplicate_IsIndependentCopyWithNewIds()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.TakeDamage(10);

        var copy = aldric.Duplicate(Now);

        Assert.NotEqual(aldric.Id, copy.Id);
        Assert.Equal("Сэр Алдрик Вейн (копия)", copy.Name);
        Assert.Equal(Now, copy.UpdatedAt);
        Assert.Equal(aldric.HitPoints.Current, copy.HitPoints.Current);
        Assert.Equal(aldric.ArmorClass, copy.ArmorClass);
        Assert.Equal(aldric.Spellcasting!.KnownSpellIds, copy.Spellcasting!.KnownSpellIds);
        Assert.Empty(copy.Validate());

        Assert.Empty(aldric.Resources.Select(r => r.Id).Intersect(copy.Resources.Select(r => r.Id)));
        Assert.Empty(aldric.Weapons.Select(w => w.Id).Intersect(copy.Weapons.Select(w => w.Id)));
        Assert.Empty(aldric.SpecialActions.Select(a => a.Id).Intersect(copy.SpecialActions.Select(a => a.Id)));
        Assert.Empty(aldric.Features.Select(f => f.Id).Intersect(copy.Features.Select(f => f.Id)));
        Assert.Empty(aldric.Armor.Select(p => p.Id).Intersect(copy.Armor.Select(p => p.Id)));
        Assert.Empty(aldric.Items.Select(i => i.Id).Intersect(copy.Items.Select(i => i.Id)));
        Assert.Equal(aldric.Items.Select(i => (i.Name, i.Quantity)), copy.Items.Select(i => (i.Name, i.Quantity)));

        copy.HitPoints.Current = 1;
        copy.Resources[0].Current = 0;
        Assert.NotEqual(1, aldric.HitPoints.Current);
        Assert.NotEqual(0, aldric.Resources[0].Current);
    }

    [Fact]
    public void Duplicate_KeepsLinksBetweenParts()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.UseSpecialAction(aldric.SpecialActions.Single(a => a.Name == "Священное оружие"));

        var copy = aldric.Duplicate(Now);

        var sacred = copy.SpecialActions.Single(a => a.Name == "Священное оружие");
        Assert.Equal("Божественный канал", copy.Resource(sacred.ResourceId!.Value)!.Name);
        Assert.Equal(sacred.Id, copy.ActiveEffects.Single().SourceId);
        Assert.NotEqual(aldric.ActiveEffects.Single().Id, copy.ActiveEffects.Single().Id);
        Assert.Equal(1, copy.Resources.Single(r => r.Name == "Божественный канал").Current);
    }

    [Fact]
    public void Duplicate_KeepsSpellAsEffectSource()
    {
        var spell = new Spell { Name = "Bless", Level = 1, CastingTime = "Action", Duration = "up to 1 minute", RequiresConcentration = true };
        var aldric = DemoCharacters.Aldric();
        aldric.Spellcasting!.KnownSpellIds.Add(spell.Id);
        aldric.Cast(spell);

        var copy = aldric.Duplicate(Now);

        Assert.Equal(spell.Id, copy.ActiveEffects.Single().SourceId);
        Assert.Equal(spell.Id, copy.Concentration.SpellId);
    }

    [Fact]
    public void Slots_RestoreOnShortRestOnlyWhenFlagged()
    {
        var warlock = TestCharacters.Paladin();
        warlock.Spellcasting!.Slot(1)!.Current = 0;
        warlock.ShortRest();
        Assert.Equal(0, warlock.Spellcasting.Slot(1)!.Current);

        warlock.Spellcasting.RestoresSlotsOnShortRest = true;
        warlock.ShortRest();
        Assert.Equal(4, warlock.Spellcasting.Slot(1)!.Current);
    }

    [Fact]
    public void DemoCharacters_AreValidAndMatchTheDesign()
    {
        var all = DemoCharacters.All(Now);

        Assert.Equal(5, all.Count);
        Assert.Equal(all.Count, all.Select(c => c.Id).Distinct().Count());
        Assert.All(all, c => Assert.Empty(c.Validate()));
        Assert.All(all, c => Assert.True(c.UpdatedAt < Now));

        var expected = new (string Name, int ArmorClass, int PassivePerception)[]
        {
            ("Сайрен Пепельный", 12, 11),
            ("Сэр Алдрик Вейн", 18, 11),
            ("Мирра Тенелист", 13, 13),
            ("Брокк Железнобокий", 15, 11),
            ("Ива Лунный Шаг", 14, 13),
        };
        foreach (var (name, armorClass, perception) in expected)
        {
            var character = all.Single(c => c.Name == name);
            Assert.Equal(armorClass, character.ArmorClass);
            Assert.Equal(perception, character.PassivePerception);
        }
    }
}
