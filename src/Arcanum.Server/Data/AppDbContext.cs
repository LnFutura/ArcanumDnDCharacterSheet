using Arcanum.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Arcanum.Server.Data;

/// <summary>
/// Отображение домена на таблицы. Настраивается только здесь, Fluent API, чтобы Arcanum.Domain не зависел от EF Core.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<Spell> Spells => Set<Spell>();

    /// <summary>
    /// Теневое свойство с порядком элементов собственных коллекций: таблица порядок не хранит,
    /// а порядок ресурсов и особенностей виден игроку. В домене этого свойства нет.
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

            // Короткие списки без собственных данных лежат в столбцах текстом JSON: отдельная таблица
            // ради списка названий не нужна. Общее правило для перечислений на элементы списка не действует.
            character.PrimitiveCollection(c => c.SkillProficiencies).ElementType(skill => skill.HasConversion<string>());
            character.PrimitiveCollection(c => c.SkillExpertise).ElementType(skill => skill.HasConversion<string>());
            character.PrimitiveCollection(c => c.ToolProficiencies);
            character.PrimitiveCollection(c => c.Languages);
            character.PrimitiveCollection(c => c.WeaponMasteries);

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
            character.OwnsOne(c => c.Turn);
            character.OwnsOne(c => c.Coins);

            // Колдовство есть не у всех; его ячейки — отдельная таблица, уровень уникален у персонажа.
            character.OwnsOne(c => c.Spellcasting, spellcasting =>
            {
                spellcasting.PrimitiveCollection(s => s.KnownSpellIds);
                spellcasting.PrimitiveCollection(s => s.PreparedSpellIds);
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

            // Оружие, доспехи и прочие вещи — три таблицы с общими столбцами из CarriedItem:
            // у каждого вида свои поля, а общий предок в базе не нужен.
            character.OwnsMany(c => c.Weapons, weapons =>
            {
                weapons.ToTable("Weapons");
                weapons.WithOwner().HasForeignKey("CharacterId");
                weapons.HasKey(w => w.Id);
                weapons.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.Armor, armor =>
            {
                armor.ToTable("Armor");
                armor.WithOwner().HasForeignKey("CharacterId");
                armor.HasKey(a => a.Id);
                armor.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.Items, items =>
            {
                items.ToTable("Items");
                items.WithOwner().HasForeignKey("CharacterId");
                items.HasKey(i => i.Id);
                items.Property<int>(PositionColumn);
            });

            character.OwnsMany(c => c.SpecialActions, actions =>
            {
                actions.ToTable("SpecialActions");
                actions.WithOwner().HasForeignKey("CharacterId");
                actions.HasKey(a => a.Id);
                actions.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.ActiveEffects, effects =>
            {
                effects.ToTable("ActiveEffects");
                effects.WithOwner().HasForeignKey("CharacterId");
                effects.HasKey(e => e.Id);
                effects.Property<int>(PositionColumn);
            });
            character.OwnsMany(c => c.Journal, journal =>
            {
                journal.ToTable("JournalEntries");
                journal.WithOwner().HasForeignKey("CharacterId");
                journal.HasKey(e => e.Id);
                journal.Property<int>(PositionColumn);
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
