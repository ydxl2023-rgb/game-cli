using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;

/// <summary>
/// Owns configured out-of-battle unit attributes in the Entity numerical container.
/// </summary>
public abstract class UnitEntity : XEntity
{
    /// <summary>
    /// Character configuration identity shared by unit specializations.
    /// </summary>
    public int configurationId
    { get; private set; }

    /// <summary>
    /// Progression level supplied by the concrete entity.
    /// </summary>
    public abstract int level
    { get; }

    /// <summary>
    /// Bind the persistent identity and character template without calling derived state.
    /// </summary>
    /// <param name="identity">Positive entity identity.</param>
    /// <param name="characterId">Character configuration identifier.</param>
    protected UnitEntity(int identity, int characterId) : base(identity)
    {
        if (identity <= 0)
            throw new ArgumentOutOfRangeException(nameof(identity));

        configurationId = characterId;
        GetCharacter();
    }

    /// <summary>
    /// Read a detached template before derived attributes and progression effects.
    /// </summary>
    /// <returns>A copy of the configured level row.</returns>
    public Config.Attr GetBaseAttributes()
    {
        return JsonConvert.DeserializeObject<Config.Attr>(JsonConvert.SerializeObject(RequireLevel(level)));
    }

    /// <summary>
    /// Copy a property; numeric base/add values use GetPropertyScale, multipliers use percent.
    /// </summary>
    /// <param name="property">Defined legacy unit property.</param>
    /// <returns>An isolated Entity property value with encoded base/add components.</returns>
    public Property GetProperty(UnitProperty property)
    {
        if (!Enum.IsDefined(typeof(UnitProperty), property))
            throw new ArgumentOutOfRangeException(nameof(property));
        if (attrs.Length <= (int)property)
            throw new InvalidOperationException("Unit properties have not been initialized.");

        return attrs[(int)property];
    }

    /// <summary>
    /// Decode the final value with legacy two-decimal rounding instead of integer truncation.
    /// </summary>
    /// <param name="property">Defined legacy unit property.</param>
    /// <returns>The unscaled value after additive and percentage modifiers.</returns>
    public double GetPropertyValue(UnitProperty property)
    {
        var value = GetProperty(property);
        var result = ((decimal)value.GetBaseValue() + value.GetAddValue())
            * (1m + value.GetMulValue() / 100m) / GetPropertyScale(property);

        return (double)(Math.Floor(result * 100m + 0.5m) / 100m);
    }

    /// <summary>
    /// Read the encoding scale for inherited Entity base/add accessors.
    /// </summary>
    /// <param name="property">Defined unit property.</param>
    /// <returns>One for counters, or one hundred for fractional numerical attributes.</returns>
    public static int GetPropertyScale(UnitProperty property)
    {
        if (!Enum.IsDefined(typeof(UnitProperty), property))
            throw new ArgumentOutOfRangeException(nameof(property));
        if (property == UnitProperty.Level || property == UnitProperty.Experience
            || property == UnitProperty.MaxExp || property == UnitProperty.Score
            || property == UnitProperty.PlayerId || property == UnitProperty.Hatred
            || property == UnitProperty.Murderer || property == UnitProperty.Talent)
            return 1;

        return 100;
    }

    /// <summary>
    /// Read the shared character definition without imposing hero-specific restrictions.
    /// </summary>
    /// <returns>The configured character row.</returns>
    protected Config.Character GetCharacter()
    {
        if (!Config.Excel.characterConfig.TryGetValue(configurationId, out var character))
            throw new InvalidOperationException("Unknown unit character configuration.");

        return character;
    }

    /// <summary>
    /// Require a configured level rather than falling back to sample defaults.
    /// </summary>
    /// <param name="value">Requested positive level.</param>
    /// <returns>The matching level template.</returns>
    protected Config.Attr RequireLevel(int value)
    {
        if (value <= 0 || !Config.Excel.attrConfig.TryGetValue(checked(GetCharacter().Attr + value), out var attr)
            || attr.Level != value)
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown unit level.");

        return attr;
    }

    /// <summary>
    /// Prepare a complete property replacement before the caller commits progression.
    /// </summary>
    /// <param name="nextLevel">Validated progression level.</param>
    /// <param name="nextExperience">Unspent experience.</param>
    /// <param name="factor">Offset into the character attribute-factor group.</param>
    /// <returns>A detached sparse-ID container with deterministic primary and derived attributes.</returns>
    protected Property[] CreateProperties(int nextLevel, long nextExperience, int factor = 0)
    {
        var template = RequireLevel(nextLevel);
        int factorId = GetCharacter().AttrFactor;
        var multiplier = factorId == 0 ? null : Config.Excel.attrFactorConfig[factorId + factor];
        decimal strength = template.Strength * (decimal)(multiplier?.Strength ?? 1);
        decimal agility = template.Agility * (decimal)(multiplier?.Agility ?? 1);
        decimal wit = template.Wit * (decimal)(multiplier?.Wit ?? 1);
        decimal stamina = template.Stamina * (decimal)(multiplier?.Stamina ?? 1);
        decimal spirit = template.Spirit * (decimal)(multiplier?.Spirit ?? 1);
        var result = new Property[(int)UnitProperty.MitigationDmg + 1];
        SetProperty(result, UnitProperty.Level, nextLevel);
        SetProperty(result, UnitProperty.Experience, nextExperience);
        SetProperty(result, UnitProperty.Walk, (decimal)template.Walk);
        SetProperty(result, UnitProperty.Speed, (decimal)template.Speed);
        SetProperty(result, UnitProperty.AngularSpeed, (decimal)template.AngularSpeed);
        SetProperty(result, UnitProperty.Strength, strength);
        SetProperty(result, UnitProperty.Agility, agility);
        SetProperty(result, UnitProperty.Wit, wit);
        SetProperty(result, UnitProperty.Stamina, stamina);
        SetProperty(result, UnitProperty.Spirit, spirit);
        SetProperty(result, UnitProperty.HitRate, (decimal)template.HitRate);
        SetProperty(result, UnitProperty.DodgeRate, (decimal)template.DodgeRate);
        SetProperty(result, UnitProperty.BlockRate, (decimal)template.BlockRate);
        SetProperty(result, UnitProperty.Light, (decimal)template.Light);
        SetProperty(result, UnitProperty.Fire, (decimal)template.Fire);
        SetProperty(result, UnitProperty.Ice, (decimal)template.Ice);
        SetProperty(result, UnitProperty.Dark, (decimal)template.Dark);
        SetProperty(result, UnitProperty.CriticalRate, (decimal)template.CriticalRate);
        SetProperty(result, UnitProperty.CriticalStrikeRate, (decimal)template.CriticalStrikeRate);
        SetProperty(result, UnitProperty.MaxExp, (decimal)template.MaxExp);
        SetProperty(result, UnitProperty.LightRes, (decimal)template.LightRes);
        SetProperty(result, UnitProperty.IceRes, (decimal)template.IceRes);
        SetProperty(result, UnitProperty.DarkRes, (decimal)template.DarkRes);
        SetProperty(result, UnitProperty.FireRes, (decimal)template.FireRes);
        SetProperty(result, UnitProperty.Damage2Mp, (decimal)template.Damage2Mp);
        SetProperty(result, UnitProperty.AttackSpeed, (decimal)template.AttackSpeed);
        SetProperty(result, UnitProperty.SuckHp, (decimal)template.SuckHp);
        SetProperty(result, UnitProperty.SuckMp, (decimal)template.SuckMp);
        SetProperty(result, UnitProperty.Thorns, (decimal)template.Thorns);
        SetProperty(result, UnitProperty.Lucky, (decimal)template.Lucky);
        SetProperty(result, UnitProperty.Hp5Rate, (decimal)template.Hp5Rate);
        SetProperty(result, UnitProperty.Mp5Rate, (decimal)template.Mp5Rate);
        SetProperty(result, UnitProperty.IncreaseDmg, (decimal)template.IncreaseDmg);
        SetProperty(result, UnitProperty.MitigationDmg, (decimal)template.MitigationDmg);

        var attack = template.Attack * (decimal)(multiplier?.Attack ?? 1)
            + strength * ReadConstant(Config.Excel.CONST_STRENGTH);
        var defense = template.Defense * (decimal)(multiplier?.Defense ?? 1)
            + agility * ReadConstant(Config.Excel.CONST_AGILITY);
        var hp = template.Hp * (decimal)(multiplier?.Hp ?? 1) + stamina * ReadConstant(Config.Excel.CONST_STAMINA);
        var mp = template.Mp * (decimal)(multiplier?.Mp ?? 1) + wit * ReadConstant(Config.Excel.CONST_WIT);
        var recovery = spirit * ReadConstant(Config.Excel.CONST_SPIRT);
        SetProperty(result, UnitProperty.Attack, attack);
        SetProperty(result, UnitProperty.Defense, defense);
        SetProperty(result, UnitProperty.MaxHp, hp);
        SetProperty(result, UnitProperty.MaxMp, mp);
        SetProperty(result, UnitProperty.Hp, hp);
        SetProperty(result, UnitProperty.Mp, mp);
        SetProperty(result, UnitProperty.HpRecover, recovery);
        SetProperty(result, UnitProperty.MpRecover, recovery);
        SetProperty(result, UnitProperty.MaxSpeed, (decimal)template.Speed);
        SetProperty(result, UnitProperty.Damage,
            (decimal)template.Light + template.Fire + template.Ice + template.Dark);

        return result;
    }

    /// <summary>
    /// Encode two-decimal base values with checked storage bounds.
    /// </summary>
    /// <param name="target">Detached numerical container being initialized.</param>
    /// <param name="property">Destination property identifier.</param>
    /// <param name="value">Unscaled configuration or derived value.</param>
    protected static void SetProperty(Property[] target, UnitProperty property, decimal value)
    {
        var rounded = Math.Floor(value * 100m + 0.5m) / 100m;
        target[(int)property] = new Property(checked((int)(rounded * GetPropertyScale(property))));
    }

    /// <summary>
    /// Read a required numerical conversion constant from the migrated configuration.
    /// </summary>
    /// <param name="identity">Legacy constant identifier.</param>
    /// <returns>The configured decimal coefficient.</returns>
    private static decimal ReadConstant(int identity)
    {
        if (!Config.Excel.constConfig.TryGetValue(identity, out var constant))
            throw new InvalidOperationException("Missing unit property conversion constant: " + identity);

        var value = JToken.Parse(constant.Value);
        if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)
            throw new InvalidOperationException("Unit property conversion constant must be numeric: " + identity);

        return value.Value<decimal>();
    }
}
