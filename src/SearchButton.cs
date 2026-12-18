using System;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Runs;

namespace SearchCards;

internal static class SearchButton
{
    private sealed class Behaviour(Control button, TextureRect art)
    {
        private Tween? _tween;
        private bool _pressed;

        public void Enter()
        {
            Set(1.1f, _pressed ? 0.4f : 1.1f);
        }

        public void Leave()
        {
            Settle();
        }

        public void Input(InputEvent input)
        {
            if (input.IsActionPressed(MegaInput.select))
            {
                button.AcceptEvent();
                Leave();
                Open();
                return;
            }

            if (input is not InputEventMouseButton mouseButton || mouseButton.ButtonIndex != MouseButton.Left)
            {
                return;
            }

            button.AcceptEvent();
            if (mouseButton.Pressed)
            {
                _pressed = true;
                Set(1.1f, 0.4f);
            }
            else if (_pressed)
            {
                _pressed = false;
                Leave();
                if (new Rect2(Vector2.Zero, button.Size).HasPoint(mouseButton.Position))
                {
                    Open();
                }
            }
        }

        public void Gone()
        {
            _tween?.Kill();
        }

        private void Set(float scale, float brightness)
        {
            _tween?.Kill();
            art.Scale = Vector2.One * scale;
            art.Modulate = new Color(brightness, brightness, brightness);
        }

        private void Settle()
        {
            _tween?.Kill();
            if (button.IsInsideTree())
            {
                _tween = button.CreateTween().SetParallel();
                _tween.TweenProperty(art, "scale", Vector2.One, 1.0).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
                _tween.TweenProperty(art, "modulate", Colors.White, 1.0).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
            }
        }
    }

    public const string NodeName = "SearchCardsTopBarButton";

    public static IRunState? RunState { get; set; }

    public static Control? AddTo(NTopBar bar)
    {
        Control map = bar.Map;
        Node? parent = map.GetParent();
        if (parent == null)
        {
            return null;
        }

        Control? existing = parent.GetNodeOrNull<Control>(NodeName);
        if (existing != null)
        {
            return existing;
        }

        Texture2D? icon = LoadIcon();
        if (icon == null)
        {
            Log.Error("[Search] top bar icon missing; button not added");
            return null;
        }

        Control button = Build(icon);
        parent.AddChild(button, forceReadableName: false, Node.InternalMode.Disabled);
        parent.MoveChild(button, map.GetIndex());
        return button;
    }

    private static Control Build(Texture2D icon)
    {
        Control button = new Control
        {
            Name = NodeName,
            CustomMinimumSize = new Vector2(80f, 80f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            FocusMode = Control.FocusModeEnum.All
        };
        TextureRect art = new TextureRect
        {
            Texture = icon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = new Vector2(-4f, 8f),
            Size = new Vector2(72f, 64f),
            PivotOffset = new Vector2(36f, 32f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        button.AddChild(art, forceReadableName: false, Node.InternalMode.Disabled);

        Behaviour behaviour = new Behaviour(button, art);
        button.MouseEntered += behaviour.Enter;
        button.MouseExited += behaviour.Leave;
        button.GuiInput += behaviour.Input;
        button.TreeExiting += behaviour.Gone;
        return button;
    }

    private static Texture2D? LoadIcon()
    {
        return LoadTexture("res://images/packed/common_ui/cursor_inspect.png")
            ?? LoadTexture("res://images/ui/main_menu/submenu_compendium_card_library.png");
    }

    internal static Texture2D? LoadTexture(string path)
    {
        return ResourceLoader.Load(path) switch
        {
            Texture2D texture => texture,
            Image image => ImageTexture.CreateFromImage(image),
            _ => null
        };
    }

    private static void Open()
    {
        try
        {
            IRunState? runState = RunState;
            NRun? run = NRun.Instance;
            if (runState == null || run == null)
            {
                Log.Error("[Search] cannot open card search outside a run");
                return;
            }

            NCapstoneSubmenuStack capstoneStack = run.GlobalUi.SubmenuStack;
            while (capstoneStack.Stack.Peek() != null)
            {
                capstoneStack.Stack.Pop();
            }
            NCardLibrary library = capstoneStack.Stack.GetSubmenuType<NCardLibrary>();
            library.Initialize(runState);
            SearchMode.Pending = true;
            capstoneStack.Stack.Push(library);
            NCapstoneContainer? container = NCapstoneContainer.Instance;
            if (container == null)
            {
                Log.Error("[Search] capstone container missing");
                return;
            }
            container.Open(capstoneStack);
        }
        catch (Exception ex)
        {
            SearchMode.Pending = false;
            Log.Error("[Search] open failed: " + ex.Message);
        }
    }
}
