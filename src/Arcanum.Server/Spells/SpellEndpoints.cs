using Arcanum.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Arcanum.Server.Spells;

/// <summary>
/// Конечные точки /api/spells. Правила доступа проверяются здесь, а не в репозитории:
/// записи SRD только для чтения, заклинание, известное персонажу, удалить нельзя.
/// </summary>
public static class SpellEndpoints
{
    public static void MapSpellEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/spells").WithTags("Spells");

        group.MapGet("", GetAll);
        group.MapGet("/{id:guid}", GetById);
        group.MapPut("/{id:guid}", Put);
        group.MapDelete("/{id:guid}", Delete);
    }

    // GET /api/spells?search=fire&level=3
    private static async Task<Ok<List<Spell>>> GetAll(SpellRepository spells, string? search, int? level) =>
        TypedResults.Ok(await spells.GetAllAsync(search, level));

    // GET /api/spells/{id}
    private static async Task<Results<Ok<Spell>, NotFound>> GetById(Guid id, SpellRepository spells) =>
        await spells.GetByIdAsync(id) is { } spell
            ? TypedResults.Ok(spell)
            : TypedResults.NotFound();

    // PUT /api/spells/{id} — создать своё заклинание или изменить его
    private static async Task<Results<Created<Spell>, Ok<Spell>, ValidationProblem, ProblemHttpResult>> Put(
        Guid id, Spell spell, SpellRepository spells)
    {
        var existing = await spells.GetByIdAsync(id);
        if (existing?.Source == SpellSource.Srd)
        {
            return SrdIsReadOnly();
        }

        spell.Id = id;                        // номер берётся из адреса, а не из тела запроса
        spell.Source = SpellSource.Custom;    // создать запись справочника через API нельзя

        var errors = spell.Validate();
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["spell"] = [.. errors] });
        }

        bool created = await spells.SaveAsync(spell);
        return created
            ? TypedResults.Created($"/api/spells/{id}", spell)
            : TypedResults.Ok(spell);
    }

    // DELETE /api/spells/{id} — удалить своё заклинание
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Delete(Guid id, SpellRepository spells)
    {
        var existing = await spells.GetByIdAsync(id);
        if (existing is null)
        {
            return TypedResults.NotFound();
        }
        if (existing.Source == SpellSource.Srd)
        {
            return SrdIsReadOnly();
        }
        if (await spells.IsKnownByAnyCharacterAsync(id))
        {
            return TypedResults.Problem(
                "Это заклинание знает персонаж. Сначала уберите его у персонажа, потом удаляйте.",
                statusCode: StatusCodes.Status409Conflict);
        }

        await spells.DeleteAsync(id);
        return TypedResults.NoContent();
    }

    private static ProblemHttpResult SrdIsReadOnly() =>
        TypedResults.Problem(
            "Заклинания справочника SRD менять и удалять нельзя.",
            statusCode: StatusCodes.Status403Forbidden);
}
