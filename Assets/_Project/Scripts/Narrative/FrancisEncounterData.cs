using UnityEngine;
namespace EscapeUNIFRANZ.Narrative
{
    public sealed class FrancisEncounterData : ScriptableObject
    {
        public Sprite[] appear, disappear;
        public float[] appearSeconds, disappearSeconds;
        [TextArea] public string recognition="¿Tú…? Imposible. Te vi caer. ¡Deberías estar muerto!";
        [TextArea] public string challenge="Todo este lugar me obedece. Aquí no tienes ninguna oportunidad.";
        [TextArea] public string reply="No volví para salvarme solo. Mírame bien, Francis: esta vez, el que va a caer eres tú.";
        [TextArea] public string threat="¿Crees que has ganado? Si yo caigo… ¡te llevaré conmigo!";
    }
}
