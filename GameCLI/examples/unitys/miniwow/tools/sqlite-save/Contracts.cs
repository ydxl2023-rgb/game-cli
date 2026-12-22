using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Serialization;

internal static class Contracts
{
    private static readonly HashSet<Type> pending = new HashSet<Type>();
    private static readonly HashSet<Type> seen = new HashSet<Type>();

    private static string Describe(Type type)
    {
        if (type.IsArray)
            return Describe(type.GetElementType()) + "[]";
        if (type.IsGenericType)
            return type.Name.Split((char)96)[0] + "<" + string.Join(", ", type.GetGenericArguments().Select(Describe)) + ">";

        if (type.Assembly == typeof(HomeVillageSave).Assembly && !type.IsEnum && !seen.Contains(type))
            pending.Add(type);

        return type.FullName;
    }

    private static void Main()
    {
        pending.Add(typeof(HomeVillageSave));
        pending.Add(typeof(TaskCollectionSave));

        var resolver = new DefaultContractResolver();
        Console.WriteLine("Owner,JsonName,Type,Readable,Writable,Converter");
        while (pending.Count > 0)
        {
            Type owner = pending.OrderBy(t => t.FullName, StringComparer.Ordinal).First();
            pending.Remove(owner);
            seen.Add(owner);
            var contract = resolver.ResolveContract(owner) as JsonObjectContract;
            if (contract == null)
                continue;

            foreach (var field in contract.Properties.Where(p => !p.Ignored && p.Readable).OrderBy(p => p.PropertyName, StringComparer.Ordinal))
            {
                Console.WriteLine("{0},{1},\"{2}\",{3},{4},{5}",owner.FullName,field.PropertyName,
                    Describe(field.PropertyType),field.Readable,field.Writable,field.Converter?.GetType().Name);
            }
        }
    }
}
