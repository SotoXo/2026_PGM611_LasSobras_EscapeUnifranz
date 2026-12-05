using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        [SerializeField] bool francisEncounterEnabled, francisIntroDone, francisLastWordsDone;
        public bool FrancisEncounterEnabled=>francisEncounterEnabled;
        public bool FrancisIntroDone=>francisIntroDone;
        public bool FrancisLastWordsDone=>francisLastWordsDone;
        public void EnableFrancisEncounter()
        {
            if(francisEncounterEnabled)return;
            francisEncounterEnabled=true;
            // Previously saved escapes have already played their shutdown sequence.
            if(FinalServersRed){francisIntroDone=true;francisLastWordsDone=true;}
        }
        public void CompleteFrancisIntro()=>francisIntroDone=true;
        public void CompleteFrancisLastWords(){francisIntroDone=true;francisLastWordsDone=true;}
    }
}
