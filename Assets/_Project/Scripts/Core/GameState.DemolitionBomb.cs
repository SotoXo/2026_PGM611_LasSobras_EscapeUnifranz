using System;
using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        [Serializable] private sealed class DemolitionCharge { public string id; public float startedAt; public bool blastResolved; }
        [SerializeField] private List<DemolitionCharge> demolitionCharges = new List<DemolitionCharge>();
        public bool DemolitionBombPlanted(string id) => demolitionCharges != null && demolitionCharges.Exists(c => c.id == id);
        public float DemolitionBombAge(string id)
        {
            var charge=demolitionCharges?.Find(c=>c.id==id);
            return charge==null?0:Mathf.Max(0,worldPlaySeconds-charge.startedAt);
        }
        public bool TryPlantDemolitionBomb(string id)
        {
            if(string.IsNullOrWhiteSpace(id)||DemolitionBombPlanted(id)||!HasItem(BombItemId))return false;
            if(demolitionCharges==null)demolitionCharges=new List<DemolitionCharge>();
            carriedItems.Remove(BombItemId);demolitionCharges.Add(new DemolitionCharge{id=id,startedAt=worldPlaySeconds});
            if(selectedItemId==BombItemId&&!HasItem(BombItemId))selectedItemId=string.Empty;
            InventoryChanged?.Invoke();return true;
        }
        public bool TryResolveDemolitionBlast(string id)
        {
            var charge=demolitionCharges?.Find(c=>c.id==id);
            if(charge==null||charge.blastResolved)return false;
            charge.blastResolved=true;return true;
        }
    }
}
