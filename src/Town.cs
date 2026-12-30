using System.Reflection;
using Meitou.Simulation;

namespace StockWarning;

// Towns made with the Fiefdom mod. The townspeople belong to your faction, but they only eat from boxes marked as town stock
static class Town
{
    static readonly Lazy<(MethodInfo Towns, MethodInfo Stock, PropertyInfo Key)?> Api = new(() =>
    {
        var api = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Fiefdom")?.GetType("Fiefdom.FiefdomApi");
        var towns = api?.GetMethod("GetTowns", [typeof(World)]);
        var stock = api?.GetMethod("GetTownStock", [typeof(World), typeof(string)]);
        var key = towns?.ReturnType.GetGenericArguments().FirstOrDefault()?.GetProperty("Key");
        return towns is null || stock is null || key is null ? null : (towns, stock, key);
    });

    // Squads that run themselves get their orders from whoever runs them
    public static bool Led(World world, CharacterCold cold) => world.Squads.Find(cold.SquadId) is not { Independent: true };

    // Building ids of the boxes the townspeople may eat from. Empty without Fiefdom, or with one too old to say
    public static HashSet<string> Boxes(World world)
    {
        var boxes = new HashSet<string>();
        if (Api.Value is not { } api) return boxes;
        try
        {
            foreach (object town in (System.Collections.IEnumerable)api.Towns.Invoke(null, [world])!)
                boxes.UnionWith((IEnumerable<string>)api.Stock.Invoke(null, [world, api.Key.GetValue(town)])!);
        }
        catch (Exception e) when (e is TargetInvocationException or InvalidCastException or NullReferenceException) { boxes.Clear(); }
        return boxes;
    }
}
