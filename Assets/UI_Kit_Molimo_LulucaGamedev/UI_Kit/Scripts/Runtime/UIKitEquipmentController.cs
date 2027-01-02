using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 07. Equipamento (KIM · GUARDIÃ).
    /// Escudo Ancestral à esquerda, silhueta + Sacola ao centro inferior, Arma Principal à direita,
    /// grelha 4×2 da Sacola no inspetor, stats (Ataque/Bloqueio/Saúde/Agil.),
    /// troca rápida [X], alternativas sem recriar listeners e modal da Carta.
    /// </summary>
    public class UIKitEquipmentController : MonoBehaviour
    {
        private static readonly string[] SlotOrder = { "Escudo Ancestral", "Sacola", "Arma Principal" };

        [Header("Cabeçalho & Slots")]
        public TextMeshProUGUI hpHeaderText;
        public Button shieldSlotButton;
        public Image shieldBorder;
        public Image shieldIcon;
        public Button weaponSlotButton;
        public Image weaponBorder;
        public Image weaponIcon;
        public Button bagSlotButton;
        public Image bagBorder;
        public TextMeshProUGUI bagCountText;

        [Header("Stats (4 Cards)")]
        public TextMeshProUGUI attackValueText;
        public TextMeshProUGUI blockValueText;
        public TextMeshProUGUI healthValueText;
        public TextMeshProUGUI agilityValueText;

        [Header("Inspetor de Encaixe / Sacola")]
        public TextMeshProUGUI inspectorTitleText;
        public Image inspectorIcon;
        public TextMeshProUGUI inspectorNameText;
        public TextMeshProUGUI inspectorMetaText;
        public TextMeshProUGUI inspectorDescText;
        public Button primaryActionButton;
        public TextMeshProUGUI primaryActionLabel;
        public Button quickSwapButton;
        public TextMeshProUGUI noticeText;
        public GameObject bagGridContainer;
        public List<Button> bagGridButtons = new List<Button>();
        public List<Image> bagGridIcons = new List<Image>();
        public List<TextMeshProUGUI> bagGridQtyTexts = new List<TextMeshProUGUI>();
        public List<Button> altButtons = new List<Button>();
        public List<Image> altIcons = new List<Image>();
        public List<TextMeshProUGUI> altNames = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> altMetas = new List<TextMeshProUGUI>();

        [Header("Modal da Carta")]
        public UIKitWindowTransition letterModal;
        public Image letterFullImage;
        public Button letterZoomButton;
        public Button letterCloseButton;

        [Header("Integração com Pause Menu (Opcional)")]
        public Button backButton;
        public bool allowInputWhilePaused;
        public event System.Action OnBackRequested;

        public bool IsLetterModalOpen => letterModal != null && letterModal.IsOpen;

        private string _selectedSlot = "Arma Principal";
        private bool _hasSelected;
        private int _selectedBagIndex;
        private bool _letterZoomed;
        private readonly List<UIKitItemData> _currentAlternatives = new List<UIKitItemData>();

        private void Start()
        {
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.EnsureDatabaseLoaded();
                UIKitSession.Instance.OnSessionChanged += RefreshAll;
            }

            if (shieldSlotButton != null) shieldSlotButton.onClick.AddListener(() => SelectSlot("Escudo Ancestral"));
            if (weaponSlotButton != null) weaponSlotButton.onClick.AddListener(() => SelectSlot("Arma Principal"));
            if (bagSlotButton != null) bagSlotButton.onClick.AddListener(() => SelectSlot("Sacola"));
            if (quickSwapButton != null) quickSwapButton.onClick.AddListener(() => QuickSwap(false));
            if (primaryActionButton != null) primaryActionButton.onClick.AddListener(OnBagPrimaryAction);

            // Bind uma única vez para preservar o listener interno de áudio do UIKitButtonFX
            for (int i = 0; i < altButtons.Count; i++)
            {
                int idx = i;
                if (altButtons[i] != null)
                    altButtons[i].onClick.AddListener(() => OnAltButtonClicked(idx));
            }

            for (int i = 0; i < bagGridButtons.Count; i++)
            {
                int idx = i;
                if (bagGridButtons[i] != null)
                    bagGridButtons[i].onClick.AddListener(() => SelectBagIndex(idx));
            }

            if (letterZoomButton != null) letterZoomButton.onClick.AddListener(ToggleLetterZoom);
            if (letterCloseButton != null) letterCloseButton.onClick.AddListener(() => CloseLetter(false));
            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (letterModal != null) letterModal.Close(true);

            RefreshAll();
        }

        public Selectable GetDefaultFocusTarget()
        {
            if (weaponSlotButton != null && weaponSlotButton.gameObject.activeInHierarchy) return weaponSlotButton;
            if (shieldSlotButton != null && shieldSlotButton.gameObject.activeInHierarchy) return shieldSlotButton;
            if (bagSlotButton != null && bagSlotButton.gameObject.activeInHierarchy) return bagSlotButton;
            return backButton;
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.IsExternalModalOpen = false;
                UIKitSession.Instance.OnSessionChanged -= RefreshAll;
            }
        }

        private void Update()
        {
            if (!allowInputWhilePaused && UIKitSession.Instance != null && UIKitSession.Instance.IsGameplayPaused) return;

            bool modalOpen = letterModal != null && letterModal.IsOpen;
            if (modalOpen)
            {
                if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                    (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
                    CloseLetter(true);
                else if ((Keyboard.current != null && Keyboard.current.yKey.wasPressedThisFrame) ||
                         (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame))
                    ToggleLetterZoom();
                return;
            }

            if (Gamepad.current != null)
            {
                if (Gamepad.current.leftShoulder.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.Select); StepSlot(-1); }
                if (Gamepad.current.rightShoulder.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.Select); StepSlot(1); }
                if (Gamepad.current.buttonWest.wasPressedThisFrame) QuickSwap(true);
                if (Gamepad.current.buttonNorth.wasPressedThisFrame)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Enter);
                    SelectSlot(_selectedSlot == "Sacola" ? "Arma Principal" : "Sacola");
                }
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.xKey.wasPressedThisFrame) QuickSwap(true);
                if (Keyboard.current.yKey.wasPressedThisFrame)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Enter);
                    SelectSlot(_selectedSlot == "Sacola" ? "Arma Principal" : "Sacola");
                }
            }
        }

        private void StepSlot(int step)
        {
            int idx = System.Array.IndexOf(SlotOrder, _selectedSlot);
            if (idx < 0) idx = 0;
            SelectSlot(SlotOrder[(idx + step + SlotOrder.Length) % SlotOrder.Length]);
        }

        public void SelectSlot(string slotId)
        {
            _hasSelected = true;
            _selectedSlot = slotId;
            if (noticeText != null) noticeText.text = "";
            RefreshAll();
        }

        private void SelectBagIndex(int idx)
        {
            var session = UIKitSession.Instance;
            if (session == null || idx < 0 || idx >= session.bagItems.Count) return;
            _selectedBagIndex = idx;
            if (noticeText != null) noticeText.text = "";
            RefreshAll();
        }

        private void OnAltButtonClicked(int idx)
        {
            if (_selectedSlot == "Sacola")
                SelectBagIndex(idx);
            else
                EquipAlternative(idx, false);
        }

        public void QuickSwap()
        {
            QuickSwap(true);
        }

        private void QuickSwap(bool playSound)
        {
            var session = UIKitSession.Instance;
            if (session == null) return;

            if (_selectedSlot == "Sacola")
            {
                OnBagPrimaryAction();
                return;
            }

            if (_currentAlternatives.Count > 0)
            {
                EquipAlternative(0, playSound, "Quick-Swap [X]: ");
            }
        }

        private void EquipAlternative(int index, bool playSound, string prefix = "")
        {
            var session = UIKitSession.Instance;
            if (session == null || index < 0 || index >= _currentAlternatives.Count) return;

            var alt = _currentAlternatives[index];
            _hasSelected = true;
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.Equip);
            if (noticeText != null)
                noticeText.text = $"{prefix}{alt.name} equipado em {_selectedSlot}.";
            session.SetEquippedItem(_selectedSlot, alt.id);
        }

        private void OnBagPrimaryAction()
        {
            var session = UIKitSession.Instance;
            if (session == null || session.bagItems.Count == 0) return;
            if (_selectedBagIndex < 0 || _selectedBagIndex >= session.bagItems.Count)
                _selectedBagIndex = 0;

            var bagItem = session.bagItems[_selectedBagIndex];
            if (bagItem.kind == "letter")
            {
                _letterZoomed = false;
                if (letterFullImage != null)
                    letterFullImage.rectTransform.localScale = Vector3.one;
                if (UIKitSession.Instance != null) UIKitSession.Instance.IsExternalModalOpen = true;
                if (letterModal != null) letterModal.Open();
            }
            else if (bagItem.kind == "health_kit")
            {
                session.TryUseHealthKit(out string msg);
                if (noticeText != null) noticeText.text = msg;
                RefreshAll();
            }
            else
            {
                if (noticeText != null)
                    noticeText.text = $"{bagItem.name} inspecionado na Sacola.";
            }
        }

        private void ToggleLetterZoom()
        {
            _letterZoomed = !_letterZoomed;
            if (letterFullImage != null)
            {
                float s = _letterZoomed ? 1.32f : 1f;
                letterFullImage.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void CloseLetter(bool playSound)
        {
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
            if (UIKitSession.Instance != null) UIKitSession.Instance.IsExternalModalOpen = false;
            if (letterModal != null) letterModal.Close();
        }

        private static void ApplySlotFX(Button btn, Image fallbackBorder, Color rarityColor, bool selected)
        {
            var fx = btn != null ? btn.GetComponent<UIKitButtonFX>() : null;
            if (fx != null)
            {
                fx.SetNormalBorder(rarityColor);
                fx.SetSelected(selected);
            }
            else if (fallbackBorder != null)
            {
                fallbackBorder.color = selected ? UIKitPalette.ChampagneBright : rarityColor;
            }
        }

        public void RefreshAll()
        {
            var session = UIKitSession.Instance;
            if (session == null) return;

            var shield = session.FindItemById(session.equippedShieldId);
            var weapon = session.FindItemById(session.equippedWeaponId);
            bool critical = session.playerHp <= 25f;

            if (hpHeaderText != null)
            {
                hpHeaderText.text = $"KIM · {Mathf.RoundToInt(session.playerHp)}/100 PV" + (critical ? " (CRÍTICO)" : "");
                hpHeaderText.color = critical ? UIKitPalette.RubyHighlight : UIKitPalette.Champagne;
            }

            if (shieldIcon != null) { shieldIcon.sprite = shield?.cachedSprite; shieldIcon.enabled = shield?.cachedSprite != null; shieldIcon.preserveAspect = true; }
            if (weaponIcon != null) { weaponIcon.sprite = weapon?.cachedSprite; weaponIcon.enabled = weapon?.cachedSprite != null; weaponIcon.preserveAspect = true; }

            ApplySlotFX(shieldSlotButton, shieldBorder, UIKitPalette.ForRarity(shield?.rarity), _hasSelected && _selectedSlot == "Escudo Ancestral");
            ApplySlotFX(weaponSlotButton, weaponBorder, UIKitPalette.ForRarity(weapon?.rarity), _hasSelected && _selectedSlot == "Arma Principal");
            ApplySlotFX(bagSlotButton, bagBorder, UIKitPalette.ChampagneStam, _hasSelected && _selectedSlot == "Sacola");

            int bagTotal = 0;
            for (int i = 0; i < session.bagItems.Count; i++) bagTotal += session.bagItems[i].quantity;
            if (bagCountText != null) bagCountText.text = bagTotal.ToString();

            string atk = weapon?.id == "espada-solsticio" ? "56" : weapon?.id == "adaga-obsidiana" ? "29" : "48";
            string def = shield?.id == "escudo-bronze" ? "38" : "62";
            string agl = weapon?.id == "espada-solsticio" ? "95%" : weapon?.id == "adaga-obsidiana" ? "135%" : "118%";

            if (attackValueText != null) attackValueText.text = atk;
            if (blockValueText != null) blockValueText.text = def;
            if (healthValueText != null)
            {
                healthValueText.text = $"{Mathf.RoundToInt(session.playerHp)} PV";
                healthValueText.color = critical ? UIKitPalette.RubyHighlight : UIKitPalette.Ivory;
            }
            if (agilityValueText != null) agilityValueText.text = agl;

            _currentAlternatives.Clear();
            bool isBag = _selectedSlot == "Sacola";

            if (bagGridContainer != null)
                bagGridContainer.SetActive(isBag && bagGridButtons.Count > 0);

            if (isBag)
            {
                if (inspectorTitleText != null) inspectorTitleText.text = "SACOLA DA GUARDIÃ";
                if (quickSwapButton != null) quickSwapButton.gameObject.SetActive(false);

                if (session.bagItems.Count > 0)
                {
                    if (_selectedBagIndex >= session.bagItems.Count) _selectedBagIndex = 0;
                    var bagItem = session.bagItems[_selectedBagIndex];
                    if (inspectorIcon != null) { inspectorIcon.sprite = bagItem.cachedSprite; inspectorIcon.enabled = bagItem.cachedSprite != null; inspectorIcon.preserveAspect = true; }
                    if (inspectorNameText != null) inspectorNameText.text = bagItem.name;
                    if (inspectorMetaText != null) inspectorMetaText.text = $"{bagItem.category} · Qtd: {bagItem.quantity}";
                    if (inspectorDescText != null) inspectorDescText.text = bagItem.description;
                    if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(true);
                    if (primaryActionLabel != null)
                        primaryActionLabel.text = bagItem.kind == "letter" ? "Abrir Carta" : bagItem.kind == "health_kit" ? "Usar Kit Base (+35 PV)" : "Inspecionar";
                }
                else
                {
                    if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(false);
                }

                // Grelha 4×2 da Sacola (espelhando o GameView)
                for (int i = 0; i < bagGridButtons.Count; i++)
                {
                    bool has = i < session.bagItems.Count;
                    if (bagGridButtons[i] != null)
                    {
                        bagGridButtons[i].interactable = has;
                        var fx = bagGridButtons[i].GetComponent<UIKitButtonFX>();
                        if (fx != null) fx.SetSelected(has && i == _selectedBagIndex);
                    }
                    if (i < bagGridIcons.Count && bagGridIcons[i] != null)
                    {
                        bagGridIcons[i].enabled = has && session.bagItems[i].cachedSprite != null;
                        bagGridIcons[i].sprite = has ? session.bagItems[i].cachedSprite : null;
                        bagGridIcons[i].preserveAspect = true;
                    }
                    if (i < bagGridQtyTexts.Count && bagGridQtyTexts[i] != null)
                    {
                        bagGridQtyTexts[i].text = has && session.bagItems[i].quantity > 1 ? session.bagItems[i].quantity.ToString() : "";
                    }
                }

                // Se não houver grelha dedicada, usa altButtons como lista
                bool showList = bagGridButtons.Count == 0;
                for (int i = 0; i < altButtons.Count; i++)
                {
                    bool has = showList && i < session.bagItems.Count;
                    if (altButtons[i] != null) altButtons[i].gameObject.SetActive(has);
                    if (!has) continue;
                    var b = session.bagItems[i];
                    if (i < altIcons.Count && altIcons[i] != null) { altIcons[i].sprite = b.cachedSprite; altIcons[i].enabled = b.cachedSprite != null; altIcons[i].preserveAspect = true; }
                    if (i < altNames.Count && altNames[i] != null) altNames[i].text = b.name;
                    if (i < altMetas.Count && altMetas[i] != null) altMetas[i].text = $"{b.category} · Qtd {b.quantity}";
                }
            }
            else
            {
                if (inspectorTitleText != null) inspectorTitleText.text = $"ENCAIXE: {_selectedSlot.ToUpperInvariant()}";
                if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(false);
                if (quickSwapButton != null) quickSwapButton.gameObject.SetActive(true);

                var current = _selectedSlot == "Escudo Ancestral" ? shield : weapon;
                if (current != null)
                {
                    if (inspectorIcon != null) { inspectorIcon.sprite = current.cachedSprite; inspectorIcon.enabled = current.cachedSprite != null; inspectorIcon.preserveAspect = true; }
                    if (inspectorNameText != null) inspectorNameText.text = current.name;
                    if (inspectorMetaText != null) inspectorMetaText.text = current.rarity;
                    if (inspectorDescText != null) inspectorDescText.text = current.description;
                }

                for (int i = 0; i < session.inventoryItems.Count; i++)
                {
                    var item = session.inventoryItems[i];
                    if (item.equipSlot == _selectedSlot && (current == null || item.id != current.id))
                        _currentAlternatives.Add(item);
                }

                for (int i = 0; i < altButtons.Count; i++)
                {
                    bool has = i < _currentAlternatives.Count;
                    if (altButtons[i] != null) altButtons[i].gameObject.SetActive(has);
                    if (!has) continue;
                    var alt = _currentAlternatives[i];
                    if (i < altIcons.Count && altIcons[i] != null) { altIcons[i].sprite = alt.cachedSprite; altIcons[i].enabled = alt.cachedSprite != null; altIcons[i].preserveAspect = true; }
                    if (i < altNames.Count && altNames[i] != null) altNames[i].text = alt.name;
                    if (i < altMetas.Count && altMetas[i] != null)
                        altMetas[i].text = (alt.stats != null && alt.stats.Count > 0) ? $"{alt.stats[0].label}: {alt.stats[0].value}" : alt.rarity;
                }
            }
        }
    }
}
