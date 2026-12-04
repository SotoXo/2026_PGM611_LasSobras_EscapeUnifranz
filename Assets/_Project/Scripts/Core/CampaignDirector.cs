using System.Linq;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Encounters;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed class CampaignDirector:MonoBehaviour
    {
        public GameSessionController session;
        const string GuideId="campaign:guide";
        float nextRefresh;
        public static readonly string[] Ids={"camp_flashlight","camp_piece","camp_floor2","camp_kit","camp_elevator","camp_floor5","camp_wall","camp_factory","camp_key3","camp_enemies","camp_francis","camp_exit","camp_complete"};
        public static readonly string[] Texts={"Busca la linterna.","Busca la pieza del ascensor. El carnet de Odontología abre el torniquete.","Repara el circuito y sube al piso 2.","Busca el kit de electrónica del ascensor en el piso 2.","Lleva el kit al ascensor del piso 2 e instálalo.","Usa el ascensor para subir al piso 5.","Destruye el muro de chatarra del piso 5. Bomba: 2 pilas + kit + botón.","Baja al piso 4 y apaga los robots: busca la tarjeta del taller y el USB; úsalo en sus servidores.","Busca la llave del piso 3 en el piso 4 y baja por la escalera central.","Derrota a los dos cangrejos del piso 3.","Destruye a FRANCIS: abre el muro con una bomba y usa el mismo USB en los servidores del ojo.","Sal del edificio: escaleras 3 → 4 → 5, ascensor a planta baja y E en la salida.","Has escapado de la universidad."};
        void LateUpdate(){if(Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.25f;Refresh();}
        public void Refresh()
        {
            if(session==null||session.State==null||session.IsPractice||session.ActiveZone==null)return;
            var zone=session.ActiveZone;var guides=zone.GetComponent<CampaignZoneGuides>();if(guides==null)return;
            var state=session.State;state.EnableCampaignProgression();
            if(guides.floor==3)
            {var crabs=zone.GetComponentsInChildren<MechanicalCrabController>(true);if(crabs.Length>0&&crabs.All(c=>c.HitsRemaining<=0))state.MarkCampaignCrabsCleared();}
            var barrier=zone.GetComponentInChildren<ScrapBombBarrier>();
            if(barrier!=null&&barrier.IsOpen)state.DiscoverWorldItem("campaign","wall5_open");
            if(state.IsWorldItemDiscovered("story","piso3_persona_desatada"))state.MarkCampaignCrabsCleared();
            state.AdvanceCampaign(state.IsWorldItemDiscovered("campaign","wall5_open")||state.CampaignFactoryOff);
            int step=Mathf.Clamp(state.CampaignStep,0,12);int targetFloor=step switch{0 or 1 or 2=>1,3 or 4=>2,5 or 6=>5,7 or 8=>4,9 or 10=>3,_=>1};
            string kind=step switch{0=>"flashlight",1=>state.Acquired("key")?"piece":"credential",2 or 4 or 5=>"elevator",3=>"kit",6=>"scrap",7=>!state.Acquired("workshop_security_card")?"factory_card":!state.Acquired("workshop_usb")?"usb":"factory",8=>"key3",9=>"crab",10=>state.HackerBombPlanted?"francis":"hacker_wall",_=>"exit"};
            if(guides.floor!=targetFloor)
            {
                if(guides.floor<=2||guides.floor==5&&targetFloor<=2)kind="elevator";
                else kind=targetFloor>guides.floor||targetFloor<=2?"stairs_up":"stairs_down";
            }
            else if((step==6||step==10)&&!state.HasItem(GameState.BombItemId)&&!(step==6?barrier!=null&&state.DemolitionBombPlanted(barrier.barrierId):state.HackerBombPlanted))
                kind=state.BombButtonCount==0?"button":state.BombElectronicsCount==0?"electronics":state.BombBatteryCount<2?"battery":step==6?"scrap":"hacker_wall";
            if(step==10&&state.HackerBombPlanted)kind="francis";
            var candidates=guides.points?.Where(p=>p.target!=null&&p.target.gameObject.activeInHierarchy&&p.kind==kind&&
                (kind!="battery"||p.target.GetComponent<TrashBinInteractable>()?.HasBattery==true)&&
                (kind!="button"||p.target.GetComponent<TrashBinInteractable>()?.HasHiddenItem==true)).ToArray();
            var player=session.GetComponentInChildren<Rigidbody2D>();Vector2 origin=player!=null?player.position:Vector2.zero;
            var point=candidates?.OrderBy(p=>Vector2.Distance(origin,p.target.position)).FirstOrDefault();
            string text=Texts[step];if(guides.floor!=targetFloor)text+=" · Destino: "+(targetFloor==1?"planta baja":"piso "+targetFloor)+". Sigue OBJ en el minimapa.";
            session.State.SetObjectiveSector(targetFloor==1?"entrada":targetFloor==2?"aula2":"piso"+targetFloor+"_aulas");session.Objectives.SetCurrent(Ids[step],text);
            if(session.Exploration!=null&&session.Exploration.Prepare())
            {var sector=session.Exploration.CurrentSector;foreach(var old in state.ExploredMapSectors)if(old!=sector)old.Forget(GuideId);if(point==null)sector.Forget(GuideId);else sector.Record(GuideId,point.target.position,MapSymbol.Objective,false,Ids[step],null,false);}
        }
    }
}
