using System;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Puzzles;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Narrative
{
    public sealed partial class NarrativePanelView
    {
        private static readonly Color32 liftInk = new Color32(219, 207, 174, 255);
        private static readonly Color32 liftGreen = new Color32(153, 175, 132, 255);
        private static readonly Color32 liftRed = new Color32(193, 127, 113, 255);
        private static readonly Color32 liftMetal = new Color32(58, 55, 49, 255);
        private static readonly Color32 liftBlack = new Color32(26, 26, 23, 255);

        private RectTransform liftCard;
        private RectTransform liftCircuitCard;
        private TMP_Text liftCurrent, liftSelected, liftHint, liftTravelReadout;
        private Button liftConfirm, liftCancel;
        private Button[] liftButtons;
        private TMP_Text[] liftIndicators;
        private ZoneExitInteractable liftOwner;
        private Action<int> liftConfirmed;
        private int liftSelection = -1;

        public void ShowElevatorFloorSelector(ZoneExitInteractable owner, Action<int> confirmed)
        {
            Clear();
            if (liftCard == null) BuildElevatorSelector();
            liftOwner = owner;
            liftConfirmed = confirmed;
            liftSelection = -1;
            title.transform.parent.gameObject.SetActive(false);
            overlay.SetActive(true);
            liftCard.gameObject.SetActive(true);
            RefreshElevatorSelector();
            if (!GameOptions.ReduceFlashes)
                foreach (var indicator in liftIndicators)
                    if (indicator.text == "BLOQUEADO")
                    {
                        indicator.canvasRenderer.SetAlpha(.55f);
                        indicator.CrossFadeAlpha(1f, .2f, true);
                    }
            foreach (var button in liftButtons)
                if (button.interactable)
                {
                    button.Select();
                    return;
                }
            liftCancel.Select();
        }

        private void HideElevatorPanels()
        {
            if (liftCircuitCard != null)
            {
                liftCircuitCard.gameObject.SetActive(false);
                Destroy(liftCircuitCard.gameObject);
                liftCircuitCard = null;
            }
            if (liftCard != null) liftCard.gameObject.SetActive(false);
            title.transform.parent.gameObject.SetActive(true);
            liftOwner = null;
            liftConfirmed = null;
        }

        private RectTransform LiftCabinet(string name)
        {
            var card = LiftSurface(overlay.transform, name, Vector2.zero, new Vector2(1080, 740), liftMetal);
            card.gameObject.AddComponent<SafeAreaPanel>();
            LiftSurface(card, "Chapa interior", Vector2.zero, new Vector2(1048, 708), liftBlack);
            LiftSurface(card, "Junta superior", new Vector2(0, 333), new Vector2(980, 4), new Color32(125, 110, 87, 255));
            LiftSurface(card, "Junta inferior", new Vector2(0, -333), new Vector2(980, 4), new Color32(89, 75, 65, 255));
            for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    var position = new Vector2(side * 504, end * 333);
                    LiftSurface(card, "Remache", position, new Vector2(12, 12), liftMetal);
                    LiftSurface(card, "Ranura", position, new Vector2(8, 2), liftInk);
                    LiftSurface(card, "Desgaste", position + new Vector2(-side * 31, -end * 15), new Vector2(16, 3), liftMetal);
                    LiftSurface(card, "Desgaste", position + new Vector2(-side * 47, -end * 19), new Vector2(8, 3), liftMetal);
                }
            return card;
        }

        private void BuildElevatorSelector()
        {
            liftCard = LiftCabinet("Selector del ascensor");
            LiftText(liftCard, "ASCENSOR", new Vector2(0, 282), new Vector2(940, 64), 58, liftInk);
            var display = LiftSurface(liftCard, "Indicador", new Vector2(0, 184), new Vector2(948, 94), new Color32(19, 26, 19, 255));
            liftCurrent = LiftText(display, "", new Vector2(0, 21), new Vector2(912, 36), 29, liftGreen);
            liftSelected = LiftText(display, "", new Vector2(0, -22), new Vector2(912, 40), 31, liftInk);

            liftButtons = new Button[ElevatorAccess.Floors.Count];
            liftIndicators = new TMP_Text[liftButtons.Length];
            for (int i = 0; i < liftButtons.Length; i++)
            {
                int index = i;
                var position = new Vector2(-320 + i % 3 * 320, 50 - i / 3 * 135);
                var button = LiftButton(liftCard, ElevatorAccess.Floors[i].Label.ToUpperInvariant(), position,
                    new Vector2(300, 112), () => ChooseElevatorFloor(index), new Vector2(0, 16));
                liftButtons[i] = button;
                liftIndicators[i] = LiftText(button.transform, "", new Vector2(0, -24), new Vector2(288, 35), 24, liftGreen);
            }
            var lockStatus = LiftSurface(liftCard, "Estado del acceso", new Vector2(320, -85), new Vector2(300, 112), liftMetal);
            liftHint = LiftText(lockStatus, "", Vector2.zero, new Vector2(276, 94), 25, liftInk);
            liftConfirm = LiftButton(liftCard, "CONFIRMAR VIAJE", new Vector2(-193, -276), new Vector2(368, 76), ConfirmElevatorFloor, Vector2.zero);
            liftCancel = LiftButton(liftCard, "CANCELAR", new Vector2(193, -276), new Vector2(368, 76), () => controller.HandleClose(), Vector2.zero);
            liftCard.gameObject.SetActive(false);
        }

        public void ShowElevatorCircuit(Sprite panel, Sprite[] tiles, ElevatorCircuit circuit, bool hasPiece, Action completed)
        {
            Clear();
            title.transform.parent.gameObject.SetActive(false);
            overlay.SetActive(true);
            liftCircuitCard = LiftCabinet("Cuadro de servicio del ascensor");

            var card = liftCircuitCard;
            LiftText(card, "ASCENSOR · CUADRO DE SERVICIO", new Vector2(0, 280), new Vector2(966, 64), 49, liftInk);
            var cabinet = LiftSurface(card, "Bastidor del circuito", new Vector2(-213, 10), new Vector2(546, 450), liftMetal);
            var diagnostic = LiftSurface(card, "Diagnóstico", new Vector2(282, 10), new Vector2(410, 450), liftMetal);
            LiftSurface(diagnostic, "Lectura del tablero", Vector2.zero, new Vector2(386, 426), liftBlack);
            LiftText(diagnostic, "ALIMENTACIÓN", new Vector2(0, 162), new Vector2(360, 54), 37, liftInk);
            var lamp = LiftSurface(diagnostic, "Estado del circuito", new Vector2(-150, 103), new Vector2(16, 16), liftRed).GetComponent<Image>();
            var power = LiftText(diagnostic, "SIN CONTINUIDAD", new Vector2(14, 103), new Vector2(302, 48), 28, liftRed);
            var pieceStatus = LiftText(diagnostic, "", new Vector2(0, 25), new Vector2(350, 98), 28, liftInk);
            LiftText(diagnostic, "Gira las piezas. Une la entrada amarilla con la salida inferior derecha.",
                new Vector2(0, -93), new Vector2(350, 105), 26, liftInk);
            LiftText(diagnostic, "PRIMER DESTINO   02", new Vector2(0, -166), new Vector2(350, 44), 29, liftGreen);
            LiftButton(card, "CERRAR PANEL", new Vector2(0, -274), new Vector2(420, 76), () => controller.HandleClose(), Vector2.zero);
            UpdateDiagnostic();

            const float scale = 2.72f;
            var board = LiftSurface(cabinet, "Circuito", Vector2.zero, new Vector2(192f, 158f) * scale, Color.white).GetComponent<Image>();
            board.sprite = panel;
            board.raycastTarget = false;
            for (int index = 0; index < ElevatorCircuit.Count; index++)
            {
                int tile = index;
                bool missing = tile == ElevatorCircuit.Missing;
                Vector2 position = new Vector2(51.5f + tile % 4 * 30f - 96f, 79f - (38.5f + tile / 4 * 30f)) * scale;
                var hit = LiftSurface(board.transform, "Pieza " + (tile + 1), position, Vector2.one * (30f * scale),
                    missing && !circuit.Installed && hasPiece ? new Color(.72f, .51f, .16f, .42f) : Color.clear).GetComponent<Image>();
                var button = hit.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                hit.gameObject.AddComponent<PixelButtonFeedback>();

                var piece = LiftSurface(hit.transform, "Arte", Vector2.zero, hit.rectTransform.sizeDelta, Color.white).GetComponent<Image>();
                piece.sprite = tiles[tile];
                piece.raycastTarget = false;
                piece.enabled = !missing || circuit.Installed;
                piece.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * circuit.Rotation(tile));
                button.onClick.AddListener(() =>
                {
                    bool installing = missing && !circuit.Installed;
                    if (installing)
                    {
                        if (!hasPiece) { ProjectAudioHooks.Emit(AudioCue.CableError); return; }
                        circuit.Install();
                        ProjectAudioHooks.Emit(AudioCue.CableConnect);
                        piece.enabled = true;
                        hit.color = Color.clear;
                    }
                    else
                    {
                        circuit.Rotate(tile);
                        piece.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * circuit.Rotation(tile));
                    }
                    bool powered = UpdateDiagnostic();
                    if (powered) completed();
                    else if (!installing) ProjectAudioHooks.Emit(AudioCue.Switch);
                });
            }

            bool UpdateDiagnostic()
            {
                bool powered = circuit.IsPowered();
                lamp.color = power.color = powered ? liftGreen : liftRed;
                power.text = powered ? "CIRCUITO RESTAURADO" : "SIN CONTINUIDAD";
                pieceStatus.text = circuit.Installed ? "Conector instalado." : hasPiece
                    ? "Selecciona el hueco para instalar el conector."
                    : "Falta el conector. Busca en la sala de mesas naranjas.";
                return powered;
            }
        }

        private void ChooseElevatorFloor(int index)
        {
            if (liftOwner == null || !liftOwner.CanSelectFloor(index)) return;
            if (liftSelection != index) ProjectAudioHooks.Emit(AudioCue.ElevatorSelect);
            liftSelection = index;
            RefreshElevatorSelector();
            if (!GameOptions.ReduceFlashes)
            {
                liftSelected.canvasRenderer.SetAlpha(.65f);
                liftSelected.CrossFadeAlpha(1f, .18f, true);
            }
        }

        private void ConfirmElevatorFloor()
        {
            if (liftOwner == null || !liftOwner.CanSelectFloor(liftSelection)) return;
            liftConfirmed?.Invoke(liftSelection);
        }

        public void RefreshElevatorSelector()
        {
            if (liftOwner == null) return;
            if (!liftOwner.CanSelectFloor(liftSelection)) liftSelection = -1;
            int current = liftOwner.CurrentElevatorFloor;
            liftCurrent.text = current >= 0 ? "ACTUAL  " + ElevatorAccess.Floors[current].Label.ToUpperInvariant() : "ACTUAL  SIN LECTURA";
            liftSelected.text = liftSelection >= 0 ? "DESTINO  " + ElevatorAccess.Floors[liftSelection].Label.ToUpperInvariant() : "DESTINO  —";
            liftHint.text = liftSelection < 0 ? liftOwner.NextFloorRequirement : "Acceso autorizado. Confirma el viaje.";
            liftConfirm.interactable = liftOwner.CanSelectFloor(liftSelection);
            for (int index = 0; index < liftButtons.Length; index++)
            {
                bool available = liftOwner.CanSelectFloor(index);
                bool here = index == current;
                liftButtons[index].interactable = available;
                liftIndicators[index].color = available || here ? liftGreen : liftRed;
                liftIndicators[index].text = here ? "PISO ACTUAL" : index == liftSelection ? "SELECCIONADO" :
                    available ? "AUTORIZADO" : index==2||index==3 ? "FUERA DE SERVICIO" : "BLOQUEADO";
            }
        }

        public void ShowElevatorJourney(ElevatorJourney? journey)
        {
            if (!journey.HasValue)
            {
                if (liftTravelReadout != null) liftTravelReadout.transform.parent.gameObject.SetActive(false);
                return;
            }
            if (liftTravelReadout == null)
            {
                var frame = LiftSurface(overlay.transform.parent, "Indicador de trayecto", Vector2.zero, new Vector2(460, 96), liftMetal);
                frame.anchorMin = frame.anchorMax = new Vector2(.5f, .75f);
                frame.GetComponent<Image>().raycastTarget = false;
                liftTravelReadout = LiftText(frame, "", Vector2.zero, new Vector2(430, 82), 31, liftGreen);
            }
            liftTravelReadout.transform.parent.SetAsLastSibling();
            liftTravelReadout.transform.parent.gameObject.SetActive(true);
            var reading = journey.Value;
            int number = reading.DisplayFloor == 0 ? 0 : reading.DisplayFloor + 1;
            liftTravelReadout.text = (reading.Ascending ? "SUBE" : "BAJA") + "   " + (number == 0 ? "PB" : number.ToString());
            liftTravelReadout.color = GameOptions.ReduceFlashes || reading.DisplayFloor % 2 == 0 ? liftGreen : liftInk;
        }

        private static RectTransform LiftSurface(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            obj.GetComponent<Image>().color = color;
            return rect;
        }

        private static TMP_Text LiftText(Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            var label = new GameObject(text.Length == 0 ? "Lectura" : text, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.sizeDelta = size;
            label.rectTransform.anchoredPosition = position;
            label.font = PresentationTheme.PixelFont;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            return label;
        }

        private static Button LiftButton(Transform parent, string label, Vector2 position, Vector2 size,
            Action pressed, Vector2 labelPosition)
        {
            var rect = LiftSurface(parent, label, position, size, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = new Color32(68, 66, 55, 255);
            colors.highlightedColor = new Color32(96, 96, 73, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(46, 56, 37, 255);
            colors.disabledColor = new Color32(49, 42, 38, 255);
            colors.fadeDuration = .1f;
            button.colors = colors;
            LiftText(rect, label, labelPosition, size - new Vector2(12, 6), 29, liftInk);
            button.onClick.AddListener(() => pressed());
            rect.gameObject.AddComponent<PixelButtonFeedback>();
            return button;
        }
    }
}
