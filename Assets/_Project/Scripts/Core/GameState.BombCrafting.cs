using System.Linq;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        public const string BombButtonItemId = "bomb_button";
        public const string BombItemId = "crafted_bomb";
        public const string MineItemId = "crafted_mine";
        public const string MineRecipeText = "1 pila + 1 kit de electrónica";
        public const string BombRecipeText = "2 pilas + 1 kit de electrónica + 1 botón";
        public int BombBatteryCount => carriedItems.Count(id=>id=="battery");
        public int BombElectronicsCount => carriedItems.Count(id=>id=="electronics_box");
        public int BombButtonCount => carriedItems.Count(id=>id==BombButtonItemId);
        public bool CanCraftBomb => BombBatteryCount>=2&&BombElectronicsCount>=1&&BombButtonCount>=1;
        public bool CanCraftMine => BombBatteryCount>=1&&BombElectronicsCount>=1;
        public string MineRecipeStatus => $"MINA: PILA {BombBatteryCount}/1 · KIT {BombElectronicsCount}/1";
        public bool TryCraftMine()
        {
            if(!CanCraftMine)return false;
            carriedItems.Remove("battery");carriedItems.Remove("electronics_box");carriedItems.Add(MineItemId);
            if(!string.IsNullOrEmpty(selectedItemId)&&!HasItem(selectedItemId))selectedItemId=string.Empty;
            InventoryChanged?.Invoke();return true;
        }
        public string BombRecipeStatus => $"BOMBA: PILAS {BombBatteryCount}/2 · KIT {BombElectronicsCount}/1 · BOTÓN {BombButtonCount}/1";
        public bool TryCraftBomb()
        {
            if(!CanCraftBomb)return false;
            carriedItems.Remove("battery");carriedItems.Remove("battery");
            carriedItems.Remove("electronics_box");carriedItems.Remove(BombButtonItemId);
            carriedItems.Add(BombItemId);
            if(!string.IsNullOrEmpty(selectedItemId)&&!HasItem(selectedItemId))selectedItemId=string.Empty;
            InventoryChanged?.Invoke();return true;
        }
    }
}
