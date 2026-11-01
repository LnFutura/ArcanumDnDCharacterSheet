using Arcanum.Domain;

namespace Arcanum.Client.Components;

/// <summary>Подписи панели хитов и сообщения после изменения хитов. Числа приходят готовыми из домена.</summary>
public static class HpTexts
{
    public static string DamagePreview(int amount, DamageType? type, DamageOutcome outcome)
    {
        var name = type is DamageType known ? Format.DamageName(known).ToLowerInvariant() : null;

        var text = outcome.Relation is DamageRelation relation
            ? $"{amount} ({name}) → {outcome.Taken}: {Format.RelationEffect(relation)}"
            : $"Урон {outcome.Taken}" + (name is null ? "" : $" ({name})");

        if (outcome.AbsorbedByTemp > 0) text += $" · временные поглотят {outcome.AbsorbedByTemp}";
        if (outcome.IsFatal) text += " · смерть";
        else if (outcome.DeathFailures == 1) text += " · провал спасброска";
        else if (outcome.DeathFailures > 1) text += $" · провалов спасброска: {outcome.DeathFailures}";
        if (outcome.ConcentrationDc is int dc) text += $" · проверка концентрации, СЛ {dc}";
        return text;
    }

    public static string DamageResult(DamageType? type, DamageOutcome outcome, Character character, string? concentrationName)
    {
        var text = $"Урон {outcome.Taken}";
        if (type is DamageType known) text += $" ({Format.DamageName(known).ToLowerInvariant()})";
        if (outcome.Relation is DamageRelation relation) text += $" — {Format.RelationEffect(relation)}";

        if (outcome.IsFatal) return text + ". Смертельный урон — персонаж мёртв";
        if (character.IsDead) return text + ". Третий провал — персонаж мёртв";
        if (outcome.DeathFailures > 0)
            text += outcome.DeathFailures == 1
                ? ". Урон при 0 ХП — провал спасброска от смерти"
                : $". Критический удар при 0 ХП — провалов спасброска: {outcome.DeathFailures}";
        if (outcome.EndsConcentration) text += $". Без сознания — «{concentrationName}» спадает";

        if (outcome.ConcentrationDc is int dc)
        {
            var save = Format.Signed(character.SavingThrow(AbilityType.Constitution));
            if (character.SaveDie is string die) save += $" +{Format.Dice(die)}";
            text += $". Спасбросок Телосложения СЛ {dc} (у вас {save}) — иначе «{concentrationName}» спадёт";
        }
        return text;
    }

    /// <summary>Что сказать после спасброска от смерти; null — кружка на экране достаточно.</summary>
    public static string? DeathSaveResult(DeathSaveResult result, Character character)
    {
        if (result == Domain.DeathSaveResult.RolledTwenty) return "Выпало 20: персонаж приходит в сознание с 1 ХП";
        if (character.IsDead) return "Третий провал — персонаж мёртв";
        if (character.DeathSaves.IsStable) return "Три успеха: состояние стабильно";
        return result == Domain.DeathSaveResult.RolledOne ? "Выпало 1: два провала" : null;
    }

    public static string HealPreview(int amount, int gained, bool isDead)
    {
        if (isDead) return "Мёртвого лечение не поднимает";
        if (gained == 0) return "ХП уже полные";
        return $"+{gained} ХП" + (gained < amount ? " — до максимума" : "");
    }

    public static string TempPreview(int amount, int currentTemp, bool isDead)
    {
        if (isDead) return "Мёртвому временные хиты не помогут";
        if (amount <= currentTemp) return $"У вас уже {currentTemp} — временные не складываются";
        return currentTemp > 0
            ? $"Временные станут {amount} (вместо {currentTemp}, не складываются)"
            : $"Временные станут {amount}";
    }

    public static string TempResult(int amount, int previousTemp) =>
        previousTemp > 0 ? $"Временные хиты: {amount} (старые {previousTemp} заменены)" : $"Временные хиты: {amount}";

    public static string HealResult(int amount, int gained) =>
        $"Лечение: +{gained} ХП" + (gained < amount ? " (до максимума)" : "");
}
