using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InputSystem;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using BetterTacticalDevicesHandling.Client.Devices;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using static BetterTacticalDevicesHandling.Client.Wheel.Constants.DeviceWheel;

namespace BetterTacticalDevicesHandling.Client.Wheel;

// Modelled on the vanilla gesture menu: a child input node of GamePlayerOwner is translated before the owner,
// so blocking commands, eating axes and showing the cursor here keeps the player from shooting or looking around.
internal sealed class DeviceWheel : InputNode
{
    private const int MinSlots = 6;
    private const float RadiusX = 250f;
    private const float RadiusY = 220f;
    private const float DeadZone = 60f;

    private static readonly EAxis[] MouseAxes = { EAxis.TurnX, EAxis.TurnY, EAxis.LookX, EAxis.LookY, EAxis.LeanX };

    // Let through to the player while the wheel is open, including the End/Return halves so nothing sticks.
    private static readonly HashSet<ECommand> MovementCommands = new HashSet<ECommand>
    {
        ECommand.ToggleSpeed, ECommand.DecreaseWalkSpeed,
        ECommand.ToggleDuck, ECommand.ToggleProne, ECommand.NextWalkPose, ECommand.PreviousWalkPose, ECommand.RestorePose,
        ECommand.ToggleSprinting, ECommand.EndSprinting, ECommand.ToggleWalk, ECommand.EndWalk, ECommand.Jump,
        ECommand.ToggleStepLeft, ECommand.ToggleStepRight, ECommand.ReturnFromLeftStep, ECommand.ReturnFromRightStep,
        ECommand.ToggleLeanLeft, ECommand.ToggleLeanRight, ECommand.LeanLeftSlow, ECommand.EndLeanLeft, ECommand.EndLeanRight
    };

    private static readonly ProfileSection OpenSection = Profiler.Section(ProfileWheelOpen);
    private static readonly ProfileSection UpdateSection = Profiler.Section(ProfileWheelUpdate);

    private static DeviceWheel _open;

    private Player _player;
    private FirearmHandsInputTranslator _translator;
    private GamePlayerOwner _owner;
    private Il2CppSystem.Collections.Generic.IEnumerable<TacticalComboVisualController> _helmetControllers;
    private Canvas _canvas;
    private readonly List<WheelTile> _tiles = new List<WheelTile>();
    private readonly List<WheelTile> _ringTiles = new List<WheelTile>();
    private readonly List<WheelTile> _columnTiles = new List<WheelTile>();
    private WheelTile _selected;
    private KeyCode _closingKey = KeyCode.None;
    private int _releasedFrame = -1;

    public DeviceWheel(IntPtr pointer) : base(pointer)
    {
    }

    public static void Toggle()
    {
        using (OpenSection.Measure())
        {
            ToggleWheel();
        }
    }

    private static void ToggleWheel()
    {
        if (_open != null)
        {
            _open.CloseOnRelease(Plugin.WheelKey.Value.MainKey);
            return;
        }

        // A locked cursor means no screen (inventory, map, pause menu) is open over the raid.
        if (Cursor.lockState != CursorLockMode.Locked || !Singleton<GameWorld>.Instantiated)
        {
            return;
        }

        Player player = Singleton<GameWorld>.Instance.MainPlayer;
        GamePlayerOwner owner = player != null ? player.GetComponent<GamePlayerOwner>() : null;
        if (owner == null || !player.HealthController.IsAlive)
        {
            return;
        }

        // Without a firearm in hands the wheel still opens for helmet devices.
        FirearmHandsInputTranslator translator = owner.HandsInputTranslator as FirearmHandsInputTranslator;
        List<TacticalDevice> weaponDevices = translator != null
            ? TacticalDevice.Collect(translator._controller.Item, player.HandsController.ControllerGameObject.transform)
            : new List<TacticalDevice>();
        Il2CppSystem.Collections.Generic.IEnumerable<TacticalComboVisualController> helmetControllers = HelmetLights.Controllers(player);
        List<TacticalDevice> helmetDevices = TacticalDevice.CollectHelmet(helmetControllers);
        if (VerboseLog.Enabled)
        {
            if (player.HandsController is Player.FirearmController firearm)
            {
                DeviceDiagnostics.Log(firearm.Firearms, firearm.Item, "wheel opened");
            }

            DeviceDiagnostics.LogHelmet(helmetDevices);
        }

        if (weaponDevices.Count == 0 && helmetDevices.Count == 0)
        {
            return;
        }

        GameObject go = new GameObject(ObjectWheel, new[] { Il2CppType.Of<RectTransform>() });
        _open = go.AddComponent<DeviceWheel>();
        _open.Build(player, translator, owner, helmetControllers, weaponDevices, helmetDevices);
    }

    // Hold activation: the wheel key went up, so the pointed tile is applied and the wheel closes.
    public static void ApplyAndClose()
    {
        if (_open == null)
        {
            return;
        }

        // Other mods' light patches can throw out of SetLightsState; the wheel must still close.
        DeviceWheel wheel = _open;
        try
        {
            wheel.Apply(wheel._selected);
        }
        finally
        {
            wheel.CloseOnRelease(Plugin.WheelKey.Value.MainKey);
        }
    }

    public override ETranslateResult TranslateCommand(ECommand command)
    {
        if (command == ECommand.Escape)
        {
            CloseOnRelease(KeyCode.Escape);
        }

        if (Plugin.MoveWhileOpen.Value && MovementCommands.Contains(command))
        {
            return ETranslateResult.Ignore;
        }

        return GetDefaultBlockResult(command);
    }

    // Moving keeps the WASD axes; the mouse only picks tiles, so turning, free look and mouse lean are zeroed.
    public override void TranslateAxes(ref Il2CppStructArray<float> axes)
    {
        if (!Plugin.MoveWhileOpen.Value || axes == null)
        {
            axes = null;
            return;
        }

        foreach (EAxis axis in MouseAxes)
        {
            if ((int)axis < axes.Length)
            {
                axes[(int)axis] = 0f;
            }
        }
    }

    public override ECursorResult ShouldLockCursor()
    {
        return _closingKey == KeyCode.None ? ECursorResult.ShowCursor : ECursorResult.Ignore;
    }

    private void Build(Player player, FirearmHandsInputTranslator translator, GamePlayerOwner owner,
        Il2CppSystem.Collections.Generic.IEnumerable<TacticalComboVisualController> helmetControllers, List<TacticalDevice> weaponDevices, List<TacticalDevice> helmetDevices)
    {
        _player = player;
        _translator = translator;
        _owner = owner;
        _helmetControllers = helmetControllers;

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 30000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        RectTransform root = (RectTransform)transform;
        TMP_FontAsset font = UiFont.Get();
        List<DeviceAction> actions = Actions(weaponDevices);
        if (actions.Count > 0)
        {
            int slots = Mathf.Max(MinSlots, actions.Count + actions.Count % 2);
            for (int i = 0; i < slots; i++)
            {
                float angle = SlotAngle(i, slots) * Mathf.Deg2Rad;
                Vector2 position = new Vector2(Mathf.Cos(angle) * RadiusX, Mathf.Sin(angle) * RadiusY);
                _ringTiles.Add(new WheelTile(root, position, i < actions.Count ? actions[i] : (DeviceAction?)null, font));
            }
        }

        List<DeviceAction> helmetActions = Actions(helmetDevices);
        if (helmetActions.Count > 0)
        {
            (float X, float Y)[] positions = HelmetColumn.Tiles(helmetActions.Count, actions.Count > 0, out (float X, float Y) header);
            WheelTile.CreateHeader(root, font, new Vector2(header.X, header.Y), LabelHelmet);
            for (int i = 0; i < helmetActions.Count; i++)
            {
                _columnTiles.Add(new WheelTile(root, new Vector2(positions[i].X, positions[i].Y), helmetActions[i], font));
            }
        }

        _tiles.AddRange(_ringTiles);
        _tiles.AddRange(_columnTiles);
        _owner.Add(this);
    }

    private static List<DeviceAction> Actions(List<TacticalDevice> devices)
    {
        List<DeviceAction> actions = new List<DeviceAction>();
        foreach (TacticalDevice device in devices)
        {
            DeviceAction.AddFor(device, actions);
        }

        return actions;
    }

    private void Update()
    {
        using (UpdateSection.Measure())
        {
            Tick();
        }
    }

    private void Tick()
    {
        if (_open != this)
        {
            return;
        }

        // The tiles belong to the weapon in hands and the helmet worn when the wheel opened.
        if (_player == null || !_player.HealthController.IsAlive
            || (_translator != null && !Il2CppIdentity.Same(_player.HandsController, _translator._controller))
            || !Il2CppIdentity.Same(HelmetLights.Controllers(_player), _helmetControllers))
        {
            Close();
            return;
        }

        if (_closingKey != KeyCode.None)
        {
            FinishClosing();
            return;
        }

        KeyCode closeKey = Input.GetKeyDown(KeyCode.Escape) ? KeyCode.Escape
            : Input.GetKeyDown(KeyCode.Mouse1) ? KeyCode.Mouse1
            : KeyCode.None;
        if (closeKey != KeyCode.None)
        {
            CloseOnRelease(closeKey);
            return;
        }

        bool toggle = Plugin.Activation.Value == WheelActivation.Toggle;
        WheelTile underPointer = TileUnderPointer();
        WheelTile pointed = toggle ? underPointer : PointedTile();
        Select(pointed is { IsEmpty: false } ? pointed : null);
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        if (_selected != null)
        {
            Apply(_selected);
        }
        else if (toggle && underPointer == null)
        {
            // Left mouse is also fire: closing on release keeps the click from reaching the weapon.
            CloseOnRelease(KeyCode.Mouse0);
        }
    }

    // Toggle mode picks the box under the cursor, so a click outside every box can close the wheel.
    private WheelTile TileUnderPointer()
    {
        foreach (WheelTile tile in _tiles)
        {
            if (tile.Contains(Input.mousePosition))
            {
                return tile;
            }
        }

        return null;
    }

    // Hold mode picks ring tiles by direction from the centre, so a quick flick towards a tile is enough; the helmet column
    // sits outside the ring, so its tiles need the pointer on them.
    private WheelTile PointedTile()
    {
        foreach (WheelTile tile in _columnTiles)
        {
            if (tile.Contains(Input.mousePosition))
            {
                return tile;
            }
        }

        if (_ringTiles.Count == 0)
        {
            return null;
        }

        Vector2 offset = ((Vector2)Input.mousePosition - new Vector2(Screen.width, Screen.height) * 0.5f) / _canvas.scaleFactor;
        if (offset.magnitude < DeadZone)
        {
            return null;
        }

        float angle = Mathf.Atan2(offset.y / RadiusY, offset.x / RadiusX) * Mathf.Rad2Deg;
        int nearest = 0;
        float nearestDelta = float.MaxValue;
        for (int i = 0; i < _ringTiles.Count; i++)
        {
            float delta = Mathf.Abs(Mathf.DeltaAngle(angle, SlotAngle(i, _ringTiles.Count)));
            if (delta < nearestDelta)
            {
                nearest = i;
                nearestDelta = delta;
            }
        }

        WheelTile pointed = _ringTiles[nearest];
        return pointed.IsEmpty ? null : pointed;
    }

    private void Select(WheelTile tile)
    {
        if (tile == _selected)
        {
            return;
        }

        _selected?.SetSelected(false);
        _selected = tile;
        _selected?.SetSelected(true);
    }

    private void Apply(WheelTile tile)
    {
        if (!(tile?.Content is DeviceAction action) || !action.TryGetTarget(out DeviceState target))
        {
            return;
        }

        if (action.Device.Owner == DeviceOwner.Helmet)
        {
            HelmetLights.Apply(_player, new[] { (action.Device.Light, target) });
        }
        else
        {
            ApplyWeapon(target);
        }

        foreach (WheelTile t in _tiles)
        {
            t.Refresh();
        }
    }

    private void ApplyWeapon(DeviceState target)
    {
        DeviceState[] states = _translator.GetCurrentLightStates().ToDeviceStates();
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].Id == target.Id)
            {
                states[i] = target;
            }
        }

        if (_translator._controller.SetLightsState(states.ToGame(), false, true))
        {
            LightSetups.Remember(_translator._controller.Item.Id, states);
        }
    }

    // The game reads the same key press/release; staying in the input tree (hidden) until a frame after the release keeps
    // it from aiming (right mouse), opening the pause menu (Esc) or recentring the free look (middle mouse) as the wheel closes.
    private void CloseOnRelease(KeyCode key)
    {
        if (_closingKey != KeyCode.None)
        {
            return;
        }

        _closingKey = key;
        _canvas.enabled = false;
        Select(null);
    }

    private void FinishClosing()
    {
        if (Input.GetKey(_closingKey))
        {
            return;
        }

        if (_releasedFrame < 0)
        {
            _releasedFrame = Time.frameCount;
        }
        else if (Time.frameCount > _releasedFrame)
        {
            Close();
        }
    }

    public static void CloseOpen()
    {
        if (_open != null)
        {
            _open.Close();
        }
    }

    private void Close()
    {
        if (_open != this)
        {
            return;
        }

        _open = null;
        _owner.Remove(this);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        foreach (WheelTile tile in _tiles)
        {
            tile.Release();
        }

        if (_open == this)
        {
            _open = null;
            _owner.Remove(this);
        }
    }

    // Slot 0 at the top, then clockwise.
    private static float SlotAngle(int index, int count) => 90f - index * 360f / count;
}
