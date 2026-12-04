using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        public const string ThirdFloorKey="floor3_access_key";
        [SerializeField]bool campaignProgressionEnabled,campaignCrabsCleared;
        [SerializeField]int campaignStep;
        public bool CampaignProgressionEnabled=>campaignProgressionEnabled;
        public int CampaignStep=>campaignStep;
        public bool CampaignCrabsCleared=>campaignCrabsCleared;
        public bool Acquired(string item)=>HasItem(item)||IsWorldItemDiscovered("acquired",item);
        public bool CampaignFactoryOff=>IsWorldItemDiscovered("factory_disabled","floor_4");
        public bool CanEnterCampaignThirdFloor=>!campaignProgressionEnabled||FinalServersRed||IsZoneDiscovered("piso3_aulas")||CampaignFactoryOff&&Acquired(ThirdFloorKey);
        public void EnableCampaignProgression(){campaignProgressionEnabled=true;if(FinalServersRed)campaignStep=Mathf.Max(campaignStep,11);}
        public void MarkCampaignCrabsCleared(){campaignCrabsCleared=true;}
        public void AdvanceCampaign(bool fifthWallOpen)
        {
            if(!campaignProgressionEnabled)return;
            while(campaignStep<12)
            {
                bool complete=campaignStep switch
                {
                    0=>Acquired("flashlight"),1=>Acquired("elevator_circuit_piece")||EscapeUNIFRANZ.World.ElevatorAccess.CircuitSolved(this),
                    2=>IsZoneDiscovered("aula2"),3=>Acquired(EscapeUNIFRANZ.World.ElevatorAccess.RepairKit)||EscapeUNIFRANZ.World.ElevatorAccess.ExpressRepaired(this),
                    4=>EscapeUNIFRANZ.World.ElevatorAccess.ExpressRepaired(this),5=>IsZoneDiscovered("piso5_aulas"),6=>fifthWallOpen,
                    7=>CampaignFactoryOff,8=>Acquired(ThirdFloorKey)||IsZoneDiscovered("piso3_aulas"),9=>campaignCrabsCleared,10=>FinalServersRed,11=>FinalEscapeWon,_=>false
                };
                if(!complete)break;campaignStep++;
            }
        }
    }
}
