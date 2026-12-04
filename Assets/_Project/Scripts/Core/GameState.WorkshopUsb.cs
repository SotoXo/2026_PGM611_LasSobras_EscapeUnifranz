using System;
using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        [Serializable] private sealed class WorkshopUsbClock { public string id; public float startedAt; public int bank; public Vector2 usbStart; }
        [SerializeField] private List<WorkshopUsbClock> workshopUsbClocks = new List<WorkshopUsbClock>();
        public bool HasWorkshopUsbSequence(string id)=>workshopUsbClocks?.Exists(c=>c.id==id)==true;
        public float WorkshopUsbAge(string id)
        {var clock=workshopUsbClocks?.Find(c=>c.id==id);return clock==null?0:Mathf.Max(0,worldPlaySeconds-clock.startedAt);}
        public int WorkshopUsbBank(string id)=>workshopUsbClocks?.Find(c=>c.id==id)?.bank??0;
        public Vector2 WorkshopUsbStart(string id)=>workshopUsbClocks?.Find(c=>c.id==id)?.usbStart??Vector2.zero;
        public bool TryStartWorkshopUsbSequence(string id,int bank=0,Vector2 usbStart=default)
        {
            if(string.IsNullOrWhiteSpace(id)||HasWorkshopUsbSequence(id)||IsWorldItemDiscovered("factory_disabled",id))return false;
            if(workshopUsbClocks==null)workshopUsbClocks=new List<WorkshopUsbClock>();
            workshopUsbClocks.Add(new WorkshopUsbClock{id=id,startedAt=worldPlaySeconds,bank=bank,usbStart=usbStart});return true;
        }
    }
}
