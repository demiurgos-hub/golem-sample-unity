using System;
using System.Collections;
using System.Linq;
using GolemEngine.Unity;
using NUnit.Framework;
using Roost.Net;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class CrossingTests
{
    static IEnumerator Until(Func<bool> ready, string message, float seconds = 9)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!ready())
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, message);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TwoVisitorsAndLateRejoin()
    {
        yield return SceneManager.LoadSceneAsync("CloudRoost");
        var link = UnityEngine.Object.FindFirstObjectByType<StationClient>();
        yield return Until(() => link.Ready && !link.Lever.Active, "Start the Go server on ROOST_URL");
        long old = link.Self.EntityId;
        Assert.AreEqual("websocket", link.Transport);
        var swift = link.GetComponentsInChildren<CourierView>().Single(v => v.Entity == link.Swift);
        var porter = link.GetComponentsInChildren<CourierView>().Single(v => v.Entity == link.Porter);
        Assert.IsTrue(swift.name.StartsWith("Swift"));
        Assert.IsTrue(porter.name.StartsWith("Porter"));
        var start = swift.transform.position;
        var pack = porter.transform.position;
        int trip = link.Lever.Trip;

        var peer = ClientFactory.CreateClient();
        var world = (EntityManager)peer.Entities;
        long other = 0;
        var events = (EventManager)peer.Events;
        events.OnWelcome(e => other = e.KeeperId);
        DecisionEvent reply = null;
        events.OnDecision(e => reply = e);
        SyncedLever Lever() => world.Get(link.Lever.EntityId) as SyncedLever;
        try
        {
            peer.Connect(new GolemConnectOptions(link.endpoint, "websocket"));
            yield return Until(() => other > 0 && Lever() != null && link.Manager.Get(other) != null, "Peer did not join");
            Assert.AreNotEqual(old, other);
            Assert.AreEqual(2, link.GetComponentsInChildren<KeeperView>().Length);
            // Both visitors pull in the same frame. Only one request may win.
            link.Pull();
            ClientFactory.SendPullLever(peer, other, link.Lever.EntityId, 1);
            yield return Until(() => link.Reply != null && reply != null && link.Lever.Active && Lever().Active, "Missing decisions");
            CollectionAssert.AreEquivalent(new[] { "Accepted", "In transit" }, new[] { link.Reply.Outcome, reply.Outcome });
            Assert.AreEqual(trip + 1, link.Lever.Trip);
            Assert.AreEqual(link.Lever.Trip, Lever().Trip);
            yield return Until(() => Vector3.Distance(pack, porter.transform.position) > .95f, "Porter did not move");
            Assert.Greater(Vector3.Distance(start, swift.transform.position), 1.45f);
            Assert.AreEqual(1, link.GetComponentInChildren<DispatchLever>().Pulls);

            link.Retry();
            yield return Until(() => link.Ready && link.Self.EntityId != old && world.Get(old) == null, "Stale avatar");
            yield return null;
            Assert.IsTrue(swift == null && porter == null);
            Assert.IsTrue(link.Lever.Active, "Late join lost live dispatch");
            Assert.AreEqual(trip + 1, link.Lever.Trip);
            Assert.AreEqual(0, link.GetComponentInChildren<DispatchLever>().Pulls);
            Assert.AreEqual(2, link.GetComponentsInChildren<CourierView>().Length);
            Assert.AreEqual(2, link.GetComponentsInChildren<KeeperView>().Length);
            yield return Until(() => !link.Swift.Travelling && link.Porter.Travelling, "Swift should arrive first");
            yield return Until(() => !link.Lever.Active && !Lever().Active, "Porter failed to settle", 15);
            Assert.IsFalse(link.Lever.Blocked);
            Assert.AreEqual(link.Porter.GoalX, link.Porter.PosX, .15f);
            Assert.AreEqual(link.Swift.GoalX, link.Swift.PosX, .15f);
            reply = null;
            ClientFactory.SendPullLever(peer, other, link.Lever.EntityId, 2);
            yield return Until(() => reply != null && link.Lever.Trip == trip + 2, "Other visitor could not recall");
            Assert.AreEqual("Accepted", reply.Outcome);
            Assert.AreEqual(1, link.GetComponentInChildren<DispatchLever>().Pulls);
            Assert.AreEqual(1, link.Replies);
            // No refresh or release from this visitor. The authoritative
            // keeper must coast only to the six-tick expiry, then stop.
            var peerKeeper = (SyncedKeeper)link.Manager.Get(other);
            float initialX = peerKeeper.PosX;
            ClientFactory.SendWalk(peer, other, 1, 0);
            yield return Until(() => peerKeeper.PosX > initialX + .25f, "Intent not applied");
            yield return new WaitForSecondsRealtime(.55f);
            float atExpiry = peerKeeper.PosX;
            Assert.LessOrEqual(atExpiry - initialX, 7 * 3.8f / 20 + .001f); // initial tick and six refresh ticks
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(atExpiry, peerKeeper.PosX, .001f);
            ClientFactory.SendWalk(peer, other, -1, 0);
            ClientFactory.SendWalk(peer, other, 0, 0);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.Less(atExpiry - peerKeeper.PosX, .4f);
            Assert.AreEqual(1, link.GetComponentsInChildren<Clockwork>().Count(r => r.localMarker && r.localMarker.activeSelf));
            // The second keeper takes the trolley, parks, and then moves it
            // into the porter's path while the first keeper dispatches.
            var cart = link.Trolley;
            var remoteCart = (SyncedTrolley)world.Get(cart.EntityId);
            int revision = cart.SurfaceRevision;
            ClientFactory.SendWalk(peer, other, 1, 0);
            yield return Until(() => peerKeeper.PosX >= .15f, "Could not reach the luggage rack");
            ClientFactory.SendWalk(peer, other, 0, 0);
            ClientFactory.SendHandleTrolley(peer, other, 3, true, cart.EntityId);
            yield return Until(() => cart.DriverId == other && remoteCart.DriverId == other, "Pickup not shared");
            ClientFactory.SendHandleTrolley(peer, other, 4, false, cart.EntityId);
            yield return Until(() => cart.DriverId == 0 && remoteCart.DriverId == 0, "Park not shared");
            yield return Until(() => !link.Lever.Active, "Return did not settle", 14);
            Assert.IsFalse(link.Lever.Blocked);
            yield return new WaitForSecondsRealtime(.25f);
            ClientFactory.SendHandleTrolley(peer, other, 5, true, cart.EntityId);
            yield return Until(() => cart.DriverId == other, "Could not take trolley again");
            link.Pull();
            yield return Until(() => link.Lever.Active && link.Lever.Trip == trip + 3, "Missing third trip");
            for (int i = 0; i < 12; i++)
            {
                ClientFactory.SendWalk(peer, other, 0, 1);
                yield return new WaitForSecondsRealtime(.1f);
            }
            ClientFactory.SendWalk(peer, other, 0, 0);
            yield return Until(() => cart.PosZ > -2.7f && !cart.Updating && cart.SurfaceRevision > revision
                && remoteCart.SurfaceRevision == cart.SurfaceRevision, "Trolley did not change navigation");
            Assert.AreEqual(cart.PosZ, remoteCart.PosZ, .01f);
            Assert.AreEqual(2, link.GetComponentInChildren<DispatchLever>().Pulls);
            yield return Until(() => link.Lever.Blocked || link.Porter.PosZ > 2, "Porter failed to detour", 14);
            Assert.IsFalse(link.Lever.Blocked);
            Debug.Log($"Porter detoured to z={link.Porter.PosZ} on surface {cart.SurfaceRevision}");
            yield return Until(() => !link.Lever.Active, "Detour did not settle", 15);
            Assert.IsFalse(link.Lever.Blocked);
            Assert.AreEqual(link.Porter.GoalX, link.Porter.PosX, .15f);
            Debug.Log($"Shared trips {trip + 1}, {trip + 2}. Keeper {old} replaced by {link.Self.EntityId}. Peer {other} recalled.");
        }
        finally
        {
            peer.Disconnect();
            world.Clear();
        }
        yield return Until(() => link.Manager.Get(other) == null && link.Trolley.DriverId == 0, "Peer did not release cart on exit");
        yield return null;
        Assert.AreEqual(1, link.GetComponentsInChildren<KeeperView>().Length);
        UnityEngine.Object.Destroy(link.gameObject);
        yield return null;
    }
}
