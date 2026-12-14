package roost

import (
	"log"
	"math"

	net "golem-sample-unity/internal/generated"
)

type box struct{ x, z, w, d float32 }

func abs(x float32) float32 { return max(x, -x) }
func (a box) overlaps(b box) bool {
	return abs(a.x-b.x) < a.w+b.w && abs(a.z-b.z) < a.d+b.d
}
func person(x, z float32) box               { return box{x, z, .345, .345} }
func (t *terrace) trolley(x, z float32) box { return box{x, z, t.width, t.depth} }

// The keeper can use the stone border and apron beyond the courier deck.
// Erode the curved parapet by the moving footprint and leave room for the
// four corner flower beds. Test X and Z separately to slide along walls.
func (t *terrace) clear(a box) bool {
	x, z := abs(a.x)+a.w, abs(a.z+.482)+a.d
	arc := max(float32(0), z-2.98) / 2.49
	if (x/9.04)*(x/9.04)+arc*arc >= 1 || (x > 7.05 && z > 3.32) {
		return false
	}
	for _, obstacle := range t.obstacles {
		if a.overlaps(obstacle) {
			return false
		}
	}
	return true
}

// Try the two front positions first. If the trolley is parked on one,
// keep the second visitor within reach on the other side of the lever.
func (s *Station) spawnPoint(badge int32) box {
	cx, _, cz := s.cart.Position3D()
	cart := s.floor.trolley(cx, cz)
	sides := [2]float32{leverX - 1.62, leverX + 1.84}
	var free box
	for _, z := range []float32{-5.04, -3.22} {
		for i := 0; i < 2; i++ {
			spot := person(sides[(int(badge)+i)%2], z)
			if spot.overlaps(cart) || !s.floor.clear(spot) {
				continue
			}
			free = spot
			occupied := false
			for _, v := range s.visitors {
				x, _, z := v.keeper.Position3D()
				if spot.overlaps(person(x, z)) {
					occupied = true
					break
				}
			}
			if !occupied {
				return spot
			}
		}
	}
	// Keepers can pass through each other when all four spots are taken.
	return free
}

func (s *Station) handleTrolley(id int64, k *net.SyncedKeeper, cmd *net.HandleTrolleyCommand) {
	v := s.owned(id, k)
	if v == nil || cmd.Request <= v.request {
		return
	}
	v.request = cmd.Request
	result := s.grip(v, cmd)
	if err := s.rt.Events.SendDecision(id, result, cmd.Request, s.lever.Trip()); err != nil {
		log.Print(err)
	}
}

// The cart remains a shared server entity. Holding it confers only the right
// to move it with this keeper's ordinary, expiring Walk intent.
func (s *Station) grip(v *visitor, cmd *net.HandleTrolleyCommand) string {
	k := v.keeper
	if cmd.TrolleyId != s.cart.EntityID() {
		return "Unknown cart"
	}
	if !cmd.Take {
		if s.cart.DriverId() != k.EntityID() {
			return "Not holding"
		}
		s.cart.SetDriverId(0)
		return "Parked"
	}
	now := s.rt.Server.Tick()
	if now < v.nextTake {
		return "Slow down"
	}
	v.nextTake = now + 4
	if s.cart.DriverId() != 0 {
		return "In use"
	}
	x, _, z := k.Position3D()
	cx, _, cz := s.cart.Position3D()
	dx, dz := x-cx, z-cz
	if !(math.Hypot(float64(dx), float64(dz)) <= trolleyReach) {
		return "Move closer"
	}
	// Pick the nearest rail. Keep the same relative position when backing up.
	w, d := s.floor.width, s.floor.depth
	if abs(dx)-w > abs(dz)-d {
		dx = float32(math.Copysign(float64(w+.42), float64(dx)))
		dz = min(d, max(-d, dz))
	} else {
		dz = float32(math.Copysign(float64(d+.42), float64(dz)))
		dx = min(w, max(-w, dx))
	}
	if !s.floor.clear(person(cx+dx, cz+dz)) {
		return "Other side"
	}
	k.SetPosition3D(cx+dx, 0, cz+dz)
	s.cart.SetDriverId(k.EntityID())
	return "Holding"
}

func (s *Station) canRoll(cart box, driver *visitor) bool {
	if !s.floor.clear(cart) {
		return false
	}
	for _, c := range s.couriers {
		x, _, z := c.Position3D()
		if cart.overlaps(box{x, z, 1.22, 1.05}) {
			return false
		}
		// Keep each landing pad available in either direction.
		if cart.overlaps(box{padX, c.GoalZ(), 1.12, 1.12}) || cart.overlaps(box{-padX, c.GoalZ(), 1.12, 1.12}) {
			return false
		}
	}
	for _, v := range s.visitors {
		x, _, z := v.keeper.Position3D()
		if v != driver && cart.overlaps(person(x, z)) {
			return false
		}
	}
	return true
}

func (s *Station) moveKeepers(dt float64, tick uint64) {
	var driver *visitor
	for _, v := range s.visitors {
		if tick-v.lastMove > 6 {
			v.dx, v.dz = 0, 0
		}
		if v.dx == 0 && v.dz == 0 {
			continue
		}
		if s.cart.DriverId() == v.keeper.EntityID() {
			driver = v
			continue
		}
		s.move(v, float32(dt*3.8), false)
	}
	// Resolve the coupled pair last, independent of map iteration order.
	if driver != nil {
		s.move(driver, float32(dt*2.35), true)
	}
}

func (s *Station) move(v *visitor, step float32, holding bool) {
	x, _, z := v.keeper.Position3D()
	cx, _, cz := s.cart.Position3D()
	advance := func(dx, dz float32) {
		if dx == 0 && dz == 0 {
			return
		}
		actor := person(x+dx, z+dz)
		if !s.floor.clear(actor) {
			return
		}
		if holding {
			if !s.canRoll(s.floor.trolley(cx+dx, cz+dz), v) {
				return
			}
			cx, cz = cx+dx, cz+dz
		} else if actor.overlaps(s.floor.trolley(cx, cz)) {
			return
		}
		x, z = x+dx, z+dz
	}
	advance(step*v.dx, 0)
	advance(0, step*v.dz)
	v.keeper.SetPosition3D(x, 0, z)
	if holding {
		s.cart.SetPosition3D(cx, 0, cz)
	}
}
