using UnityEngine;
using Roost.Net;

// All coordinates are on a 720-high canvas. The camera keeps the whole apron
// in frame. Text is rasterised at the actual display resolution.
public sealed class Postmark : MonoBehaviour
{
    public Font title, mono;
    public StationClient link;
    public bool Inside { get; set; }
    public bool Hidden { get; set; }
    public bool SelectPorter { get; set; }
    float scale, width;
    GUIStyle text;
    static Color Paint(string code)
    {
        ColorUtility.TryParseHtmlString("#" + code, out var c);
        return c;
    }
    static readonly Color Ink = Paint("102832F7"), Ivory = Paint("FFF1D0"), Gold = Paint("FFB52E"),
        Mint = Paint("39CCAA"), Muted = Paint("ACCAD0"), Coral = Paint("F57558"), Rule = Paint("31515B");
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H)) Hidden = !Hidden;
        if (Input.GetKeyDown(KeyCode.I)) { Inside = !Inside; Hidden = false; }
        if (Inside && Input.GetKeyDown(KeyCode.Tab)) SelectPorter = !SelectPorter;
        if (Inside && Input.GetKeyDown(KeyCode.Alpha1)) SelectPorter = false;
        if (Inside && Input.GetKeyDown(KeyCode.Alpha2)) SelectPorter = true;
    }
    Rect Area(float x, float y, float w, float h) => new Rect(Mathf.Round(x * scale), Mathf.Round(y * scale), Mathf.Round(w * scale), Mathf.Round(h * scale));
    void Panel(float x, float y, float w, float h, Color c, float radius = 0)
        => GUI.DrawTexture(Area(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius * scale);
    void Label(float x, float y, float w, float h, string s, int size, Color c, bool bold = false, bool center = false)
    {
        text.font = bold ? title : mono;
        text.fontSize = Mathf.RoundToInt(size * scale);
        text.normal.textColor = c;
        text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(Area(x, y, w, h), s, text);
    }
    void Key(float x, float y, string key, float w = 25, bool action = false)
    {
        Panel(x, y, w, 24, action ? Gold : Ivory, 5);
        Label(x, y - 1, w, 24, key, 15, Ink, true, true);
    }
    void Diamond(float x, float y)
    {
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 9; j++)
                if (Insignia.Rows[i][j] == '#') Panel(x + j * 4, y + i * 4, 4.1f, 4.1f, i == 4 && j == 4 ? Mint : Ivory);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        text ??= new GUIStyle { clipping = TextClipping.Clip };
        scale = Mathf.Min(Screen.height / 720f, Screen.width / 1060f);
        width = Screen.width / scale;
        float h = Screen.height / scale;
        bool ready = link.Ready;
        if (!string.IsNullOrEmpty(link.Error) || link.Lever?.Blocked == true)
        {
            Panel(width / 2 - 238, 22, 476, 44, Ink, 10);
            Label(width / 2 - 233, 22, 466, 44, link.Error ?? "Route blocked · Move the trolley and retry", 17, Coral, true, true);
        }
        else if (!Hidden && !string.IsNullOrEmpty(link.Notice))
        {
            Panel(width / 2 - 154, 22, 308, 44, Ink, 10);
            Label(width / 2 - 152, 22, 304, 44, link.Notice, 17, Ivory, true, true);
        }
        if (Hidden) return;
        Panel(24, 22, 245, 80, Ink, 12);
        Diamond(41, 44);
        Panel(92, 38, 1, 48, Rule);
        Label(108, 33, 157, 20, "GOLEM DISPATCH / 03", 12, Mint);
        Label(107, 49, 160, 40, "Cloud Roost", 28, Ivory, true);
        string transport = link.Transport;
        if (transport == "websocket") transport = "WebSocket";
        var connection = ready ? "Connected / " + transport : link.State;
        Panel(width - 269, 22, 245, 44, Ink, 11);
        Panel(width - 251, 39, 10, 10, ready ? Mint : Coral, 5);
        Label(width - 230, 22, 203, 44, connection, 14, Ivory);
        float left = width / 2 - 312, y = h - 62;
        Panel(left, y, 624, 44, Ink, 11);
        Key(left + 13, y + 10, "WASD", 57);
        Label(left + 80, y, 57, 44, link.Holding ? "Roll" : "Move", 16, Ivory, true);
        Key(left + 138, y + 10, "E", 25, true);
        Label(left + 172, y, 60, 44, "Lever", 16, Ivory, true);
        Key(left + 232, y + 10, "F");
        Label(left + 266, y, 90, 44, link.Holding ? "Park" : "Trolley", 16, Ivory, true);
        Key(left + 342, y + 10, "I");
        Label(left + 377, y, 110, 44, "Inside Golem", 16, Ivory, true);
        Key(left + 490, y + 10, "H");
        Label(left + 524, y, 97, 44, "Hide HUD", 16, Ivory, true);
        if (!ready) return;
        var lever = link.Lever;
        var cart = link.Trolley;
        void Prompt(float x, float z, string key, string verb, bool action, bool active)
        {
            var anchor = link.overlook.WorldToScreenPoint(new Vector3(x, 0, z));
            float a = anchor.x / scale, b = Mathf.Min(h - 116, (Screen.height - anchor.y) / scale + 35);
            for (int j = 0; j < 8; j++) Panel(a - j, b - 7 + j, j * 2 + 1, 2, Ink);
            Panel(a - 80, b, 160, 42, Ink, 10);
            if (action) Key(a - 69, b + 9, key, 27, key == "E");
            else Panel(a - 62, b + 16, 10, 10, active ? Mint : Coral, 5);
            Label(a - 32, b - 1, 110, 42, verb, 17, Ivory, true);
        }
        if (!link.Holding && (!link.NearTrolley || link.Near))
        {
            string verb = lever.Active ? "In transit" : !link.Near ? "Move closer" :
                link.Pending ? "Request sent" : cart.Updating ? "Updating" :
                lever.Blocked ? "Retry route" : lever.Trip > 0 ? "Call back" : "Pull lever";
            Prompt(lever.PosX, lever.PosZ, "E", verb, link.Near && !lever.Active && !cart.Updating && !link.Pending, lever.Active);
        }
        if (link.NearTrolley && !link.Holding && (!link.Near || Mathf.Abs(cart.PosX - lever.PosX) > 3.1f))
            Prompt(cart.PosX, cart.PosZ, "F", cart.DriverId == 0 ? "Take trolley" : "In use", cart.DriverId == 0 && !link.Pending, true);
        if (link.Holding && link.Notice == null && !lever.Blocked)
        {
            Panel(width / 2 - 139, 22, 278, 44, Ink, 10);
            Key(width / 2 - 126, 32, "WASD", 57);
            Label(width / 2 - 60, 22, 79, 44, "Roll", 17, Ivory, true);
            Key(width / 2 + 5, 32, "F");
            Label(width / 2 + 39, 22, 92, 44, "Park here", 17, Ivory, true);
        }
        if (Inside) Inspect(link.Swift.PosX > 3.9f || link.Porter.PosX > 3.9f ? 24 : width - 361, 112);
    }

    void Inspect(float x, float y)
    {
        var c = SelectPorter ? link.Porter : link.Swift;
        var lever = link.Lever;
        Panel(x, y, 337, 428, Ink, 12);
        Label(x + 18, y + 10, 199, 37, "Inside Golem", 23, Ivory, true);
        Label(x + 213, y + 13, 115, 31, "TAB  /  swap", 13, Mint);
        for (int i = 0; i < 2; i++)
        {
            SyncedCourier item = i == 0 ? link.Swift : link.Porter;
            float a = x + 17 + 155 * i;
            Panel(a, y + 55, 147, 56, item == c ? Rule : Ink, 7);
            Label(a + 10, y + 58, 137, 24, (i == 0 ? "1  SWIFT" : "2  PORTER"), 14, item == c ? Mint : Muted);
            Label(a + 10, y + 81, 137, 24, "Courier #" + item.EntityId, 16, Ivory, true);
        }
        Label(x + 18, y + 119, 309, 29, c.DefinitionId, 16, Mint);
        void Row(int index, string name, string value, Color color)
        {
            float b = y + 154 + index * 26;
            Label(x + 18, b, 108, 25, name, 13, Muted);
            Label(x + 129, b, 202, 25, value, 14, color);
        }
        Row(0, "Prefab", link.definitions.GetPrefab("Courier", c.DefinitionId).name + ".prefab", Ivory);
        Row(1, "Server speed", c.Speed.ToString("0.##") + " m/s", Ivory);
        Row(2, "Pad (x, z)", $"{c.GoalX:0.00}, {c.GoalZ:0.00}", Ivory);
        Row(3, "Status", lever.Blocked ? "Interrupted" : c.Travelling ? "Travelling" : "Settled", Mint);
        var cart = link.Trolley;
        Row(4, "Trolley", cart.DriverId == 0 ? "Parked" : $"Keeper #{cart.DriverId}", Ivory);
        Row(5, "Nav surface", $"v{cart.SurfaceRevision}  /  {(cart.Updating ? "updating" : "ready")}", cart.Updating ? Gold : Mint);
        Panel(x + 18, y + 312, 300, 1, Rule);
        y += 46;
        var reply = link.Reply;
        Label(x + 18, y + 275, 302, 26, link.LastAction != null ?
            $"Keeper #{link.Self.EntityId} → {link.LastAction}" : "E  PullLever  /  F  HandleTrolley", 13, Ivory);
        Label(x + 18, y + 302, 305, 26, link.Pending ? "Request pending" : reply != null ?
            $"Reply {reply.Request} · {reply.Outcome} · trip {reply.Trip}" : "No local reply", 14, link.Pending ? Gold : Mint);
        Label(x + 18, y + 334, 310, 30, $"Synced trip {lever.Trip}  /  {(lever.Blocked ? "blocked" : lever.Active ? "in transit" : "settled")}", 14, Ivory);
    }
}
