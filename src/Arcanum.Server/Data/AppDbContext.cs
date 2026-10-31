using Arcanum.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Arcanum.Server.Data;

/// <summary>
/// Подключение к базе и описание того, как классы домена раскладываются по таблицам.
/// Домен про базу ничего не знает: всё отображение настраивается здесь, Fluent API.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<Spell> Spells => Set<Spell>();

    /// <summary>
    /// Служебный столбец «место в списке» у ресурсов, особенностей и защит. База не хранит порядок
    /// элементов, а игроку важно, чтобы способности не перемешивались. В домене этого свойства нет.
    /// </summary>
    public const string PositionColumn = "Position";

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Перечисления хранятся текстом ("Fire"), а не номером: тогда перестановка вариантов
        // в коде не перепутает значения у уже сохранённых персонажей.
        configurationBuilder.Properties<Enum>().HaveConversion<string>();

        // SQLite хранит время текстом и при чтении забывает, что это UTC. Пометка нужна телефону:
        // без неё время правки могло бы прочитаться как местное и сравнение копий сбилось бы на часы.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        toDatabase => toDatabase.Kind == DateTimeKind.Local ? toDatabase.ToUniversalTime() : toDatabase,
        fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Character>(character =>
        {
            character.ToTable("Characters");
            character.HasKey(c => c.Id);
            character.Property(c => c.Name).IsRequired();

            // Части, которые есть у персонажа ровно по одной, — столбцы таблицы Characters.
            character.OwnsOne(c => c.Abilities, abilities =>
            {
                abilities.OwnsOne(a => a.Strength);
                abilities.OwnsOne(a => a.Dexterity);
                abilities.OwnsOne(a => a.Constitution);
                abilities.OwnsOne(a => a.Intelligence);
                abilities.OwnsOne(a => a.Wisdom);
                abilities.OwnsOne(a => a.Charisma);
            });
            character.OwnsOne(c => c.HitPoints);
            character.OwnsOne(c => c.DeathSaves);
            character.OwnsOne(c => c.Concentration);

            // Колдовство есть не у всех; его ячейки — отдельная таблица, уровень уникален у персонажа.
            character.OwnsOne(c => c.Spellcasting, spellcasting =>
            {
                spellcasting.PrimitiveCollection(s => s.KnownSpellIds);
                spellcasting.OwnsMany(s => s.SlotLevels, slots =>
                {
                    slots.ToTable("SpellSlotLevels");
                    slots.WithOwner().HasForeignKey("CharacterId");
                    slots.HasKey("CharacterId", nameof(SpellSlotLevel.Level));
                });
            });

            // Части, которых может быть сколько угодно, — свои таблицы со ссылкой на персонажа.
            character.OwnsMany(c => c.Resources, resources =>
            {
                resources.ToTable("Resources");
                resources.WithOwner().HasForeignKey("CharacterId");
                resources.HasKey(r => r.Id);
                resources.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.Features, features =>
            {
                features.ToTable("Features");
                features.WithOwner().HasForeignKey("CharacterId");
                features.HasKey(f => f.Id);
                features.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.Defenses, defenses =>
            {
                defenses.ToTable("Defenses");
                defenses.WithOwner().HasForeignKey("CharacterId");
                // Ключ из персонажа и типа урона: база сама не даст записать две защиты от огня.
                defenses.HasKey("CharacterId", nameof(Defense.DamageType));
                defenses.Property<int>(PositionColumn);
            });
        });

        modelBuilder.Entity<Spell>(spell =>
        {
            spell.ToTable("Spells");
            spell.HasKey(s => s.Id);
            spell.Property(s => s.Name).IsRequired();
            spell.HasIndex(s => s.Name);
        });
    }
}
