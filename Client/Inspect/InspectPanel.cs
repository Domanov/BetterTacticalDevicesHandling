using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using Il2CppInterop.Runtime;
using BetterTacticalDevicesHandling.Client.Devices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BetterTacticalDevicesHandling.Client.Inspect.Constants.InspectPanel;

namespace BetterTacticalDevicesHandling.Client.Inspect;

// Device chips in the top-left corner of the inspect window's 3D preview. One panel per preview panel,
// rebuilt whenever the preview model is (re)built, e.g. after a mod is attached in the window.
internal sealed class InspectPanel : MonoBehaviour
{
    private static readonly Color PanelBackground = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color ChipOff = new Color(0.12f, 0.12f, 0.12f, 0.85f);
    private static readonly Color TextLocked = new Color(0.4f, 0.4f, 0.38f, 1f);

    private static readonly Dictionary<WeaponPreview, InspectPanel> Panels = new Dictionary<WeaponPreview, InspectPanel>();

    private readonly List<Chip> _chips = new List<Chip>();
    private List<TacticalDevice> _devices = new List<TacticalDevice>();
    private WeaponPreview _preview;
    private CompoundItem _item;
    private InspectAccess _access;

    private sealed class Chip
    {
        public DeviceAction? Action;
        public Image Background;
        public TextMeshProUGUI Label;
    }

    public InspectPanel(IntPtr pointer) : base(pointer)
    {
    }

    public static void Attach(GameObject previewPanel, WeaponPreview preview, CompoundItem item)
    {
        InspectPanel panel = previewPanel.GetComponentInChildren<InspectPanel>(true);
        if (panel == null)
        {
            panel = Create(previewPanel.transform);
        }

        panel._preview = preview;
        panel._item = item;
        panel.Clear();
        Panels[preview] = panel;
    }

    public static void Detach(WeaponPreview preview)
    {
        if (preview != null && Panels.TryGetValue(preview, out InspectPanel panel))
        {
            Panels.Remove(preview);
            if (panel != null)
            {
                panel.Clear();
            }
        }
    }

    public static void DetachAll()
    {
        foreach (InspectPanel panel in Panels.Values)
        {
            if (panel != null)
            {
                panel.Clear();
            }
        }

        Panels.Clear();
    }

    public static void OnModelBuilt(WeaponPreview preview)
    {
        if (Panels.TryGetValue(preview, out InspectPanel panel) && panel != null)
        {
            panel.Rebuild();
        }
    }

    // F12 toggle while inspect windows are open.
    public static void RefreshAll()
    {
        foreach (InspectPanel panel in Panels.Values)
        {
            if (panel != null)
            {
                panel.Rebuild();
            }
        }
    }

    private static InspectPanel Create(Transform parent)
    {
        GameObject go = new GameObject(ObjectPanel, Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(), Il2CppType.Of<VerticalLayoutGroup>(), Il2CppType.Of<ContentSizeFitter>());
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(10f, -10f);
        Image background = go.GetComponent<Image>();
        background.color = PanelBackground;
        background.raycastTarget = false;
        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.spacing = 3f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return go.AddComponent<InspectPanel>();
    }

    private void Rebuild()
    {
        Clear();
        _access = InspectAccessRules.For(_item);
        if (_access == InspectAccess.Hidden || !Plugin.InspectPanelEnabled.Value)
        {
            return;
        }

        // Parented under Rotator only after SetPreviewMaskToChildrenLights, where the panel rebuilds.
        Transform model = _preview._positionedObject;
        if (model == null)
        {
            return;
        }

        _devices = TacticalDevice.Collect(_item, model);
        if (_devices.Count == 0)
        {
            return;
        }

        List<DeviceAction> actions = new List<DeviceAction>();
        foreach (TacticalDevice device in _devices)
        {
            RectTransform row = Row();
            Text(row, device.Name, 13f, UiPalette.TextOn).gameObject.AddComponent<LayoutElement>().minWidth = 90f;
            actions.Clear();
            DeviceAction.AddFor(device, actions);
            foreach (DeviceAction action in actions)
            {
                AddChip(row, action);
            }
        }

        if (_devices.Count > 1)
        {
            AddChip(Row(), null);
        }

        if (_access == InspectAccess.Locked)
        {
            Text(Row(), _item is Weapon ? LabelLockedHintWeapon : LabelLockedHintHelmet, 11f, UiPalette.TextOff);
        }

        gameObject.SetActive(true);
        RefreshChips();
    }

    private void Clear()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        _chips.Clear();
        _devices = new List<TacticalDevice>();
        gameObject.SetActive(false);
    }

    private void RefreshChips()
    {
        foreach (Chip chip in _chips)
        {
            bool on = chip.Action?.IsOn ?? false;
            bool lit = chip.Action?.IsLit ?? false;
            chip.Label.text = chip.Action?.ChipTitle ?? ChipAllOff;
            chip.Label.color = _access == InspectAccess.Locked ? TextLocked
                : on ? UiPalette.TextActive
                : lit ? UiPalette.TextOn
                : UiPalette.TextOff;
            chip.Background.color = on ? UiPalette.ActiveBackground : ChipOff;
        }
    }

    private void OnChip(Chip chip)
    {
        // The window can stay open while the weapon is drawn or put away, or the helmet put on or taken off.
        if (InspectAccessRules.For(_item) != _access)
        {
            Rebuild();
            return;
        }

        if (_access == InspectAccess.Locked)
        {
            return;
        }

        List<DeviceState> targets = new List<DeviceState>();
        if (chip.Action is DeviceAction action)
        {
            if (action.TryGetTarget(out DeviceState target))
            {
                targets.Add(target);
            }
        }
        else
        {
            targets.AddRange(_devices.Where(d => d.Light.IsActive).Select(d => d.TurnedOff()));
        }

        if (targets.Count == 0)
        {
            return;
        }

        if (_access == InspectAccess.InHands)
        {
            ApplyInHands(targets);
        }
        else if (_access == InspectAccess.Worn)
        {
            ApplyWorn(targets);
        }
        else
        {
            ApplyInStash(targets);
        }

        if (_item is Weapon)
        {
            LightSetups.Remember(_item.Id, _devices.Select(d => d.Current()).ToArray());
        }

        RefreshModel(targets);
        RefreshChips();
    }

    // Same call the tactical key makes, so Fika sends it to the other players.
    private void ApplyInHands(List<DeviceState> targets)
    {
        if (!(Singleton<GameWorld>.Instance.MainPlayer.HandsController is Player.FirearmController firearm))
        {
            return;
        }

        DeviceState[] states = _devices.Select(d => d.Current()).ToArray();
        for (int i = 0; i < states.Length; i++)
        {
            foreach (DeviceState target in targets)
            {
                if (states[i].Id == target.Id)
                {
                    states[i] = target;
                }
            }
        }

        firearm.SetLightsState(states.ToGame(), false, true);
    }

    // Same path as the head light key, so Fika sends it to the other players.
    private void ApplyWorn(List<DeviceState> targets)
    {
        HelmetLights.Apply(
            Singleton<GameWorld>.Instance.MainPlayer,
            targets.Select(t => (_devices.First(d => d.Light.Item.Id == t.Id).Light, t)));
    }

    private async void ApplyInStash(List<DeviceState> targets)
    {
        List<(LightComponent light, DeviceState previous)> undo = new List<(LightComponent, DeviceState)>();
        foreach (DeviceState target in targets)
        {
            TacticalDevice device = _devices.First(d => d.Light.Item.Id == target.Id);
            undo.Add((device.Light, device.Current()));
            device.Light.SetLightState(target.ToGame());
        }

        StashModels.RefreshBeams(targets.Select(t => t.Id), _preview._positionedObject);
        HashSet<string> failed = await LightStateStore.Save(targets);
        if (failed.Count == 0)
        {
            return;
        }

        List<DeviceState> reverted = new List<DeviceState>();
        foreach ((LightComponent light, DeviceState previous) in undo)
        {
            if (failed.Contains(previous.Id))
            {
                light.SetLightState(previous.ToGame());
                reverted.Add(previous);
            }
        }

        Plugin.Log.LogWarning($"Inspect: {reverted.Count} light state change(s) not saved by the server, reverted");
        bool panelOpen = this != null && gameObject.activeInHierarchy;
        StashModels.RefreshBeams(reverted.Select(s => s.Id), panelOpen ? _preview._positionedObject : null);
        if (panelOpen)
        {
            RefreshModel(reverted);
            RefreshChips();
        }
    }

    // The preview model is separate from the hands model, so its beams are switched here. Lights the switch creates
    // (laser dots) get the preview-only culling mask, recorded like WeaponPreview.SetPreviewMaskToChildrenLights does
    // so the pooled model gets its masks back when the preview is released.
    private void RefreshModel(List<DeviceState> changed)
    {
        TacticalComboVisualController[] visuals = _preview._positionedObject.GetComponentsInChildren<TacticalComboVisualController>(true);
        Il2CppSystem.Collections.Generic.List<Il2CppSystem.ValueTuple<Light, int>> cachedMasks = _preview._cachedLightMasks;
        foreach (DeviceState state in changed)
        {
            TacticalComboVisualController visual = TacticalDevice.FindVisual(visuals, state.Id);
            if (visual == null)
            {
                continue;
            }

            visual.UpdateBeams(false);
            foreach (Light light in visual.GetComponentsInChildren<Light>(true))
            {
                if (light.cullingMask != LayersMaskController.WeaponPreview)
                {
                    cachedMasks.Add(new Il2CppSystem.ValueTuple<Light, int>(light, light.cullingMask));
                    light.cullingMask = LayersMaskController.WeaponPreview;
                }
            }
        }
    }

    private RectTransform Row()
    {
        GameObject go = new GameObject(ObjectRow, Il2CppType.Of<RectTransform>(), Il2CppType.Of<HorizontalLayoutGroup>());
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return rect;
    }

    private void AddChip(RectTransform row, DeviceAction? action)
    {
        GameObject go = new GameObject(ObjectChip, Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(), Il2CppType.Of<Button>(), Il2CppType.Of<HorizontalLayoutGroup>());
        ((RectTransform)go.transform).SetParent(row, false);
        HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 3, 3);
        layout.childControlWidth = layout.childControlHeight = true;
        Chip chip = new Chip
        {
            Action = action,
            Background = go.GetComponent<Image>(),
            Label = Text(go.transform, string.Empty, 13f, UiPalette.TextOff)
        };
        chip.Label.fontStyle = FontStyles.Bold;
        Button button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = chip.Background;
        button.onClick.AddListener(() => OnChip(chip));
        _chips.Add(chip);
    }

    private static TextMeshProUGUI Text(Transform parent, string text, float fontSize, Color color)
    {
        GameObject go = new GameObject(ObjectText, Il2CppType.Of<RectTransform>(), Il2CppType.Of<TextMeshProUGUI>());
        ((RectTransform)go.transform).SetParent(parent, false);
        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = UiFont.Get();
        if (font != null)
        {
            label.font = font;
        }

        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }
}
