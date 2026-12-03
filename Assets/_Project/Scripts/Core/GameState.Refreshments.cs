using System;
using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        public const int CoffeeCapacity=2;
        [Serializable] private sealed class CoffeeStation { public string id; public bool serving; public float startedAt; public int collected; }
        [SerializeField] private List<CoffeeStation> coffeeStations = new List<CoffeeStation>();
        private CoffeeStation Coffee(string id)
        {
            if (coffeeStations == null) coffeeStations = new List<CoffeeStation>();
            var station = coffeeStations.Find(c => c.id == id);
            if (station == null) { station = new CoffeeStation { id = id }; coffeeStations.Add(station); }
            return station;
        }
        public bool IsCoffeeServing(string id) => Coffee(id).serving;
        public int CoffeeRemaining(string id)=>Mathf.Max(0,CoffeeCapacity-Coffee(id).collected);
        public float CoffeeElapsed(string id) => Mathf.Max(0, worldPlaySeconds - Coffee(id).startedAt);
        public bool TryStartCoffee(string id)
        {
            var station = Coffee(id); if (station.serving || CoffeeRemaining(id)==0) return false;
            station.serving = true; station.startedAt = worldPlaySeconds; return true;
        }
        public bool TryCollectCoffee(string id, float preparationSeconds)
        {
            var station = Coffee(id);
            if (!station.serving || CoffeeRemaining(id)==0 || CoffeeElapsed(id) < preparationSeconds) return false;
            station.serving = false; station.collected++; AddItem("coffee"); return true;
        }
        public bool TryDrinkCoffee()
        {
            if (Lives <= 0 || Lives >= MaximumLives || !TryUseItem("coffee")) return false;
            lives = Lives + 1; livesInitialized = true; LivesChanged?.Invoke(); return true;
        }
        public bool TryUseMedicalCabinet(string id)
        {
            if (Lives <= 0 || Lives >= MaximumLives || !DiscoverWorldItem("medical_cabinet_used", id)) return false;
            RestoreLives(); return true;
        }
    }
}
