using System;
using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        [Serializable]private sealed class BinClock{public string id;public int cycle;public float deadline;}
        [SerializeField]private float worldPlaySeconds;
        [SerializeField]private List<BinClock> binClocks=new List<BinClock>();
        public void AdvanceWorldTime(float seconds){if(seconds>0f&&!float.IsNaN(seconds)&&!float.IsInfinity(seconds))worldPlaySeconds+=seconds;}
        private BinClock Clock(string id)
        {if(binClocks==null)binClocks=new List<BinClock>();var c=binClocks.Find(x=>x.id==id);if(c==null){c=new BinClock{id=id};binClocks.Add(c);}return c;}
        public int BinCycle(string id)
        {var c=Clock(id);if(c.deadline>0f&&worldPlaySeconds>=c.deadline){c.cycle++;c.deadline=0f;}return c.cycle;}
        public void StartBinRefill(string id,float seconds){var c=Clock(id);if(c.deadline<=0f)c.deadline=worldPlaySeconds+Mathf.Max(1f,seconds);}
    }
}
