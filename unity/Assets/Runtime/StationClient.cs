using System;
using System.Linq;
using GolemEngine.Unity;
using Roost.Net;
using UnityEngine;

[RequireComponent(typeof(GolemEntitySpawner))]
public sealed class StationClient : MonoBehaviour
{
    public const string SwiftId = "dispatch/Courier/swift", PorterId = "dispatch/Courier/porter";
    public string endpoint = "ws://127.0.0.1:8113/api/ws";
    public GolemDefinitionPrefabRegistry definitions;
    public GolemPrefabRegistry entities;
    public Camera overlook;
    public GameClient Client { get; private set; }
    public EntityManager Manager => Client?.Entities as EntityManager;
    public SyncedKeeper Self => Manager?.Get(selfId) as SyncedKeeper;
    public SyncedLever Lever { get; private set; }
    public SyncedTrolley Trolley { get; private set; }
    public string LastAction { get; private set; }
    public string Notice { get; private set; }
    public SyncedCourier Swift { get; private set; }
    public SyncedCourier Porter { get; private set; }
    public int Request { get; private set; }
    public DecisionEvent Reply { get; private set; }
    public bool Pending { get; private set; }
    bool HasSnapshot => Client != null && Client.Connected && Self != null && Lever != null && Trolley != null && Swift != null && Porter != null;
    public bool Ready => !stopped && State == "Connected" && HasSnapshot;
    public bool Near => Ready && new Vector2(Self.PosX - Lever.PosX, Self.PosZ - Lever.PosZ).sqrMagnitude <= 2.15f * 2.15f;
    public bool Holding => Ready && Trolley.DriverId == selfId;
    public bool NearTrolley => Ready && new Vector2(Self.PosX - Trolley.PosX, Self.PosZ - Trolley.PosZ).sqrMagnitude <= 1.78f * 1.78f;
    public string State { get; private set; } = "Connecting";
    public string Error { get; private set; }
    public string Transport => Client?.ConnectedTransport;
    public int Replies { get; private set; }
    long selfId, driver;
    float retryAt, timeout, nextMove, sentAt, noticeUntil;
    bool stopped, focused = true;
    Vector2 last;
    EventManager events;
    int attempts;

    public void CheckMappings()
    {
        if (!entities || !entities.GetPrefab("Lever") || !entities.GetPrefab("Trolley") || !entities.GetPrefab("Keeper") || !definitions)
            throw new InvalidOperationException("Missing Lever, Trolley, Keeper or definition registry");
        definitions.Validate();
        var a = definitions.GetPrefab("Courier", SwiftId);
        var b = definitions.GetPrefab("Courier", PorterId);
        if (!a || !b || a == b || !a.GetComponent<CourierView>() || !b.GetComponent<CourierView>() ||
            !a.GetComponent<GolemTransformBinding>() || !b.GetComponent<GolemTransformBinding>())
            throw new InvalidOperationException("Assign separate Swift and Porter views");
    }

    void Start()
    {
        Application.runInBackground = true;
        var url = Environment.GetEnvironmentVariable("ROOST_URL");
        if (!string.IsNullOrEmpty(url)) endpoint = url;
        try
        {
            CheckMappings();
            Client = ClientFactory.CreateClient();
            var spawner = GetComponent<GolemEntitySpawner>();
            spawner.UseDefinitions<SyncedCourier>("Courier", c => c.DefinitionId, definitions);
            spawner.Bind(Manager);
            events = (EventManager)Client.Events;
            events.OnWelcome(e => selfId = e.KeeperId);
            events.OnDecision(e =>
            {
                if (e.Request != Request || !Pending) return;
                Reply = e;
                Replies++;
                Pending = false;
                if (e.Outcome != "Accepted" && e.Outcome != "Holding" && e.Outcome != "Parked")
                    Inform(e.Outcome);
            });
            Client.DisconnectedEvent += Lost;
            Retry();
        }
        catch (Exception e)
        {
            stopped = true;
            Error = e.Message;
            State = "Configuration error";
            Debug.LogException(e);
        }
    }

    void Clear()
    {
        Manager?.Clear();
        selfId = driver = 0;
        Lever = null;
        Trolley = null;
        Notice = LastAction = null;
        Swift = Porter = null;
        Pending = false;
        Reply = null;
        last = Vector2.zero;
    }

    void Lost(GolemDisconnectInfo info)
    {
        if (stopped) return;
        Clear();
        State = "Disconnected";
        Error = "Connection lost · R to retry";
        retryAt = Time.unscaledTime + Mathf.Min(8, attempts + 2);
    }

    public void Retry()
    {
        if (stopped) return;
        Client.Disconnect();
        Clear();
        Error = null;
        State = attempts++ == 0 ? "Connecting" : "Reconnecting";
        retryAt = float.PositiveInfinity;
        timeout = Time.unscaledTime + 8;
        Client.Connect(new GolemConnectOptions(endpoint, GolemConnectOptions.TransportWebSocket));
    }

    void Inform(string message)
    {
        Notice = message;
        noticeUntil = Time.unscaledTime + 1.6f;
    }

    int BeginRequest(string action)
    {
        sentAt = Time.unscaledTime;
        LastAction = action;
        Pending = true;
        Reply = null;
        Notice = null;
        return ++Request;
    }

    public void Pull()
    {
        if (!Ready || Pending || Lever.Active) return;
        if (Holding) { Inform("Park the trolley with F first"); return; }
        if (!Near) { Inform("Move closer to the lever"); return; }
        int request = BeginRequest($"PullLever #{Lever.EntityId}");
        ClientFactory.SendPullLever(Client, selfId, Lever.EntityId, request);
    }

    public void HandleTrolley()
    {
        if (!Ready || Pending) return;
        if (!Holding && !NearTrolley) { Inform("Move closer to the trolley"); return; }
        int request = BeginRequest($"HandleTrolley #{Trolley.EntityId}");
        ClientFactory.SendHandleTrolley(Client, selfId, request, !Holding, Trolley.EntityId);
    }

    public void Walk(Vector2 intent)
    {
        if (!Ready) return;
        last = intent;
        nextMove = Time.unscaledTime + .095f;
        ClientFactory.SendWalk(Client, selfId, intent.x, intent.y);
    }

    void OnApplicationFocus(bool value)
    {
        focused = value;
        if (!value) Walk(Vector2.zero);
    }

    void Update()
    {
        if (stopped) return;
        float now = Time.unscaledTime;
        overlook.orthographicSize = Mathf.Max(6.39f, 10.36f / overlook.aspect);
        if (!Ready)
        {
            if (Input.GetKeyDown(KeyCode.R) || now >= retryAt) { Retry(); return; }
            if (State == "Disconnected") return;
            foreach (var entity in Manager.GetAll().Values)
            {
                if (entity is SyncedLever lever) Lever = lever;
                if (entity is SyncedTrolley trolley) Trolley = trolley;
                if (entity is SyncedCourier c)
                {
                    if (c.DefinitionId == SwiftId) Swift = c;
                    else if (c.DefinitionId == PorterId) Porter = c;
                    else { Error = "Unknown Courier · " + c.DefinitionId; stopped = true; return; }
                }
            }
            if (HasSnapshot)
            {
                State = "Connected";
                attempts = 1;
                var marker = GetComponentsInChildren<KeeperView>().FirstOrDefault(k => k.Entity == Self);
                if (marker) marker.GetComponent<Clockwork>().localMarker.SetActive(true);
            }
            else if (now > timeout)
            {
                Client.Disconnect();
                Lost(default);
            }
            return;
        }
        if (Pending && now - sentAt > 4) { Retry(); return; }
        if (Notice != null && now > noticeUntil) Notice = null;
        if (Trolley.DriverId != driver)
        {
            var cart = GetComponentInChildren<LuggageTrolley>();
            if (cart)
            {
                driver = Trolley.DriverId;
                foreach (var keeper in GetComponentsInChildren<KeeperView>())
                    keeper.GetComponent<Clockwork>().FaceTarget = keeper.Entity?.EntityId == driver ? cart.transform : null;
            }
        }
        if (!focused) return;
        if (Input.GetKeyDown(KeyCode.F)) HandleTrolley();
        if (Input.GetKeyDown(KeyCode.E)) Pull();
        float Axis(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1 : 0;
        float x = Axis(KeyCode.D, KeyCode.RightArrow) - Axis(KeyCode.A, KeyCode.LeftArrow);
        float z = Axis(KeyCode.W, KeyCode.UpArrow) - Axis(KeyCode.S, KeyCode.DownArrow);
        var intent = new Vector2(x, z).normalized;
        if (last != intent || intent != Vector2.zero && now >= nextMove) Walk(intent);
    }

    void OnDestroy()
    {
        stopped = true;
        if (Client == null) return;
        Client.DisconnectedEvent -= Lost;
        events.OnWelcome(null);
        events.OnDecision(null);
        Client.Disconnect();
        Clear();
        Manager.OnSpawn(null);
        Manager.OnUpdate(null);
        Manager.OnRemove(null);
    }
}
