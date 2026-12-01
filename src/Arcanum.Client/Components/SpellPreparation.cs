namespace Arcanum.Client.Components;

/// <summary>Что строка заклинания показывает о подготовке.</summary>
public enum SpellPreparation
{
    /// <summary>Отметки не нужны: заговор или у персонажа не задан лимит.</summary>
    NotTracked,

    NotPrepared,
    Prepared,

    /// <summary>Заклинание даёт умение: оно готово всегда и в лимит не входит.</summary>
    Always,
}
