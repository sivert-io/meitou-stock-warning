using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Population;

namespace StockWarning;

// Stock warning: a small list that tells you early when food or materials run out, or a station has stopped
public sealed class StockWarningMod : IMod
{
    internal static readonly StockWarningSettings Settings = new();

    public void Initialize(ModContext context)
    {
        Look.Warm();
        context.AddSettings(Settings);
        context.RegisterSnapshotExtra("stockwarning.view", new SharedCodec<(IReadOnlyList<Warning> Warnings, int Loaded)>());
        context.AddSystem("stockwarning", build =>
        {
            var population = build.Find<PopulationSystem>();
            return new StockClans(() => new StockSystem(population, context.Folder));
        }, SystemAnchor.End);
        context.AddFrame(frame => StockSystem.Receive(frame.Snapshot));
        var panel = new StockPanel(context);
        context.AddFrame(panel.Frame);
        panel.Register();
    }
}

// Shown in the game under Settings, Mods
public sealed class StockWarningSettings
{
    [Setting("Food warning (days)", Hint = "Tells you when the food you have lasts this many in-game days or less", Min = 0, Max = 10, Step = 1)]
    public int FoodDays { get; set; } = 3;

    [Setting("Material warning (hours)", Hint = "Tells you when something your stations use runs out within this many in-game hours. 0: only when it's gone", Min = 0, Max = 48, Step = 4)]
    public int MaterialHours { get; set; } = 12;

    [Setting("Stations that stopped", Hint = "Lists stations that are out of materials, full or without power. Only the ones you've used in the last day")]
    public bool Stations { get; set; } = true;

    [Setting("Say when food runs low", Hint = "Also shows a message the first time food drops below your limit")]
    public bool Say { get; set; } = true;
}
