using System.Numerics;
using System.Runtime.CompilerServices;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;

namespace StockWarning;

// The list. Runs on the interface thread and reads what the simulation published. All sizes are for a normal screen and get multiplied by the canvas scale
sealed class StockPanel(ModContext context)
{
    const float Width = 300, RowH = 27, HeadH = 20, Pad = 7, Top = 300, Side = 16, HideW = 42;
    const int MostRows = 6;

    readonly HashSet<string> _hidden = [];
    readonly Dictionary<string, int> _turn = [];    // which of its stations a line showed last
    IReadOnlyList<Warning> _listed = [];
    IReadOnlyList<Warning>? _heard;
    Vector3? _goTo;
    int _loaded = -1;
    bool _food;

    public void Frame(ModFrame frame)
    {
        if (_goTo is { } at)
        {
            _goTo = null;
            try { Move(frame, at); }
            catch (Exception e) when (e is MissingMemberException or TypeLoadException) { context.LogError("Can't move the camera in this Meitou version."); }
        }
        if (_loaded != StockSystem.Loaded)
        {
            _loaded = StockSystem.Loaded;
            _hidden.Clear();
            _turn.Clear();
            _food = false;
        }
        var list = StockSystem.Published;
        if (ReferenceEquals(list, _heard)) return;
        _heard = list;
        // A line you hid comes back once the trouble went away and starts again
        _hidden.RemoveWhere(k => list.All(w => w.Key != k));
        var food = list.FirstOrDefault(w => w.Kind == Kind.Food);
        if (food is not null && !_food && StockWarningMod.Settings.Say)
            frame.Notify(food.State == "none left" ? "You're out of food." : $"Your food lasts {food.State}.", error: true);
        _food = food is not null;
    }

    // A panel of the game's own, so the player can move, scale and hide it with Edit HUD layout
    public void Register() => context.MeitouUi.AddHudDock("stock", new MeitouDockOptions("Stock Warning", Width, 3 * RowH, HudAnchor.TopRight, -Side, Top)
    {
        Measure = _ => Height() is > 0 and var h ? new Vector2(Width, h) : null,
    }, (_, canvas, rect) => Rows(canvas, rect));

    float Height()
    {
        _listed = [.. StockSystem.Published.Where(w => !_hidden.Contains(w.Key))];
        return _listed.Count == 0 ? 0 : HeadH + Math.Min(_listed.Count, MostRows) * RowH + 2 * Pad + (_listed.Count > MostRows ? 18 : 0);
    }

    void Rows(IMeitouCanvas c, UiRect plate)
    {
        float s = c.Scale, x = plate.X + Pad * s, w = plate.Width - 2 * Pad * s, hide = HideW * s, gap = 3 * s;
        var t = c.Tokens;
        Look.Heading(c, "Running low", x + 2 * s, plate.Y + (Pad + 1) * s);
        plate = new UiRect(plate.X, plate.Y + HeadH * s, plate.Width, plate.Height - HeadH * s);
        int rows = Math.Min(_listed.Count, MostRows);
        for (int i = 0; i < rows; i++)
        {
            var line = _listed[i];
            float y = plate.Y + (Pad + i * RowH) * s, h = (RowH - 3) * s, room = w - hide - gap;
            string tip = line.Hint + (line.Places.Count switch { 0 => "", 1 => ". Click to go there", _ => ". Click to go there, and again for the next one" });
            // Only a line with somewhere to go looks like a button
            if (line.Places.Count == 0) c.Tooltip(new UiRect(x, y, room, h), tip);
            else if (c.Button("line" + i, new UiRect(x, y, room, h), "", tooltip: tip))
            {
                int turn = _turn.GetValueOrDefault(line.Key) % line.Places.Count;
                _turn[line.Key] = turn + 1;
                _goTo = line.Places[turn];
            }
            float state = Look.Measure(c, line.State, 12);
            c.Text(Look.Fit(c, line.What, room - state - 24 * s, 12), x + 8 * s, y + 5 * s, 12, t.Main);
            c.Text(line.State, x + room - state - 8 * s, y + 5 * s, 12, line.Bad ? t.BadBright : t.BrassLight);
            if (c.Button("hide" + i, new UiRect(x + w - hide, y, hide, h), "Hide", tooltip: "Hide this line until it's solved and happens again")) _hidden.Add(line.Key);
        }
        if (_listed.Count > rows) c.Text($"and {_listed.Count - rows} more", x + 8 * s, plate.Y + (Pad + rows * RowH) * s, 11, t.GreyedBright);
    }

    // The game has no call for this for mods, so a version that changed it just doesn't move
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Move(ModFrame frame, Vector3 at)
    {
        var camera = frame._host.Session.Camera;
        var view = camera.Current;
        frame.Ui.Follow = null;
        camera.Place(new Vector2(at.X, at.Z), view.Yaw, view.Pitch, view.Distance, at.Y);
    }
}
