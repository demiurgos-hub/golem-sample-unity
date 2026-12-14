package main

import (
	"context"
	"log"
	"os"

	"github.com/demiurgos-hub/golem-engine/golem"
	"golem-sample-unity/internal/generated"
	"golem-sample-unity/internal/roost"
)

func main() {
	addr := os.Getenv("GOLEM_ADDR")
	if addr == "" {
		addr = "127.0.0.1:8113"
	}
	if os.Getenv("GOLEM_SNAPSHOT_DIR") != "" {
		log.Fatal("Cloud Roost is ephemeral. Unset GOLEM_SNAPSHOT_DIR.")
	}
	_, rt := generated.NewServer(golem.ServerConfig{Addr: addr, Path: "/api/ws", Transport: golem.TransportWebSocket, TickRate: 20, StateUpdateLane: golem.StateUpdateLaneStream})
	station := roost.New(rt)
	log.Printf("Cloud Roost • ws://%s/api/ws", addr)
	err := rt.Host(context.Background(), generated.HostOptions{Name: "Cloud Roost", AfterRestore: func(bool) error { return station.Seed(".") }})
	station.Close()
	if err != nil {
		log.Fatal(err)
	}
}
