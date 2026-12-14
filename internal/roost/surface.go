package roost

import (
	"context"
	"encoding/json"
	"fmt"
	"os"
	"path/filepath"

	"github.com/demiurgos-hub/golem-engine/golem/nav/navmesh"
	"github.com/demiurgos-hub/golem-engine/golem/nav/surface"
	"github.com/demiurgos-hub/golem-engine/golem/objecttemplate"
	p "github.com/demiurgos-hub/golem-engine/golem/physics3d"
)

// The cart has one placement ID for its entire life. Place replaces the
// existing instance. Revision zero lets the world version each change.
type terrace struct {
	*navmesh.World
	cart                   *objecttemplate.Template
	obstacles              []box
	width, depth           float32 // trolley half-extents from the Unity collider
	submittedX, submittedZ float32
	submittedAt            uint64
	rebuilding, retry      bool
	failures               chan error
}

func place(t *objecttemplate.Template, id string, x, z float32) (objecttemplate.Navigation, error) {
	return t.PlaceNavigation(id, objecttemplate.At(p.Vec3{X: x, Z: z}, p.Quat{W: 1}), 0)
}

func buildSurface(root string) (*terrace, error) {
	catalog, _, err := objecttemplate.DecodeFile(filepath.Join(root, "content/station.json"), objecttemplate.DefaultLimits())
	if err != nil {
		return nil, err
	}
	data, err := os.ReadFile(filepath.Join(root, "unity/Assets/World/placements.json"))
	if err != nil {
		return nil, err
	}
	var layout struct {
		Placements []struct {
			ID, Template string
			X, Z         float32
		}
	}
	if err = json.Unmarshal(data, &layout); err != nil {
		return nil, err
	}

	floor := &terrace{failures: make(chan error, 1)}
	source := navmesh.NewSource(catalog)
	add := func(id, name string, x, z float32) error {
		t, ok := catalog.Template(name)
		if !ok || len(t.Colliders) != 1 || t.Navigation == nil {
			return fmt.Errorf("expected a single box and navigation source for %q", name)
		}
		n, err := place(t, id, x, z)
		if err != nil {
			return err
		}
		source.Add(n)
		c := t.Colliders[0]
		switch name {
		case "deck":
		case "trolley":
			floor.cart = t
			floor.width, floor.depth = c.Size.X/2, c.Size.Z/2
			floor.submittedX, floor.submittedZ = x, z
		default:
			floor.obstacles = append(floor.obstacles, box{x + c.Center.X, z + c.Center.Z, c.Size.X / 2, c.Size.Z / 2})
		}
		return nil
	}
	for _, p := range layout.Placements {
		if err = add(p.ID, p.Template, p.X, p.Z); err != nil {
			return nil, err
		}
	}
	if err = add("dispatch", "lever", leverX, leverZ); err != nil {
		return nil, err
	}
	if err = add("luggage", "trolley", cartX, cartZ); err != nil {
		return nil, err
	}
	cfg := navmesh.DefaultWorldConfig("roost", surface.Vec3{X: -10, Y: -1, Z: -6}, surface.Vec3{X: 10, Y: 4, Z: 6})
	cfg.Profile.ID = "courier"
	cfg.Profile.Radius = .7
	cfg.CellSize, cfg.CellHeight = .1, .05
	floor.World, err = navmesh.Open(context.Background(), source, cfg, navmesh.Options{Failed: func(err error) {
		// The worker never touches gameplay state.
		select {
		case floor.failures <- err:
		default:
		}
	}})
	if err != nil {
		return nil, err
	}
	return floor, nil
}

// Coalesce movement while a rebuild is in flight. Update commits on the tick.
// Golem invalidates affected routes on publication and replans to the same pads.
func (t *terrace) update(x, z float32, tick uint64) error {
	moved := x != t.submittedX || z != t.submittedZ
	if !t.rebuilding && (moved || t.retry && tick-t.submittedAt >= 20) {
		n, err := place(t.cart, "luggage", x, z)
		if err != nil {
			return err
		}
		t.Place(n)
		t.submittedX, t.submittedZ = x, z
		t.submittedAt = tick
		t.rebuilding, t.retry = true, false
	}
	before := t.Revision()
	t.Update()
	if t.Revision() != before {
		t.rebuilding = false
	}
	select {
	case err := <-t.failures:
		t.rebuilding, t.retry = false, true
		return err
	default:
	}
	if t.rebuilding && tick-t.submittedAt > 60 {
		t.rebuilding, t.retry = false, true
		return fmt.Errorf("trolley surface publication timed out")
	}
	return nil
}
