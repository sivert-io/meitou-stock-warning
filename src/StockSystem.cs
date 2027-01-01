using System.Numerics;
using System.Text;
using Meitou.Data.Gameplay;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace StockWarning;

enum Kind { Food, Out, NoPower, Full, Waiting, Low }

// One line. Places: where to look, one for each station it's about. Bad: it has already gone wrong
sealed record Warning(string Key, Kind Kind, string What, string State, string Hint, bool Bad, IReadOnlyList<Vector3> Places);

// One simulation side for each clan
sealed class StockClans(Func<StockSystem> make) : PerClan<(IReadOnlyList<Warning> Warnings, int Loaded)>(make), IModSaveData
{
    protected override object Send(List<(int Clan, (IReadOnlyList<Warning> Warnings, int Loaded) View)> all) => Coop<(IReadOnlyList<Warning> Warnings, int Loaded)>.Send(all);
}

// Counts food and materials, and looks at the stations you use. It only looks, and changes nothing in the world
sealed class StockSystem(PopulationSystem? population, string folder) : IModSaveData, IClanBrain<(IReadOnlyList<Warning> Warnings, int Loaded)>
{
    const int LookEveryTicks = 60;
    const double SampleHours = 0.5, WatchHours = 8;     // how often materials are counted, and how far back the pace is measured
    const double UsedHours = 24;                        // a station nobody worked at for this long isn't in use
    const double GraceHours = 1.5;                      // a station can stand empty this long while someone fetches more
    const double LeastWatch = 2;                        // no guess about the pace before this

    internal static volatile IReadOnlyList<Warning> Published = [];
    internal static volatile int Loaded;

    readonly Dictionary<string, double> _used = [];                             // station id: when somebody last worked there
    readonly Dictionary<string, double> _since = [];                            // station id and what's wrong: since when
    readonly Dictionary<string, Queue<(double Hour, int Count)>> _counts = [];  // item: how many there were
    double _sampled = double.NegativeInfinity;
    long _next;
    bool _failed;

    public (IReadOnlyList<Warning> Warnings, int Loaded) Shown => (Published, Loaded);

    object IClanBrain<(IReadOnlyList<Warning> Warnings, int Loaded)>.Blank => ((IReadOnlyList<Warning> Warnings, int Loaded))(Array.Empty<Warning>(), 0);

    object IClanBrain<(IReadOnlyList<Warning> Warnings, int Loaded)>.Screen
    {
        get => Shown;
        set => Put(((IReadOnlyList<Warning> Warnings, int Loaded))value);
    }

    // On a player's side of a shared game
    internal static void Receive(WorldSnapshot snapshot) => Coop<(IReadOnlyList<Warning> Warnings, int Loaded)>.Receive(snapshot, Put);

    static void Put((IReadOnlyList<Warning> Warnings, int Loaded) got) => (Published, Loaded) = got;

    public void Ready(World world, bool fromSave)
    {
        if (!fromSave) _used.Clear();
        _since.Clear();
        _counts.Clear();
        _sampled = double.NegativeInfinity;
        _next = 0;
        Published = [];
        Loaded++;
    }

    public void SlowWorld(World world)
    {
        if (_failed || population?.Data is not { } data || world.Tick < _next) return;
        _next = world.Tick + LookEveryTicks;
        try { Published = Look(world, data); }
        catch (Exception e) when (e is MissingMemberException or TypeLoadException)
        {
            _failed = true;     // a Meitou version that changed how stations work: show nothing instead of something wrong
            Published = [];
        }
        if (Testing) Log(world);
    }

    static string NameOf(BuildSite site) => (site.CustomName is { Length: > 0 } own ? own : site.Name).Trim();

    IReadOnlyList<Warning> Look(World world, PopulationData data)
    {
        var set = StockWarningMod.Settings;
        double now = world.GameHours;
        var stations = new List<(Machine Machine, BuildSite Site)>();
        var stores = new List<(Machine Machine, BuildSite Site)>();
        var stock = new Dictionary<string, int>();      // in storage
        var all = new Dictionary<string, int>();        // and in the stations too
        foreach (var machine in world.Machines.All)
        {
            if (world.Buildings.Find(machine.Site) is not { Complete: true, Destroyed: false } site || site.Owner != Clan.Faction) continue;
            if (machine.Storage is { } storage)
            {
                stores.Add((machine, site));
                foreach (var item in storage.Items) stock[item.Record] = stock.GetValueOrDefault(item.Record) + item.Quantity;
            }
            if (machine.Data.IsStorage || !machine.Data.Operable) continue;
            stations.Add((machine, site));
            if (machine.Operators > 0 || machine.LastOperators > 0) _used[site.Id] = now;
        }
        foreach (var (item, count) in stock) all[item] = count;
        foreach (var (machine, _) in stations)
        {
            foreach (var input in machine.Inputs) all[input.Item] = all.GetValueOrDefault(input.Item) + input.Count;
            if (machine.Output is { } made) all[made.Recipe.Item] = all.GetValueOrDefault(made.Recipe.Item) + made.Count;
        }

        var list = new List<Warning>();
        if (set.FoodDays > 0 && Food(world, data, stores) is { } food) list.Add(food);
        if (set.Stations) Stopped(world, data, stations, stock, now, list);
        if (set.MaterialHours > 0) Low(data, stations, all, now, list);
        return [.. list.OrderBy(w => w.Kind)];
    }

    // ---- Food

    Warning? Food(World world, PopulationData data, List<(Machine Machine, BuildSite Site)> stores)
    {
        float need = 0, have = 0, townNeed = 0, townHave = 0;
        int eaters = 0;
        var table = world.Characters;
        float day = data.Bodies.Constants.StarvationTime * data.BodyOptions.HungerTime / 24;    // days one full unit of food lasts a normal person
        if (day <= 0) return null;
        var home = new Dictionary<Vector3, int>();
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (Clan.Ours(world, slot) is not { IsPlayer: true, DiedTick: < 0 } cold || cold.Faction != Clan.Faction) continue;
            bool mine = Town.Led(world, cold);
            if (mine && cold.Inventory is { } bag) have += bag.All().Where(i => i.IsFood).Sum(i => i.Nutrition * i.Quantity);
            // Skeletons don't eat, and animals live on other things
            if (cold.Race is not { IsRobot: false } race || SquadRegistry.IsAnimal(cold)) continue;
            if (!mine) { townNeed += race.HungerRate / day; continue; }
            need += race.HungerRate / day;
            eaters++;
        }
        if (eaters == 0 || need <= 0) return null;
        (float Most, Vector3 At) best = (0, default);
        var town = Town.Stock(world);
        foreach (var (machine, site) in stores)
        {
            float here = machine.Storage!.Items.Where(i => i.IsFood).Sum(i => i.Nutrition * i.Quantity);
            if (town.Contains(site.Id)) townHave += here;
            else have += here;
            if (here > best.Most) best = (here, site.Position);
        }
        // Your people eat their own food first and then share what's left of the town stock. The townspeople eat from that the whole time
        float days = have / need;
        days += Math.Max(0, townHave - townNeed * days) / (need + townNeed);
        if (Testing) _food = $"mine {have:0.##} for {eaters} ({need:0.###} a day), town {townHave:0.##} ({townNeed:0.###} a day, {town.Count} boxes): {days:0.##} days";
        if (days > StockWarningMod.Settings.FoodDays) return null;
        string who = eaters == 1 ? "1 person" : $"{eaters} people";
        return new Warning("food", Kind.Food, "Food", have + townHave <= 0.01f ? "none left" : "for " + Days(days),
            have + townHave <= 0.01f ? $"You have {who} to feed and nothing for them to eat" : $"Everything in your storage and bags, shared by {who}{(townHave > 0 && townNeed > 0 ? " and the townspeople, who eat from the town stock" : "")}. Meat and grain that still has to be cooked doesn't count",
            days < 1, best.Most > 0 ? [best.At] : []);
    }

    internal static string Days(double days) => days < 1 ? Hours(days * 24) : days < 1.75 ? "1 day" : $"{Math.Round(days)} days";
    internal static string Hours(double hours) => hours < 1.5 ? "1 hour" : $"{Math.Round(hours)} hours";

    // ---- Stations

    void Stopped(World world, PopulationData data, List<(Machine Machine, BuildSite Site)> stations, Dictionary<string, int> stock, double now, List<Warning> list)
    {
        var found = new List<(string Name, Kind Kind, string Item, Vector3 At)>();
        var still = new HashSet<string>();
        foreach (var (machine, site) in stations)
        {
            // A well that's full of water is how it should be
            if (!_used.TryGetValue(site.Id, out double last) || machine.Data.IsAutomatic || !machine.PowerOn || machine.Broken || machine.Data.IsGenerator || machine.Craft is { Queue.Count: 0 }) continue;
            var (kind, item) = Wrong(machine, stock);
            if (kind is not { } wrong) continue;
            string key = site.Id + "|" + wrong + "|" + item;
            // One nobody has touched for a day isn't missed, but one that's already on the list stays there
            if (now - last > UsedHours && !_since.ContainsKey(key)) continue;
            still.Add(key);
            if (!_since.TryGetValue(key, out double since)) _since[key] = since = now;
            if (now - since < GraceHours) continue;
            found.Add((NameOf(site), wrong, item, site.Position));
        }
        foreach (string gone in _since.Keys.Where(k => !still.Contains(k)).ToList()) _since.Remove(gone);

        foreach (var group in found.GroupBy(f => (f.Name, f.Kind, f.Item)))
        {
            var (name, kind, item) = group.Key;
            int count = group.Count();
            string goods = item.Length == 0 ? "" : ItemName(data, item), low = Small(goods);
            list.Add(new Warning($"{kind}|{name}|{item}", kind, count > 1 ? $"{name} x{count}" : name, kind switch
            {
                Kind.Out => $"out of {low}",
                Kind.Waiting => $"needs {low}",
                Kind.NoPower => "no power",
                _ => "full",
            }, kind switch
            {
                Kind.Out => "There's none in your storage either",
                Kind.Waiting => "You have some in storage, but nobody brings it here",
                Kind.NoPower => "It's switched on, but gets no power",
                _ => goods.Length == 0 ? "Nothing gets made until someone empties it" : $"Full of {low}. Nothing gets made until someone takes it away",
            }, kind != Kind.Waiting, [.. group.Select(g => g.At)]));
        }
    }

    static (Kind?, string) Wrong(Machine machine, Dictionary<string, int> stock)
    {
        if (machine.OutputBlocked) return (Kind.Full, machine.Output!.Recipe.Item);
        var empty = machine.Inputs.Where(i => !i.Idle && i.Item.Length > 0 && i.Count == 0 && i.Level <= 0).ToList();
        if (empty.Find(i => stock.GetValueOrDefault(i.Item) == 0) is { } gone) return (Kind.Out, gone.Item);
        if (empty.Count > 0) return (Kind.Waiting, empty[0].Item);
        if (machine.Data.IsConsumer && !machine.HasPower) return (Kind.NoPower, "");
        return (null, "");
    }

    // ---- Materials that go down

    void Low(PopulationData data, List<(Machine Machine, BuildSite Site)> stations, Dictionary<string, int> all, double now, List<Warning> list)
    {
        var wanted = stations.Where(s => s.Machine.PowerOn && _used.TryGetValue(s.Site.Id, out double last) && now - last < UsedHours)
            .SelectMany(s => s.Machine.Inputs.Where(i => !i.Idle && i.Item.Length > 0).Select(i => (i.Item, s.Site))).ToLookup(x => x.Item, x => x.Site);
        if (now - _sampled >= SampleHours)
        {
            _sampled = now;
            foreach (string gone in _counts.Keys.Where(k => !wanted.Contains(k)).ToList()) _counts.Remove(gone);
            foreach (var group in wanted)
            {
                if (!_counts.TryGetValue(group.Key, out var counts)) _counts[group.Key] = counts = new();
                counts.Enqueue((now, all.GetValueOrDefault(group.Key)));
                while (now - counts.Peek().Hour > WatchHours) counts.Dequeue();
            }
        }
        foreach (var group in wanted)
        {
            if (!_counts.TryGetValue(group.Key, out var counts)) continue;
            int left = all.GetValueOrDefault(group.Key);
            var (hour, had) = counts.Peek();
            // Not when it's all gone: the station says that itself
            if (left == 0 || now - hour < LeastWatch || had - left < 2) continue;
            double hours = left / ((had - left) / (now - hour));
            if (hours > StockWarningMod.Settings.MaterialHours) continue;
            string name = ItemName(data, group.Key);
            var users = group.DistinctBy(s => s.Id).ToList();
            list.Add(new Warning("low|" + group.Key, Kind.Low, name, "for " + Hours(hours), $"{left} left at the pace of the last hours. Used by: {string.Join(", ", users.Select(NameOf).Distinct())}",
                false, [.. users.Select(s => s.Position)]));
        }
    }

    static string ItemName(PopulationData data, string record) => data.Db.Find(record)?.Name.Trim() ?? "something";
    // "out of iron plates", but names like "AI Core" keep their capitals
    static string Small(string name) => name.Length > 1 && char.IsUpper(name[1]) ? name : name.ToLowerInvariant();

    // ---- Saving: when each station was last used

    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(1);
        w.Write(_used.Count);
        foreach (var (id, hour) in _used.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            w.Write(id);
            w.Write(hour);
        }
    }

    public void Read(Stream stream)
    {
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        _used.Clear();
        if (r.ReadInt32() != 1) return;
        for (int i = r.ReadInt32(); i > 0; i--) _used[r.ReadString()] = r.ReadDouble();
    }

    // MEITOU_STOCK_TEST=1 writes the list to test.txt in the mod's folder
    string _food = "";
    static readonly bool Testing = Environment.GetEnvironmentVariable("MEITOU_STOCK_TEST") is { Length: > 0 };

    void Log(World world) => File.WriteAllText(Path.Combine(folder, "test.txt"), $"tick {world.Tick} hour {world.GameHours:0.00}, {_used.Count} used, {_counts.Count} counted\n{_food}\n"
        + string.Join("\n", Published.Select(w => $"{w.Kind} | {w.What} | {w.State} | {w.Hint} | {w.Places.Count}")) + "\n");
}
