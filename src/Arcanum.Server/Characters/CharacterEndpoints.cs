using Arcanum.Domain;
using Arcanum.Server.Spells;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Arcanum.Server.Characters;

/// <summary>
/// Конечные точки /api/characters. Присланному персонажу сервер не доверяет: перед сохранением
/// Validate, ValidateSpells по справочнику и проверка, что копия не старее сохранённой.
/// </summary>
public static class CharacterEndpoints
{
    public static void MapCharacterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/characters").WithTags("Characters");

        group.MapGet("", GetAll);
        group.MapGet("/{id:guid}", GetById);
        group.MapPut("/{id:guid}", Put);
        group.MapDelete("/{id:guid}", Delete);
    }

    // GET /api/characters — короткие карточки для списка и для синхронизации
    private static async Task<Ok<List<CharacterSummary>>> GetAll(CharacterRepository characters) =>
        TypedResults.Ok(await characters.GetAllAsync());

    // GET /api/characters/{id} — персонаж целиком
    private static async Task<Results<Ok<Character>, NotFound>> GetById(Guid id, CharacterRepository characters) =>
        await characters.GetByIdAsync(id) is { } character
            ? TypedResults.Ok(character)
            : TypedResults.NotFound();

    // PUT /api/characters/{id} — создать или заменить персонажа целиком
    private static async Task<Results<Created<Character>, Ok<Character>, ValidationProblem, ProblemHttpResult>> Put(
        Guid id, Character character, CharacterRepository characters, SpellRepository spells)
    {
        character.Id = id;    // номер берётся из адреса, а не из тела запроса

        var existing = await characters.GetByIdAsync(id);
        if (existing is not null && existing.UpdatedAt > character.UpdatedAt)
        {
            // Серверную копию правили позже, например с другого устройства: клиент должен сначала загрузить её.
            return TypedResults.Problem(
                "На сервере более новая версия персонажа. Загрузите её, прежде чем сохранять.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var catalog = await spells.GetByIdsAsync(KnownAndConcentrationSpellIds(character));
        var errors = character.Validate().Concat(character.ValidateSpells(catalog)).ToArray();
        if (errors.Length > 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["character"] = errors });
        }

        bool created = await characters.SaveAsync(character);
        return created
            ? TypedResults.Created($"/api/characters/{id}", character)
            : TypedResults.Ok(character);
    }

    // DELETE /api/characters/{id}
    private static async Task<Results<NoContent, NotFound>> Delete(Guid id, CharacterRepository characters) =>
        await characters.DeleteAsync(id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static IEnumerable<Guid> KnownAndConcentrationSpellIds(Character character)
    {
        var ids = character.Spellcasting?.KnownSpellIds ?? [];
        return character.Concentration.SpellId is Guid spellId ? ids.Append(spellId) : ids;
    }
}
