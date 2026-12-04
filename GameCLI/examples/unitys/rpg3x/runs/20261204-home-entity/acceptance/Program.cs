using Newtonsoft.Json;
using Oathx.Entity;
using System.Globalization;

internal static class Program
{
    private static int assertions;

    private static void Main()
    {
        LegacyRegression.Run();
        ItemAcceptance.Run();
        HomeAcceptance.Run();
        Check(typeof(HeroEntity).BaseType == typeof(UnitEntity), "HeroEntity inherits UnitEntity");
        Check(typeof(UnitEntity).IsAbstract && typeof(UnitEntity).BaseType == typeof(XEntity), "abstract UnitEntity inherits Entity library");
        string sourceBefore = JsonConvert.SerializeObject(Config.Excel.attrConfig);
        foreach (Config.Character config in Config.Excel.characterConfig.Values.Where(value => value.Type == 1))
        {
            HeroEntity hero = new HeroEntity(config.ID, config.ID);
            VerifyProperties(hero, "constructor " + config.ID);
            double speed = hero.GetPropertyValue(Parse("Speed"));
            Property property = hero.GetProperty(Parse("Speed"));
            property.SetBaseValue(99999);
            Property[] copy = hero.CopyAttrs();
            copy[(int)Parse("Speed")].SetBaseValue(11111);
            Check(hero.GetPropertyValue(Parse("Speed")) == speed, "property and array snapshots detached " + config.ID);

            hero.SetLevel(2);
            VerifyProperties(hero, "SetLevel " + config.ID);
            hero.AddExperience(hero.GetBaseAttributes().MaxExp + 7);
            VerifyProperties(hero, "AddExperience " + config.ID);
            HeroEntity restored = new HeroEntity(config.ID, config.ID);
            restored.Restore(hero.Capture());
            VerifyProperties(restored, "Restore " + config.ID);
            Check(Snapshot(restored) == Snapshot(hero), "restore property equality " + config.ID);

            string before = Snapshot(hero);
            HeroData invalid = hero.Capture();
            invalid.level = int.MaxValue;
            bool rejected = false;
            try
            {
                hero.Restore(invalid);
            }
            catch (Exception)
            {
                rejected = true;
            }
            Check(rejected && Snapshot(hero) == before, "invalid Restore preserves data and every property " + config.ID);

            string path = Path.GetFullPath("unit-entity-" + config.ID + ".json");
            HeroStore.Save(path, hero);
            HeroEntity loaded = HeroStore.Load(path, out bool recovery);
            Check(!recovery && Snapshot(loaded) == Snapshot(hero), "persistence reconstructs every property " + config.ID);
            File.Delete(path);
        }
        Check(sourceBefore == JsonConvert.SerializeObject(Config.Excel.attrConfig), "shared configuration remains immutable");
        Check(Config.Excel.attrConfig.Values.Any(value => value.Speed % 1 != 0), "real exported fixtures contain fractional speed");
        VerifyFailureAtomicity();
        VerifyNumericalSemantics();
        Console.WriteLine("UnitEntity assertions=" + assertions);
    }

    private static void VerifyFailureAtomicity()
    {
        Config.Character character = Config.Excel.characterConfig.Values.First(value => value.Type == 1);
        HeroEntity hero = new HeroEntity(777, character.ID);
        HeroData next = hero.Capture();
        next.level = 2;
        string before = Snapshot(hero);
        Dictionary<int, Config.Const> constants = (Dictionary<int, Config.Const>)Config.Excel.constConfig;
        Config.Const saved = constants[10001];
        try
        {
            constants.Remove(10001);
            ExpectRejected(() => hero.Restore(next), "missing derived constant rejects Restore");
            Check(Snapshot(hero) == before, "missing derived constant keeps old data and attributes");
        }
        finally
        {
            constants[10001] = saved;
        }

        Dictionary<int, Config.Attr> templates = (Dictionary<int, Config.Attr>)Config.Excel.attrConfig;
        int key = character.Attr + 2;
        Config.Attr savedTemplate = templates[key];
        try
        {
            var changed = Newtonsoft.Json.Linq.JObject.FromObject(savedTemplate);
            changed["Strength"] = int.MaxValue;
            templates[key] = changed.ToObject<Config.Attr>();
            ExpectRejected(() => hero.Restore(next), "scaled numerical overflow rejects Restore");
            Check(Snapshot(hero) == before, "scaled overflow keeps old data and attributes");
        }
        finally
        {
            templates[key] = savedTemplate;
        }
    }

    private static void VerifyNumericalSemantics()
    {
        Config.Character character = Config.Excel.characterConfig.Values.First(value => value.Type == 1);
        HeroEntity hero = new HeroEntity(778, character.ID);
        hero.attrs[(int)UnitProperty.Speed] = new Property(350, 25, 10);
        Check(hero.GetPropertyValue(UnitProperty.Speed) == 4.13, "3.5 + 0.25 multiplied by 1.1 rounds to 4.13");
        Check(hero.GetProperty(UnitProperty.Speed).Value == 412, "real XNumerical truncation retained in raw encoded Property");
        hero.attrs[(int)UnitProperty.Speed] = new Property(-350, -25, 10);
        Check(hero.GetPropertyValue(UnitProperty.Speed) == -4.12, "negative half uses legacy floor rounding");
        hero.attrs[(int)UnitProperty.Speed] = new Property(int.MaxValue, int.MaxValue, 0);
        Check(hero.GetPropertyValue(UnitProperty.Speed) == 42949672.94, "decoding base plus additive avoids integer overflow");
        ExpectRejected(() => hero.GetProperty((UnitProperty)51), "undefined sparse property rejected");
    }

    private static void ExpectRejected(Action action, string description)
    {
        bool rejected = false;
        try
        {
            action();
        }
        catch (Exception)
        {
            rejected = true;
        }
        Check(rejected, description);
    }

    private static UnitProperty Parse(string name)
    {
        return Enum.Parse<UnitProperty>(name, true);
    }

    private static string Snapshot(HeroEntity hero)
    {
        return JsonConvert.SerializeObject(new
        {
            data = hero.Capture(),
            properties = Enum.GetValues<UnitProperty>().Select(value => new
            {
                id = (int)value,
                raw = hero.GetProperty(value).baseValue,
                add = hero.GetProperty(value).addValue,
                mul = hero.GetProperty(value).mulValue,
                final = hero.GetPropertyValue(value)
            })
        });
    }

    private static void VerifyProperties(HeroEntity hero, string operation)
    {
        Config.Attr template = Config.Excel.attrConfig[Config.Excel.characterConfig[hero.configurationId].Attr + hero.level];
        Dictionary<string, double> expected = typeof(Config.Attr).GetProperties()
            .Where(property => property.PropertyType == typeof(int) || property.PropertyType == typeof(double))
            .ToDictionary(property => property.Name, property => Convert.ToDouble(property.GetValue(template)), StringComparer.OrdinalIgnoreCase);
        expected["Attack"] = template.Attack + template.Strength * Constant(10001);
        expected["Defense"] = template.Defense + template.Agility * Constant(10002);
        expected["MaxHp"] = expected["Hp"] = template.Hp + template.Stamina * Constant(10000);
        expected["MaxMp"] = expected["Mp"] = template.Mp + template.Wit * Constant(10003);
        expected["HpRecover"] = expected["MpRecover"] = template.Spirit * Constant(10004);
        expected["MaxSpeed"] = template.Speed;
        expected["Damage"] = template.Light + template.Fire + template.Ice + template.Dark;
        expected["Experience"] = hero.experience;
        foreach (string zero in new[] { "Power", "AI", "Score", "PlayerId", "Hatred", "Murderer", "Talent", "Shield", "Heal" })
        {
            expected[zero] = 0;
        }
        foreach (UnitProperty id in Enum.GetValues<UnitProperty>())
        {
            Check(expected.TryGetValue(id.ToString(), out double value), operation + " explicit expected mapping " + id);
            value = Math.Floor(value * 100 + 0.5) / 100;
            Check(Math.Abs(hero.GetPropertyValue(id) - value) < 0.000001, operation + " " + id + " expected=" + value);
        }
    }

    private static double Constant(int id)
    {
        return double.Parse(Config.Excel.constConfig[id].Value, CultureInfo.InvariantCulture);
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
        {
            throw new Exception(description);
        }
        assertions++;
        Console.WriteLine("PASS " + description);
    }
}

namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(object message)
        {
            Console.WriteLine(message);
        }
    }
}

