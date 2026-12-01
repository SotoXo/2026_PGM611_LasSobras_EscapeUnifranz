using System;
using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Puzzles;

namespace EscapeUNIFRANZ.World
{
    public readonly struct ElevatorFloor
    {
        public string Zone { get; }
        public string Label { get; }
        public string Spawn { get; }
        public string RequiredItem { get; }
        public string BlockReason { get; }
        public GameFlagId Permission { get; }

        internal ElevatorFloor(string zone, string label, string spawn, GameFlagId permission = GameFlagId.None,
            string requiredItem = null, string blockReason = null)
        {
            Zone = zone;
            Label = label;
            Spawn = spawn;
            RequiredItem = requiredItem;
            BlockReason = blockReason;
            Permission = permission;
        }
    }

    public static class ElevatorAccess
    {
        public const string Card = "elevator_access_card";
        public const string Fuse = "elevator_power_fuse";
        public const string Module = "elevator_control_module";
        public const string CoreClearance = "elevator_core_clearance";

        public static IReadOnlyList<ElevatorFloor> Floors { get; } = Array.AsReadOnly(new[]
        {
            new ElevatorFloor("entrada", "Planta baja", "from_aula2_elevator"),
            new ElevatorFloor("aula2", "Piso 2 · Aulas", "from_elevator", GameFlagId.ElevatorFloor2Authorized,
                ElevatorCircuit.ItemId, "Repara el circuito de planta baja."),
            new ElevatorFloor("piso3_aulas", "Piso 3 · Aulas", "from_elevator", GameFlagId.ElevatorFloor3Authorized,
                Card, "Recupera la tarjeta en el piso 2."),
            new ElevatorFloor("piso4_aulas", "Piso 4 · Aulas", "from_elevator", GameFlagId.ElevatorFloor4Authorized,
                Fuse, "Recupera el fusible en el piso 3."),
            new ElevatorFloor("piso5_aulas", "Piso 5 · Aulas", "from_elevator", GameFlagId.ElevatorFloor5Authorized,
                Module, "Recupera el módulo en el piso 4.")
        });

        public static int FloorIndex(string zone)
        {
            if (zone == "hall" || zone == "arca") return 0;
            for (int index = 0; index < Floors.Count; index++)
                if (Floors[index].Zone == zone) return index;
            return -1;
        }

        private const string CircuitRecord = "puzzle:" + ElevatorCircuit.PuzzleId;

        public static bool CircuitSolved(GameState state)
        {
            if (state == null) return false;
            if (state.HasFlag(GameFlagId.ElevatorFloor2Authorized)) return true;
            var records = state.DiscoveredWorldItems;
            for (int index = 0; index < records.Count; index++)
                if (records[index] == CircuitRecord) return true;
            return false;
        }

        public static bool IsAuthorized(GameState state, int index)
        {
            if (index < 0 || index >= Floors.Count) return false;
            if (index == 0) return true;
            if (!CircuitSolved(state)) return false;
            for (int floor = 2; floor <= index; floor++)
            {
                var requirement = Floors[floor];
                if (!state.HasFlag(requirement.Permission) && !HasCredential(state, requirement.RequiredItem))
                    return false;
            }
            return true;
        }

        private static bool HasCredential(GameState state, string item) =>
            state != null && (state.HasItem(item) || state.IsWorldItemDiscovered("acquired", item));

        public static bool CanEnter(GameState state, string zone) =>
            ExplainBlock(state, zone) == null;

        public static string ExplainBlock(GameState state, string zone)
        {
            if (zone == "nucleo_ia")
            {
                if (!IsAuthorized(state, Floors.Count - 1) ||
                    !(state.HasFlag(GameFlagId.ElevatorCoreAuthorized) || HasCredential(state, CoreClearance)))
                    return "Recupera la autorización del núcleo en el piso 5.";
                if (!state.HasFlag(GameFlagId.SecurityNodeDisabled) || !state.HasFlag(GameFlagId.NucleoUnlocked))
                    return "Completa el acceso al núcleo desde el laboratorio.";
                return null;
            }

            int index = FloorIndex(zone);
            if (index <= 0) return null;
            for (int candidate = 1; candidate <= index; candidate++)
                if (!IsAuthorized(state, candidate)) return Floors[candidate].BlockReason;
            return null;
        }

        // Permissions, item discovery and checkpoints all live in the existing save.
        internal static void Refresh(GameState state)
        {
            for (int index = 1; index < Floors.Count && IsAuthorized(state, index); index++)
                state.SetFlag(Floors[index].Permission);
            if (IsAuthorized(state, Floors.Count - 1) && HasCredential(state, CoreClearance))
                state.SetFlag(GameFlagId.ElevatorCoreAuthorized);
        }
    }
}
