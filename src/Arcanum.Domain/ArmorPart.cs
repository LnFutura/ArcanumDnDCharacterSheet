namespace Arcanum.Domain;

/// <summary>Слагаемое класса брони, например кольчуга 16 или щит 2.</summary>
public class ArmorPart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Value { get; set; }
}
