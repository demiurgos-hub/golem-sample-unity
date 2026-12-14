package roost

import (
	"context"
	"math"
	"testing"
	"time"

	"github.com/demiurgos-hub/golem-engine/golem"
	"github.com/demiurgos-hub/golem-engine/golem/nav/surface"
	net "golem-sample-unity/internal/generated"
)

func seeded(t *testing.T) *Station {
	t.Helper()
	_, rt := net.NewServer(golem.ServerConfig{TickRate: 20})
	s := New(rt)
	t.Cleanup(s.Close)
	if err := s.Seed("../.."); err != nil {
		t.Fatal(err)
	}
	return s
}

func TestDefinitions(t *testing.T) {
	s := seeded(t)
	defs, err := definitions("../..")
	if err != nil {
		t.Fatal(err)
	}
	if len(defs.AllCourier()) != 2 || len(s.couriers) != 2 {
		t.Fatal("expected exactly two definitions and two entities")
	}
	for _, c := range s.couriers {
		d, ok := defs.LookupCourier(c.DefinitionId())
		if !ok || c.Speed() != d.Speed() || c.TypeName() != "Courier" {
			t.Fatalf("incorrect mapping for %s", c.DefinitionId())
		}
	}
	if s.couriers[0].Speed() <= s.couriers[1].Speed() {
		t.Fatal("the scout must outpace the porter")
	}
}

func TestSimultaneousPulls(t *testing.T) {
	s := seeded(t)
	a, b := net.NewSyncedKeeper(leverX+1, 0, leverZ, 0), net.NewSyncedKeeper(leverX-1, 0, leverZ, 1)
	for id, k := range map[int64]*net.SyncedKeeper{10: a, 11: b} {
		if err := s.rt.Server.CreateEntity(k, id); err != nil {
			t.Fatal(err)
		}
		s.visitors[id] = &visitor{keeper: k}
	}
	cmd := &net.PullLeverCommand{LeverId: s.lever.EntityID(), Request: 1}
	s.pull(11, a, cmd)
	if s.lever.Active() {
		t.Fatal("accepted another owner's keeper")
	}
	// Session hooks drain serially. Both calls see exactly the same server tick.
	s.pull(10, a, cmd)
	s.pull(11, b, cmd)
	if s.lever.Trip() != 1 || !s.lever.Active() || s.depart(b, cmd.LeverId) != "In transit" {
		t.Fatal("expected just one departure")
	}
	for _, c := range s.couriers {
		state, ok := s.rt.Server.NavigationAgentState(c.EntityID())
		if !ok || !state.HasDestination || state.Destination.X < 0 || !c.Travelling() {
			t.Fatal(state)
		}
	}
	s.block()
	if !s.lever.Blocked() || s.depart(b, cmd.LeverId) != "Accepted" || s.couriers[0].GoalX() < 0 {
		t.Fatal("retry changed direction")
	}
}

func TestKeeperChecks(t *testing.T) {
	s := seeded(t)
	k := net.NewSyncedKeeper(5, 0, -4, 0)
	if err := s.rt.Server.CreateEntity(k, 10); err != nil {
		t.Fatal(err)
	}
	v := &visitor{keeper: k}
	s.visitors[10] = v
	if s.depart(k, s.lever.EntityID()) != "Move closer" || s.depart(k, 12345) != "Unknown lever" {
		t.Fatal("bad target accepted")
	}
	for _, dx := range []float32{2, float32(math.NaN()), float32(math.Inf(1))} {
		s.walk(10, k, &net.WalkCommand{Dx: dx})
		if v.dx != 0 {
			t.Fatal("bad intent accepted")
		}
	}
	s.walk(10, k, &net.WalkCommand{Dx: 1})
	if v.dx != 1 {
		t.Fatal("valid intent dropped")
	}
	s.walk(10, k, &net.WalkCommand{})
	if v.dx != 0 {
		t.Fatal("release dropped")
	}
}

func TestOffDeckDestinationReleasesLever(t *testing.T) {
	s := seeded(t)
	k := net.NewSyncedKeeper(leverX+1, 0, leverZ, 0)
	s.couriers[0].SetGoalZ(100) // beyond the exported deck and projection tolerance
	if s.depart(k, s.lever.EntityID()) != "Accepted" {
		t.Fatal("expected asynchronous navigation request")
	}
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	s.rt.Server.OnTickStart(func(uint64) {
		if s.lever.Blocked() {
			cancel()
		}
	})
	if err := s.rt.Server.Run(ctx); err != nil && err != context.Canceled {
		t.Fatal(err)
	}
	if !s.lever.Blocked() || s.lever.Active() || s.east {
		t.Fatal("failed trip must be retryable from the same perch")
	}
	for _, c := range s.couriers {
		if c.Travelling() {
			t.Fatal("stranded courier", c.DefinitionId())
		}
	}
}

func TestObstacleAvoidance(t *testing.T) {
	backend, err := buildSurface("../..")
	if err != nil {
		t.Fatal(err)
	}
	ctx := context.Background()
	defer backend.Close()
	view, err := backend.Backend().Acquire(ctx, "courier")
	if err != nil {
		t.Fatal(err)
	}
	defer view.Release()
	q, err := view.NewQuery(surface.Limits{})
	if err != nil {
		t.Fatal(err)
	}
	project := func(x, z float64) surface.Location {
		r := q.Project(ctx, surface.Vec3{X: x, Z: z}, surface.ProjectionOptions{Horizontal: .35, Vertical: .35}, surface.Filter{})
		if r.Code != surface.Complete || r.Location == nil {
			t.Fatalf("pad projection %+v", r.Status)
		}
		return r.Location
	}
	for _, sign := range []float64{-1, 1} {
		for _, x := range []float64{-padX, padX} {
			path := q.FindPath(ctx, project(x, sign*padZ), project(-x, sign*padZ), surface.Filter{})
			if path.Code != surface.Complete || path.Route == nil {
				t.Fatal(path.Status)
			}
			corners := path.Route.Corners()
			if len(corners) < 3 {
				t.Fatal("route does not bend")
			}
			for i := 1; i < len(corners); i++ {
				a, b := corners[i-1].Position, corners[i].Position
				for j := 0; j <= 100; j++ {
					u := float64(j) / 100
					px, pz := a.X+(b.X-a.X)*u, a.Z+(b.Z-a.Z)*u
					if math.Abs(math.Abs(px)-1.65) < 1 && sign*pz <= 1.9 {
						t.Fatalf("route crosses garden: %+v", corners)
					}
				}
			}
			t.Logf("from %.2f lane %.2f: %d corners, first bend z %.2f", x, sign*padZ, len(corners), corners[1].Position.Z)
		}
	}
}
