// Package roost owns one ephemeral station. After seeding, only Golem's tick
// callbacks (including connection hooks and command dispatch) mutate it.
package roost

import (
	"fmt"
	"log"
	"math"
	"os"
	"path/filepath"

	"github.com/demiurgos-hub/golem-engine/golem"
	"github.com/demiurgos-hub/golem-engine/golem/content"
	"github.com/demiurgos-hub/golem-engine/golem/nav/surface"
	net "golem-sample-unity/internal/generated"
)

const (
	padX         = 6.15
	padZ         = 1.57
	leverX       = -3.48
	leverZ       = -4.13
	cartX        = 1.75
	cartZ        = -4.46
	trolleyReach = 1.78
	reach        = 2.15
)

type visitor struct {
	keeper             *net.SyncedKeeper
	dx, dz             float32
	lastMove, nextPull uint64
	request            int32
	nextTake           uint64
	moves              int
}

type Station struct {
	rt       *net.Runtime
	lever    *net.SyncedLever
	cart     *net.SyncedTrolley
	floor    *terrace
	couriers []*net.SyncedCourier
	visitors map[int64]*visitor
	east     bool // last fully settled perch
	deadline uint64
}

func New(rt *net.Runtime) *Station {
	s := &Station{rt: rt, visitors: make(map[int64]*visitor)}
	rt.Server.OnConnect(s.join)
	rt.Server.OnDisconnect(func(session *golem.Session) { s.leave(session.ID) }) // SpawnAvatar owns despawn
	rt.Commands.OnHandleTrolley(s.handleTrolley)
	rt.Commands.OnWalk(s.walk)
	rt.Commands.OnPullLever(s.pull)
	rt.Commands.BindAllHandlers(nil)
	rt.Server.OnTick(s.tick)
	return s
}

func definitions(root string) (*net.Definitions, error) {
	f, err := os.Open(filepath.Join(root, "internal/generated/ContentDefinitions.json"))
	if err != nil {
		return nil, err
	}
	defer f.Close()
	return net.LoadDefinitions(f, content.Options{})
}

func (s *Station) Seed(root string) error {
	if s.lever != nil {
		return fmt.Errorf("station already seeded")
	}
	defs, err := definitions(root)
	if err != nil {
		return err
	}
	floor, err := buildSurface(root)
	if err != nil {
		return fmt.Errorf("terrace: %w", err)
	}
	srv := s.rt.Server
	s.floor = floor
	if err = srv.SetSurfaceNavigation(floor.Backend(), golem.NavigationConfig{}); err != nil {
		return err
	}
	s.lever = net.NewSyncedLever(leverX, 0, leverZ, 0, false, false)
	if err = srv.CreateEntity(s.lever); err != nil {
		return err
	}
	s.cart = net.NewSyncedTrolley(cartX, 0, cartZ, 0, int32(floor.Revision()), false)
	if err = srv.CreateEntity(s.cart); err != nil {
		return err
	}
	for _, pad := range []struct {
		id string
		z  float32
	}{{"dispatch/Courier/swift", padZ}, {"dispatch/Courier/porter", -padZ}} {
		d, ok := defs.LookupCourier(pad.id)
		if !ok || d.Factory() != "courier" || !(d.Speed() >= .5 && d.Speed() <= 6) {
			return fmt.Errorf("invalid courier definition %s", pad.id)
		}
		c := net.NewSyncedCourier(-padX, 0, pad.z, d.ID(), d.Speed(), -padX, pad.z, false)
		if err = srv.CreateEntity(c); err != nil {
			return err
		}
		err = srv.AttachNavigation(c.EntityID(), golem.NavigationAgentConfig{
			Profile: "courier", Speed: float64(d.Speed()), Acceleration: 12, StoppingDistance: .04,
			Projection: surface.ProjectionOptions{Horizontal: .35, Vertical: .35}, SupportTolerance: .12,
		})
		if err != nil {
			return err
		}
		s.couriers = append(s.couriers, c)
		log.Printf("Courier #%d %s %.2f m/s", c.EntityID(), d.ID(), c.Speed())
	}
	return nil
}

func (s *Station) Close() {
	if s.floor != nil {
		s.floor.Close()
	}
}

func (s *Station) leave(id int64) {
	if v := s.visitors[id]; v != nil && s.cart.DriverId() == v.keeper.EntityID() {
		s.cart.SetDriverId(0)
	}
	delete(s.visitors, id)
}

func (s *Station) join(sess *golem.Session) {
	// Reuse a vacant badge on reconnect, so the two starting positions stay distinct.
	used := map[int32]bool{}
	for _, v := range s.visitors {
		used[v.keeper.Badge()] = true
	}
	var badge int32
	for used[badge] {
		badge++
	}
	spawn := s.spawnPoint(badge)
	k := net.NewSyncedKeeper(spawn.x, 0, spawn.z, badge)
	if err := s.rt.Server.SpawnAvatar(sess, k, golem.AvatarOptions{}); err != nil {
		log.Print(err)
		return
	}
	s.visitors[sess.ID] = &visitor{keeper: k}
	if err := s.rt.Events.SendWelcome(sess.ID, k.EntityID()); err != nil {
		log.Print(err)
	}
}

func (s *Station) owned(id int64, k *net.SyncedKeeper) *visitor {
	v := s.visitors[id]
	if v == nil || v.keeper != k {
		return nil
	}
	if owner, ok := s.rt.Server.Owner(k.EntityID()); !ok || owner != id {
		return nil
	}
	return v
}

func (s *Station) walk(id int64, k *net.SyncedKeeper, cmd *net.WalkCommand) {
	v := s.owned(id, k)
	if v == nil {
		return
	}
	now := s.rt.Server.Tick()
	if v.lastMove != now {
		v.moves = 0
	}
	// Comparisons reject infinities and NaNs. Never rate-limit a release.
	if !(cmd.Dx*cmd.Dx+cmd.Dz*cmd.Dz <= 1.001) {
		return
	}
	if v.moves >= 3 && (cmd.Dx != 0 || cmd.Dz != 0) {
		return
	}
	v.moves++
	v.dx, v.dz, v.lastMove = cmd.Dx, cmd.Dz, now
}

func (s *Station) pull(id int64, k *net.SyncedKeeper, cmd *net.PullLeverCommand) {
	v := s.owned(id, k)
	if v == nil || cmd.Request <= v.request {
		return
	}
	v.request = cmd.Request
	now := s.rt.Server.Tick()
	outcome := "Slow down"
	if now >= v.nextPull {
		v.nextPull = now + 5
		outcome = s.depart(k, cmd.LeverId)
	}
	if err := s.rt.Events.SendDecision(id, outcome, cmd.Request, s.lever.Trip()); err != nil {
		log.Print(err)
	}
}

// The first valid command sets Active before the next command in the same tick.
func (s *Station) depart(k *net.SyncedKeeper, target int64) string {
	x, _, z := k.Position3D()
	if target != s.lever.EntityID() {
		return "Unknown lever"
	}
	if !(math.Hypot(float64(x-leverX), float64(z-leverZ)) <= reach) {
		return "Move closer"
	}
	if s.cart.DriverId() != 0 && s.cart.DriverId() == k.EntityID() {
		return "Park trolley"
	}
	if s.cart.Updating() {
		return "Updating route"
	}
	if s.lever.Active() {
		return "In transit"
	}
	goal := float32(padX)
	if s.east {
		goal = -goal
	}
	for _, c := range s.couriers {
		err := s.rt.Server.SetNavigationDestination(c.EntityID(), surface.Vec3{X: float64(goal), Z: float64(c.GoalZ())})
		if err != nil {
			s.block()
			return "Route blocked"
		}
		c.SetGoalX(goal)
		c.SetTravelling(true)
	}
	s.deadline = s.rt.Server.Tick() + 20*45
	s.lever.SetBlocked(false)
	s.lever.SetActive(true)
	s.lever.SetTrip(s.lever.Trip() + 1)
	return "Accepted"
}

func (s *Station) block() {
	for _, c := range s.couriers {
		_ = s.rt.Server.StopNavigation(c.EntityID())
		c.SetTravelling(false)
	}
	s.lever.SetActive(false)
	s.lever.SetBlocked(true)
	// Leave east unchanged so the next request retries the interrupted leg.
}

func (s *Station) tick(dt float64, srv *golem.Server) {
	s.moveKeepers(dt, srv.Tick())
	x, _, z := s.cart.Position3D()
	if err := s.floor.update(x, z, srv.Tick()); err != nil {
		log.Printf("trolley navigation: %v", err)
		s.block()
		s.cart.SetUpdating(true)
		return
	}
	s.cart.SetSurfaceRevision(int32(s.floor.Revision()))
	s.cart.SetUpdating(s.floor.rebuilding || s.floor.retry || x != s.floor.submittedX || z != s.floor.submittedZ)
	if !s.lever.Active() {
		return
	}
	arrived := true
	for _, c := range s.couriers {
		state, ok := srv.NavigationAgentState(c.EntityID())
		if !ok || state.Mode == golem.NavigationFailed || state.Mode == golem.NavigationBlocked || state.Mode == golem.NavigationUnsupported || srv.Tick() > s.deadline {
			log.Printf("route interrupted for %s: %+v", c.DefinitionId(), state.Status)
			s.block()
			return
		}
		moving := state.Mode != golem.NavigationArrived
		c.SetTravelling(moving)
		arrived = arrived && !moving
	}
	if arrived {
		s.east = !s.east
		s.lever.SetActive(false)
	}
}
