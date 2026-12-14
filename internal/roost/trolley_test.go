package roost

import (
	"context"
	"testing"
	"time"

	"github.com/demiurgos-hub/golem-engine/golem/nav/surface"
	net "golem-sample-unity/internal/generated"
)

func (s *Station) testKeeper(t *testing.T, id int64, x, z float32) *visitor {
	t.Helper()
	k := net.NewSyncedKeeper(x, 0, z, 0)
	if err := s.rt.Server.CreateEntity(k, id); err != nil {
		t.Fatal(err)
	}
	v := &visitor{keeper: k}
	s.visitors[id] = v
	return v
}

func TestWholeCourt(t *testing.T) {
	s := seeded(t)
	v := s.testKeeper(t, 10, leverX-1.62, -5.04)
	walk := func(dx, dz float32, steps int) (float32, float32) {
		v.dx, v.dz = dx, dz
		for i := 0; i < steps; i++ {
			s.moveKeepers(.05, 0)
		}
		x, _, z := v.keeper.Position3D()
		return x, z
	}
	// Leave the apron, visit both perches, then walk into a garden.
	if _, z := walk(0, 1, 46); z < 3.65 || z >= 5 {
		t.Fatal("west perch", z)
	}
	if x, _ := walk(1, 0, 60); x < 5.9 || x > 7 {
		t.Fatal("east perch", x)
	}
	if _, z := walk(0, -1, 20); abs(z) > 1 {
		t.Fatal("east aisle", z)
	}
	if x, _ := walk(-1, 0, 30); x < 2.99 || x > 3.2 {
		t.Fatal("planter", x)
	}
	v.keeper.SetPosition3D(0, 0, -3)
	if _, z := walk(0, 1, 34); z < 3 {
		t.Fatal("central gap", z)
	}
}

func TestSpawnBesideParkedTrolley(t *testing.T) {
	s := seeded(t)
	s.cart.SetPosition3D(leverX+1.84, 0, -5.04)
	a := s.spawnPoint(0)
	s.testKeeper(t, 10, a.x, a.z)
	b := s.spawnPoint(1)
	if b.overlaps(a) || b.overlaps(s.floor.trolley(leverX+1.84, -5.04)) || !s.floor.clear(b) {
		t.Fatalf("occupied spawn %v", b)
	}
	if (b.x-leverX)*(b.x-leverX)+(b.z-leverZ)*(b.z-leverZ) > reach*reach {
		t.Fatal("keeper out of reach")
	}
}

func TestTrolleyHandoff(t *testing.T) {
	s := seeded(t)
	a := s.testKeeper(t, 10, cartX-1.45, cartZ)
	b := s.testKeeper(t, 11, cartX+1.45, cartZ)
	cmd := &net.HandleTrolleyCommand{TrolleyId: s.cart.EntityID(), Take: true}
	if s.grip(a, cmd) != "Holding" || s.grip(b, cmd) != "In use" {
		t.Fatal("expected one driver")
	}
	cmd.Take = false
	if s.grip(b, cmd) != "Not holding" {
		t.Fatal("foreign release")
	}
	s.leave(10)
	if s.cart.DriverId() != 0 {
		t.Fatal("disconnect retained the cart")
	}
	b.nextTake = 0
	cmd.Take = true
	b.keeper.SetPosition3D(6, 0, 3)
	if s.grip(b, cmd) != "Move closer" {
		t.Fatal("remote pickup")
	}
	b.nextTake = 0
	b.keeper.SetPosition3D(cartX+1.5, 0, cartZ)
	if s.grip(b, cmd) != "Holding" {
		t.Fatal("could not take over")
	}
	cmd.Take = false
	if s.grip(b, cmd) != "Parked" {
		t.Fatal("release failed")
	}
}

func TestTrolleyRespectsOtherOccupants(t *testing.T) {
	s := seeded(t)
	v := s.testKeeper(t, 10, cartX-1.42, cartZ)
	s.testKeeper(t, 11, 3.4, cartZ)
	for _, obstacle := range []box{
		s.floor.trolley(3, cartZ),       // the second visitor
		s.floor.trolley(padX, padZ),     // empty destination
		s.floor.trolley(-padX, -padZ),   // occupied origin
		s.floor.trolley(leverX, leverZ), // lever
		s.floor.trolley(0, -5.7),        // parapet
		s.floor.trolley(0, 0),           // narrower than the rack
	} {
		if s.canRoll(obstacle, v) {
			t.Errorf("trolley could overlap %v", obstacle)
		}
	}
}

func TestTrolleyChangesRealRoute(t *testing.T) {
	s := seeded(t)
	ctx := context.Background()
	bend := func() float64 {
		q, _, ok := s.floor.Query()
		if !ok {
			t.Fatal("no published surface")
		}
		project := func(x float64) surface.Location {
			return q.Project(ctx, surface.Vec3{X: x, Z: -padZ}, surface.ProjectionOptions{Horizontal: .35, Vertical: .35}, surface.Filter{}).Location
		}
		path := q.FindPath(ctx, project(-padX), project(padX), surface.Filter{})
		if path.Code != surface.Complete || path.Route == nil {
			t.Fatal(path.Status)
		}
		var far float64
		for _, point := range path.Route.Corners() {
			if abs(float32(point.Position.Z)) > abs(float32(far)) {
				far = point.Position.Z
			}
		}
		return far
	}
	before := bend()
	v := s.testKeeper(t, 10, cartX-1.45, cartZ)
	if s.grip(v, &net.HandleTrolleyCommand{Take: true, TrolleyId: s.cart.EntityID()}) != "Holding" {
		t.Fatal("pickup")
	}
	v.dz = 1
	for i := 0; i < 30; i++ {
		s.moveKeepers(.05, 0)
	}
	x, _, z := s.cart.Position3D()
	if z > -2.54 || z < -2.7 {
		t.Fatalf("expected cart against garden, z=%f", z)
	}
	publish := func(x, z float32) {
		old := s.floor.Revision()
		deadline := time.Now().Add(3 * time.Second)
		for s.floor.Revision() == old {
			if err := s.floor.update(x, z, 0); err != nil {
				t.Fatal(err)
			}
			if time.Now().After(deadline) {
				t.Fatal("mesh did not publish")
			}
			time.Sleep(time.Millisecond)
		}
	}
	publish(x, z)
	after := bend()
	publish(cartX, cartZ)
	restored := bend()
	t.Logf("porter bends %.2f -> %.2f -> %.2f", before, after, restored)
	if before >= -1.9 || after <= 1.9 || restored >= -1.9 {
		t.Fatal("expected opposite detour, then original lane")
	}
}
