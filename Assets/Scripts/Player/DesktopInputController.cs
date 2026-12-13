using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// One map per player. Sample in the movement update so actions never outlive a gameplay frame.
internal sealed class DesktopInputController : IDisposable
{
    private readonly InputActionMap map = new("Gameplay");
    private readonly InputAction left, right, up, down, jump, dash;
    private readonly InputAction sword, spear, bow, attack, aim, interact, close, click;
    private readonly List<RaycastResult> hits = new();
    private bool waitingForNeutral;

    public DesktopInputController()
    {
        left = Direction("Left", "a", "leftArrow");
        right = Direction("Right", "d", "rightArrow");
        up = Direction("Up", "w", "upArrow");
        down = Direction("Down", "s", "downArrow");
        jump = Button("Jump", "space");
        dash = Button("Dash", "leftShift");
        sword = Button("Sword", "1");
        spear = Button("Spear", "2");
        bow = Button("Bow", "3");
        attack = Button("Attack", "j");
        aim = Button("ShotMode", "k");
        interact = Button("Interact", "e");
        close = Button("Close", "escape");
        click = map.AddAction("Pointer", InputActionType.Button, "<Mouse>/leftButton");
    }

    private InputAction Button(string name, string key) =>
        map.AddAction(name, InputActionType.Button, "<Keyboard>/" + key);

    private InputAction Direction(string name, string key, string arrow)
    {
        var action = Button(name, key);
        action.AddBinding("<Keyboard>/" + arrow);
        return action;
    }

    public void Enable() => map.Enable();
    public void Disable() => map.Disable();
    public void Dispose() => map.Dispose();

    public void Reset()
    {
        // A held axis must return to neutral before it can drive a new life or a resumed player.
        waitingForNeutral = left.IsPressed() || right.IsPressed() || up.IsPressed() || down.IsPressed();
    }

    public bool ClosePressed => close.WasPressedThisFrame();

    public Vector2 DirectionInput()
    {
        if (waitingForNeutral)
        {
            Reset();
            return Vector2.zero;
        }

        return new Vector2(Axis(left, right), Axis(down, up));
    }

    private static int Axis(InputAction negative, InputAction positive) =>
        (positive.IsPressed() ? 1 : 0) - (negative.IsPressed() ? 1 : 0);

    public void Dispatch(PlayerMovementController player)
    {
        var shot = ShotModeController.instance;
        if (aim.WasPressedThisFrame() && shot != null)
        {
            shot.ToggleShotMode();
            return;
        }

        bool pointer = WorldPress();
        if (shot != null && shot.isShotMode)
        {
            if (pointer || attack.WasPressedThisFrame()) shot.Fire();
            return;
        }

        if ((interact.WasPressedThisFrame() || pointer) && player.TryInteract()) return;
        if (sword.WasPressedThisFrame()) player.OnSwordButtonClick();
        else if (spear.WasPressedThisFrame()) player.OnSpearButtonClick();
        else if (bow.WasPressedThisFrame()) player.OnBowButtonClick();

        if (jump.WasPressedThisFrame()) player.SetJumpButtonState(true);
        if (dash.WasPressedThisFrame()) player.SetDashButtonState(true);
        if (attack.WasPressedThisFrame())
        {
            if (player.currentWeapon == PlayerMovementController.WeaponType.Sword && SwordController.instance != null)
                SwordController.instance.OnAttackButtonPressed();
            else if (player.currentWeapon == PlayerMovementController.WeaponType.Spear && SpearController.instance != null)
                SpearController.instance.OnAttackButtonPressed();
        }
    }

    private bool WorldPress()
    {
        // Preserve Unity's primary-touch mouse emulation. Resolve UI at the press position
        // now, since the EventSystem can update later in this frame.
        bool mouse = click.WasPressedThisFrame();
        if (!mouse && !Input.GetMouseButtonDown(0)) return false;
        var events = EventSystem.current;
        if (events == null) return true;

        Vector2 position = mouse && Mouse.current != null ? Mouse.current.position.ReadValue() : Input.mousePosition;
        var pointer = new PointerEventData(events) { position = position };
        events.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            if (ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject) != null ||
                ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null ||
                ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject) != null)
                return false;
        }
        return true;
    }
}
